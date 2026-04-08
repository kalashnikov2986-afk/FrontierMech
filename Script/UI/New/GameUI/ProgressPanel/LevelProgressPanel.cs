//-----------------------------------
// TrainProgressPanel
// 作用：在 GenericProgressUI 的同一条进度“轨道”上渲染列车当前位置图标与若干里程碑图标
// 特点：
// - 兼容 Horizontal / Vertical / Radial（径向退化到位置近似）
// - Marker 池化；支持标签文字；可设置“已过/未到”两种外观
// - 列车与路标 DOTween 动画（Pulse / Fading），中断安全
// - 提供按“值/最大值”与按“百分比(0~1)”两套 API
//-----------------------------------
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

[DisallowMultipleComponent]
public class LevelProgressPanel : MonoBehaviour
{
    //--------------- 数据结构 ---------------
    [Serializable]
    public struct Milestone
    {
        [Range(0f, 1f)] public float ratio;  // 位置（0~1）
        public Sprite icon;                   // 图标
        public string label;                  // 可选显示文字
        public bool showLabel;
        public bool important;              // 重要节点（撞线时放大一下）
    }

    [Serializable]
    private class MarkerView
    {
        public RectTransform root;
        public Image icon;
        public TextMeshProUGUI label;
        // 动画引用
        public Tween appearTween;
        public Tween pulseTween;
        public bool active;
        public float ratio; // 记忆自己的目标位置
        public bool important;
    }

    //--------------- 序列化字段 ---------------
    [Header("Core")]
    [SerializeField] private GenericProgressUI m_Progress;           // 绑定到你的通用进度条
    [SerializeField] private RectTransform m_Track;               // 轨道区域（通常用 m_Progress 的 Fill 或其父容器的 RectTransform）
    [SerializeField] private RectTransform m_MarkerContainer;     // Marker 的父节点（建议与 m_Track 同层或其子）

    [Header("Train Icon")]
    [SerializeField] private RectTransform m_TrainRoot;              // 列车图标根（可带装饰）
    [SerializeField] private Image m_TrainIcon;              // 列车图片（可空）
    [SerializeField] private float m_TrainMoveTime = 0.18f;
    [SerializeField] private Ease m_TrainMoveEase = Ease.OutCubic;
    [SerializeField] private float m_TrainPulseScale = 1.08f;
    [SerializeField] private float m_TrainPulseUp = 0.06f;
    [SerializeField] private float m_TrainPulseDown = 0.14f;
    [SerializeField] private Ease m_TrainPulseUpEase = Ease.OutQuad;
    [SerializeField] private Ease m_TrainPulseDownEase = Ease.OutBack;

    [Header("Marker Prefab & Style")]
    [SerializeField] private RectTransform m_MarkerPrefab;          // 预制，结构建议：
    // MarkerPrefab
    //  ├─ Icon (Image)
    //  └─ Label (TMP) （可选）
    [SerializeField] private Color m_FutureColor = Color.white;     // 未到达
    [SerializeField] private Color m_PassedColor = new Color(0.6f, 0.6f, 0.6f, 1f); // 已通过
    [SerializeField] private float m_MarkerAppearTime = 0.15f;
    [SerializeField] private float m_MarkerPulseScale = 1.1f;
    [SerializeField] private float m_MarkerPulseUp = 0.08f;
    [SerializeField] private float m_MarkerPulseDown = 0.16f;

    [Header("Radial Approximation")]
    [Tooltip("当进度条为径向时，转换到线性位置的近似权重(0=使用宽度，1=使用高度)。通常保持0.5")]
    [Range(0f, 1f)]
    //[SerializeField] private float m_RadialAxisBlend = 0.5f;

    [Header("Options")]
    [SerializeField] private bool m_IgnoreTimeScale = true;
    [SerializeField] private bool m_ClampToBounds = true; // 防止越界
    [SerializeField] private bool m_SnapLabelToCenter = true; // 文本跟随居中对齐
    [SerializeField] private bool m_AutoRebuildOnEnable = true; // OnEnable 时重新布置

    //--------------- 运行态 ---------------
    private readonly List<MarkerView> m_Pool = new List<MarkerView>(16);
    private readonly List<MarkerView> m_ActiveMarkers = new List<MarkerView>(16);
    private Tween m_TrainMoveTween;
    private Tween m_TrainPulseTween;
    private float m_CurrentRatio = 0f;
    private bool m_IsHorizontal = true; // 计算时会根据 FillMethod 推断

    // 原始缩放缓存（Pulse 回落）
    private Vector3 m_TrainBaseScale = Vector3.one;

    //--------------- 生命周期 ---------------
    private void Awake()
    {
        if (m_TrainRoot != null) m_TrainBaseScale = m_TrainRoot.localScale;
        ResolveOrientation();
        if (m_AutoRebuildOnEnable) LayoutMarkers(false);
    }

    private void OnEnable()
    {
        if (m_AutoRebuildOnEnable) LayoutMarkers(false);
    }

    private void OnDisable()
    {
        if (!Application.isPlaying)
            return;     // 退出 Play / 关场景时别再动 DOTween
        KillTrainTweens();
        KillAllMarkerTweens();
    }

    //--------------- 外部 API ---------------

    /// <summary>以 0~1 的比例设置列车位置（可选触发列车 Pulse）。</summary>
    public void SetTrainRatio(float ratio01, bool pulse = false)
    {
        float r = Mathf.Clamp01(ratio01);
        MoveTrainTo(r);
        if (pulse) PulseTrain();
        m_CurrentRatio = r;
        UpdateMarkersPassedState(r);
    }

    /// <summary>
    /// 以数值“当前/最大”设置进度，同时驱动列车位置；可选：进度条是否播放闪烁、Pulse。
    /// </summary>
    public void SetTrainByValue(float current, float max, bool barFlash = false, bool barPulse = false, bool trainPulse = false)
    {
        // 1) 驱动你的通用进度条
        if (m_Progress != null)
            m_Progress.SetValue(current, max, barFlash, barPulse);

        // 2) 计算比例并移动列车
        float ratio = (max > 0f) ? Mathf.Clamp01(current / max) : 0f;
        SetTrainRatio(ratio, trainPulse);
    }

    /// <summary>设置或替换所有里程碑。</summary>
    public void SetMilestones(IList<Milestone> milestones, bool animated = true)
    {
        ClearMarkers();
        if (milestones == null) return;

        foreach (var m in milestones)
        {
            var view = RentMarker();
            view.ratio = Mathf.Clamp01(m.ratio);
            view.important = m.important;
            if (view.icon != null) view.icon.sprite = m.icon;
            if (view.label != null)
            {
                view.label.text = m.label ?? "";
                view.label.gameObject.SetActive(m.showLabel && !string.IsNullOrEmpty(m.label));
            }
            m_ActiveMarkers.Add(view);
        }
        LayoutMarkers(animated);
        UpdateMarkersPassedState(m_CurrentRatio);
    }

    /// <summary>追加一个里程碑（返回其 runtime 索引）。</summary>
    public int AddMilestone(Milestone m, bool animated = true)
    {
        var view = RentMarker();
        view.ratio = Mathf.Clamp01(m.ratio);
        view.important = m.important;
        if (view.icon != null) view.icon.sprite = m.icon;
        if (view.label != null)
        {
            view.label.text = m.label ?? "";
            view.label.gameObject.SetActive(m.showLabel && !string.IsNullOrEmpty(m.label));
        }
        m_ActiveMarkers.Add(view);
        LayoutMarker(view, animated);
        UpdateMarkerPassedState(view, m_CurrentRatio);
        return m_ActiveMarkers.Count - 1;
    }

    /// <summary>移除指定索引的里程碑。</summary>
    public void RemoveMilestoneAt(int index)
    {
        if (index < 0 || index >= m_ActiveMarkers.Count) return;
        ReturnMarker(m_ActiveMarkers[index]);
        m_ActiveMarkers.RemoveAt(index);
    }

    /// <summary>清空所有里程碑。</summary>
    public void ClearMarkers()
    {
        for (int i = 0; i < m_ActiveMarkers.Count; i++)
            ReturnMarker(m_ActiveMarkers[i]);
        m_ActiveMarkers.Clear();
    }

    //--------------- 内部：布局/更新 ---------------

    private void ResolveOrientation()
    {
        // 根据 GenericProgressUI 的 FillImage 推断方向；若不可得，默认横向
        var gi = GetProgressFillImage();
        if (gi == null)
        {
            m_IsHorizontal = true;
            return;
        }

        switch (gi.fillMethod)
        {
            case Image.FillMethod.Horizontal: m_IsHorizontal = true; break;
            case Image.FillMethod.Vertical: m_IsHorizontal = false; break;
            default: m_IsHorizontal = true; break; // 径向退化为横向近似
        }
    }

    private Image GetProgressFillImage()
    {
        // 通过反射较麻烦；此处按常规结构：Fill 是 GenericProgressUI 上的序列化字段
        // 若你想更稳妥，可在 GenericProgressUI 暴露一个 GetFillImage() 方法
        var comp = m_Progress;
        if (comp == null) return null;

        // 尝试通过 GetComponentsInChildren 找“看起来像 Fill 的图”
        Image candidate = null;
        var images = comp.GetComponentsInChildren<Image>(true);
        foreach (var img in images)
        {
            if (img.type == Image.Type.Filled)
            {
                candidate = img; break;
            }
        }
        return candidate;
    }

    private void LayoutMarkers(bool animated)
    {
        foreach (var mv in m_ActiveMarkers)
            LayoutMarker(mv, animated);
    }

    private void LayoutMarker(MarkerView mv, bool animated)
    {
        if (mv == null || mv.root == null || m_Track == null) return;

        // 计算 anchoredPosition
        Vector2 pos = ComputeAnchoredPos(mv.ratio);
        if (animated)
        {
            // 出场：从透明到可见
            mv.root.gameObject.SetActive(true);
            if (mv.appearTween != null && mv.appearTween.IsActive()) mv.appearTween.Kill(false);
            var cg = mv.root.GetComponent<CanvasGroup>();
            if (cg == null) cg = mv.root.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0f;
            mv.root.anchoredPosition = pos;

            mv.appearTween = DOTween.Sequence().SetUpdate(m_IgnoreTimeScale)
                .Append(cg.DOFade(1f, m_MarkerAppearTime))
                .Join(mv.root.DOScale(1.0f, m_MarkerAppearTime).From(0.9f).SetEase(Ease.OutCubic));
        }
        else
        {
            mv.root.gameObject.SetActive(true);
            mv.root.anchoredPosition = pos;
        }

        // Label 居中（可选）
        if (m_SnapLabelToCenter && mv.label != null)
            mv.label.rectTransform.anchoredPosition = Vector2.zero;
    }

    private void UpdateMarkersPassedState(float trainRatio)
    {
        for (int i = 0; i < m_ActiveMarkers.Count; i++)
            UpdateMarkerPassedState(m_ActiveMarkers[i], trainRatio);
    }

    private void UpdateMarkerPassedState(MarkerView mv, float trainRatio)
    {
        if (mv == null || mv.icon == null) return;
        bool passed = trainRatio >= mv.ratio;
        mv.icon.color = passed ? m_PassedColor : m_FutureColor;

        // “撞线”效果（important 且刚通过）
        if (passed && mv.important)
        {
            // 如果已在 Pulse，不要叠加
            if (mv.pulseTween != null && mv.pulseTween.IsActive()) mv.pulseTween.Kill(false);
            mv.root.localScale = Vector3.one;
            mv.pulseTween = DOTween.Sequence().SetUpdate(m_IgnoreTimeScale)
                .Append(mv.root.DOScale(m_MarkerPulseScale, m_MarkerPulseUp).SetEase(Ease.OutQuad))
                .Append(mv.root.DOScale(1f, m_MarkerPulseDown).SetEase(Ease.OutBack));
        }
    }

    private void MoveTrainTo(float ratio)
    {
        if (m_TrainRoot == null || m_Track == null) return;

        Vector2 pos = ComputeAnchoredPos(ratio);

        if (m_TrainMoveTween != null && m_TrainMoveTween.IsActive())
            m_TrainMoveTween.Kill(false);

        m_TrainMoveTween = m_TrainRoot.DOAnchorPos(pos, m_TrainMoveTime)
            .SetEase(m_TrainMoveEase)
            .SetUpdate(m_IgnoreTimeScale);
    }

    private void PulseTrain()
    {
        if (m_TrainRoot == null) return;

        if (m_TrainPulseTween != null && m_TrainPulseTween.IsActive())
            m_TrainPulseTween.Kill(false);

        m_TrainRoot.localScale = m_TrainBaseScale;
        m_TrainPulseTween = DOTween.Sequence().SetUpdate(m_IgnoreTimeScale)
            .Append(m_TrainRoot.DOScale(m_TrainBaseScale * m_TrainPulseScale, m_TrainPulseUp).SetEase(m_TrainPulseUpEase))
            .Append(m_TrainRoot.DOScale(m_TrainBaseScale, m_TrainPulseDown).SetEase(m_TrainPulseDownEase));
    }

    //--------------- 坐标换算 ---------------
    private Vector2 ComputeAnchoredPos(float ratio01)
    {
        ratio01 = Mathf.Clamp01(ratio01);
        var rect = m_Track.rect;

        if (m_IsHorizontal)
        {
            float x = Mathf.Lerp(rect.xMin, rect.xMax, ratio01);
            if (m_ClampToBounds) x = Mathf.Clamp(x, rect.xMin, rect.xMax);
            return new Vector2(x, 0f);
        }
        else
        {
            float y = Mathf.Lerp(rect.yMin, rect.yMax, ratio01);
            if (m_ClampToBounds) y = Mathf.Clamp(y, rect.yMin, rect.yMax);
            return new Vector2(0f, y);
        }

        // 对径向：上面在 ResolveOrientation 里退化为“横向近似”。
        // 若你要真正沿圆弧布置，可改为根据 m_Progress 的 FillOrigin/Clockwise 计算极角，再用三角函数映射；
        // 也可把 m_Track 换成一条圆弧路径并使用沿路径定位。
    }

    //--------------- Marker 池化 ---------------
    private MarkerView RentMarker()
    {
        MarkerView mv = null;
        // 取池
        for (int i = 0; i < m_Pool.Count; i++)
        {
            if (!m_Pool[i].active)
            {
                mv = m_Pool[i];
                break;
            }
        }
        // 新建
        if (mv == null)
        {
            var inst = Instantiate(m_MarkerPrefab, m_MarkerContainer != null ? m_MarkerContainer : transform);
            mv = new MarkerView
            {
                root = inst,
                icon = inst.GetComponentInChildren<Image>(true),
                label = inst.GetComponentInChildren<TextMeshProUGUI>(true),
                active = true
            };
            m_Pool.Add(mv);
        }

        mv.active = true;
        mv.root.gameObject.SetActive(true);
        // 清理旧 tween
        if (mv.appearTween != null && mv.appearTween.IsActive()) mv.appearTween.Kill(false);
        if (mv.pulseTween != null && mv.pulseTween.IsActive()) mv.pulseTween.Kill(false);
        mv.root.localScale = Vector3.one;
        var cg = mv.root.GetComponent<CanvasGroup>();
        if (cg != null) cg.alpha = 1f;

        return mv;
    }

    private void ReturnMarker(MarkerView mv)
    {
        if (mv == null) return;
        if (mv.appearTween != null && mv.appearTween.IsActive()) mv.appearTween.Kill(false);
        if (mv.pulseTween != null && mv.pulseTween.IsActive()) mv.pulseTween.Kill(false);

        mv.active = false;
        if (mv.root != null) mv.root.gameObject.SetActive(false);
    }

    private void KillAllMarkerTweens()
    {
        for (int i = 0; i < m_Pool.Count; i++)
        {
            var mv = m_Pool[i];
            if (mv.appearTween != null && mv.appearTween.IsActive()) mv.appearTween.Kill(false);
            if (mv.pulseTween != null && mv.pulseTween.IsActive()) mv.pulseTween.Kill(false);
        }
    }

    private void KillTrainTweens()
    {
        if (m_TrainMoveTween != null && m_TrainMoveTween.IsActive()) m_TrainMoveTween.Kill(false);
        if (m_TrainPulseTween != null && m_TrainPulseTween.IsActive()) m_TrainPulseTween.Kill(false);
    }

    //--------------- 调试/便捷 ---------------
    [ContextMenu("Rebuild Layout")]
    private void RebuildLayoutNow()
    {
        ResolveOrientation();
        LayoutMarkers(false);
        SetTrainRatio(m_CurrentRatio, false);
    }

    private void Update()
    {
        float length = LevelCombatLevelManager.Instance.GetPathLength();
        float coverLength = LevelUnitManager.Instance.GetHoverTrain().GetHoverTrainSubSystem().GetTrainCoverDistance();
        m_Progress.SetValue(coverLength, length, false, false);
        //Set 
    }
}
