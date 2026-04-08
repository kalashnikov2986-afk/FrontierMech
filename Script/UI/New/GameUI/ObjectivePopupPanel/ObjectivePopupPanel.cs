//-----------------------------------
// ObjectivePopupPanel
// - 当有新任务出现时：在屏幕中间几乎全屏展示 GenericItemUI
// - 随后“向左”淡入+缩小并移动到任务列表锚点
// - 最后延迟调用任务列表的“出现/插入”方法
// - 仅负责“编排显示”与过渡动效，无业务逻辑
//-----------------------------------
using DG.Tweening;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ObjectivePopupPanel : GenericPanelBase
{
    //-----------------------------------
    // 公开数据：用于传入标题/副标题/图标
    //-----------------------------------
    [Serializable]
    public struct ObjectiveDataPopup
    {
        public string Title;
        public string SubTitle;
        public Sprite Icon;
    }

    //-----------------------------------
    // Inspector 绑定
    //-----------------------------------
    [Header("References")]
    //[SerializeField] private CanvasGroup m_CanvasGroup;                // 整体 Alpha 控制（建议挂在本 Panel 根节点）
    [SerializeField] private RectTransform m_AnimRoot;                 // 动画根节点（缩放/位移的对象）
    [SerializeField] private GenericItemUI m_ObjectiveItem;            // 用于显示标题/图标的 UI
    [SerializeField] private RectTransform m_TaskListDock;             // 任务列表中的“对接锚点”（位于任务列表层级下某个占位物体）

    [Header("Timings (秒)")]
    [SerializeField] private float m_FadeInDuration = 0.25f;           // 全屏出现淡入
    [SerializeField] private float m_HoldDuration = 0.80f;             // 全屏停留时间
    [SerializeField] private float m_DockTweenDuration = 0.55f;        // 向左缩小位移到任务列表的时间
    [SerializeField] private float m_ListDelayAfterDock = 0.15f;       // 对接完成后，调用任务列表显示的延迟

    [Header("Scales")]
    [SerializeField] private float m_FullscreenScale = 1.0f;           // 全屏阶段的缩放（基于 m_AnimRoot 的初始尺度）
    [SerializeField] private float m_DockedScale = 0.45f;              // 对接到任务列表时的目标缩放

    [Header("Easing / Options")]
    //[SerializeField] private Ease m_FadeEase = Ease.OutQuad;
    [SerializeField] private Ease m_MoveEase = Ease.InOutCubic;
    //[SerializeField] private bool m_IgnoreTimeScale = true;            // 是否忽略 Time.timeScale

    //-----------------------------------
    // 回调：对接后通知任务列表“插入/出现”
    // 你可以在外部赋值；或在 Inspector 里通过 UnityEvent 转一层
    //-----------------------------------
    public Action<ObjectiveDataPopup> OnDockedAndDelayInvoke;

    //-----------------------------------
    // 内部状态
    //-----------------------------------
    private DG.Tweening.Sequence m_Seq;
    private Vector2 m_InitAnchoredPos;
    [Header("Result Popup Timings")]
    [SerializeField] private float m_ResultFadeIn = 0.20f;
    [SerializeField] private float m_ResultHold = 0.90f;
    [SerializeField] private float m_ResultFadeOut = 0.25f;

    //-----------------------------------
    // 生命周期
    //-----------------------------------
    protected override void Awake()
    {
        base.Awake();
        if (m_AnimRoot != null)
        {
            m_InitScale = m_AnimRoot.localScale;
            m_InitAnchoredPos = m_AnimRoot.anchoredPosition;
        }
        if (m_CanvasGroup != null)
        {
            m_CanvasGroup.alpha = 0.0f;
            m_CanvasGroup.interactable = false;
            m_CanvasGroup.blocksRaycasts = false;
        }
    }
    private void OnEnable()
    {
        MissionEventBus.OnObjectiveStarted += HandleObjectiveStarted;
        MissionEventBus.OnObjectiveCompleted += HandleObjectiveCompleted;
        MissionEventBus.OnObjectiveFailed += HandleObjectiveFailed;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (!Application.isPlaying)
            return;     // 退出 Play / 关场景时别再动 DOTween
        KillSeq();
        ResetToInitial();

        MissionEventBus.OnObjectiveStarted -= HandleObjectiveStarted;
        MissionEventBus.OnObjectiveCompleted -= HandleObjectiveCompleted;
        MissionEventBus.OnObjectiveFailed -= HandleObjectiveFailed;
    }

    //-----------------------------------
    // 对外主入口：显示新的目标
    //-----------------------------------
    public void ShowNewObjective(ObjectiveDataPopup data)
    {
        ShowFade(0.2f);
        //-----------------------------------
        // 准备 UI 内容（调用你已有的 GenericItemUI API）
        //-----------------------------------
        if (m_ObjectiveItem != null)
        {
            // 假设你有以下类似接口：标题/副标题/图标
            //m_ObjectiveItem.SetTitle(data.Title);
            //m_ObjectiveItem.SetSubTitle(data.SubTitle);
            m_ObjectiveItem.SetIcon(data.Icon);
            m_ObjectiveItem.SetHighlight(false); // 避免初始高亮（如你有该接口）
        }

        //-----------------------------------
        // 初始状态：居中、全屏尺度、Alpha 0
        //-----------------------------------
        KillSeq();

        if (m_AnimRoot != null)
        {
            m_AnimRoot.anchoredPosition = m_InitAnchoredPos;   // 一般为屏幕中心
            m_AnimRoot.localScale = m_InitScale * m_FullscreenScale;
        }

        if (m_CanvasGroup != null)
        {
            m_CanvasGroup.alpha = 0.0f;
            m_CanvasGroup.interactable = false;
            m_CanvasGroup.blocksRaycasts = false;
        }

        //-----------------------------------
        // 计算对接点在本 Panel 下的局部坐标
        //-----------------------------------
        Vector2 dockLocalPos = m_InitAnchoredPos;
        bool dockPosReady = TryConvertTargetToLocalAnchoredPosition(m_TaskListDock, m_AnimRoot, ref dockLocalPos);

        //-----------------------------------
        // 动画序列：淡入 → 停留 → 位移+缩放 → 延迟回调
        //-----------------------------------
        m_Seq = DOTween.Sequence();
        if (m_IgnoreTimeScale) m_Seq.SetUpdate(true);

        // A. 淡入
        if (m_CanvasGroup != null)
        {
            m_Seq.Append(m_CanvasGroup.DOFade(1.0f, m_FadeInDuration).SetEase(m_FadeEase));
        }
        else
        {
            m_Seq.AppendInterval(m_FadeInDuration);
        }

        // B. 全屏停留
        if (m_HoldDuration > 0.0f)
        {
            m_Seq.AppendInterval(m_HoldDuration);
        }

        // C. 向左淡入缩小并对接到任务列表
        if (m_AnimRoot != null)
        {
            // 位置与缩放同时进行
            Tween moveTween;
            if (dockPosReady)
            {
                moveTween = m_AnimRoot.DOAnchorPos(dockLocalPos, m_DockTweenDuration).SetEase(m_MoveEase);
            }
            else
            {
                // 若无法转换对接点，至少做一个“向左”的默认运动
                Vector2 fallback = m_InitAnchoredPos + new Vector2(-Screen.width * 0.25f, 0.0f);
                moveTween = m_AnimRoot.DOAnchorPos(fallback, m_DockTweenDuration).SetEase(m_MoveEase);
            }

            Tween scaleTween = m_AnimRoot.DOScale(m_InitScale * m_DockedScale, m_DockTweenDuration).SetEase(m_MoveEase);

            // 正确的组合方式
            m_Seq.Append(moveTween);
            m_Seq.Join(scaleTween);
        }

        // D. 对接完成后延迟，然后通知任务列表插入
        if (m_ListDelayAfterDock > 0.0f)
        {
            m_Seq.AppendInterval(m_ListDelayAfterDock);
        }

        m_Seq.OnComplete(() =>
        {
            if (OnDockedAndDelayInvoke != null)
            {
                OnDockedAndDelayInvoke.Invoke(data);
            }
            // 对接后自身可淡出隐藏（若你希望保持也可不隐藏）
            HideImmediate();
        });
    }
    public void ShowResultPopup(ObjectiveDataPopup data)
    {
        if (!gameObject.activeSelf) gameObject.SetActive(true);

        // 准备 UI 内容
        if (m_ObjectiveItem != null)
        {
            m_ObjectiveItem.SetIcon(data.Icon);
            m_ObjectiveItem.SetHighlight(false);
            // 如果你有标题/副标题接口就在这里设置
        }

        KillSeq();

        // 初始：居中、正常scale、Alpha 0
        if (m_AnimRoot != null)
        {
            m_AnimRoot.anchoredPosition = m_InitAnchoredPos;
            m_AnimRoot.localScale = m_InitScale; // 不做 dock 缩小
        }

        // base.Awake 保证有 CanvasGroup
        m_CanvasGroup.alpha = 0f;
        m_CanvasGroup.interactable = false;
        m_CanvasGroup.blocksRaycasts = false;

        m_Seq = DOTween.Sequence();
        m_Seq.SetUpdate(m_IgnoreTimeScale);

        m_Seq.Append(m_CanvasGroup.DOFade(1f, m_ResultFadeIn).SetEase(m_FadeEase));
        m_Seq.AppendInterval(m_ResultHold);
        m_Seq.Append(m_CanvasGroup.DOFade(0f, m_ResultFadeOut).SetEase(m_FadeEase));

        m_Seq.OnComplete(HideImmediate);
    }
    //-----------------------------------
    // 立即隐藏并复位（可在任务列表完成插入后调用）
    //-----------------------------------
    public void HideImmediate()
    {
        KillSeq();
        if (m_CanvasGroup != null) m_CanvasGroup.alpha = 0.0f;
        ResetToInitial();
    }

    //-----------------------------------
    // 终止当前动画（Kill-safe）
    //-----------------------------------
    public void Interrupt()
    {
        KillSeq();
    }

    //-----------------------------------
    // 工具：把目标 RectTransform 的中心点，转换到 animRoot 的局部 anchoredPosition
    //-----------------------------------
    private bool TryConvertTargetToLocalAnchoredPosition(RectTransform target, RectTransform animRoot, ref Vector2 outLocalAnchored)
    {
        if (target == null || animRoot == null) return false;

        Canvas rootCanvas = GetComponentInParent<Canvas>();
        if (rootCanvas == null || rootCanvas.renderMode == RenderMode.WorldSpace)
        {
            // 简化：要求在 ScreenSpace Overlay/Camera 下更稳定
            // 如使用 WorldSpace，可改为基于世界坐标再 InverseTransformPoint
        }

        Vector3 world = target.TransformPoint(target.rect.center);
        Vector3 local3 = animRoot.parent.InverseTransformPoint(world);
        outLocalAnchored = new Vector2(local3.x, local3.y);
        return true;
    }

    //-----------------------------------
    // 内部：Kill 安全
    //-----------------------------------
    private void KillSeq()
    {
        if (m_Seq != null && m_Seq.IsActive())
        {
            m_Seq.Kill(false);
            m_Seq = null;
        }
    }

    //-----------------------------------
    // 内部：复位到初始状态
    //-----------------------------------
    private void ResetToInitial()
    {
        if (m_AnimRoot != null)
        {
            m_AnimRoot.anchoredPosition = m_InitAnchoredPos;
            m_AnimRoot.localScale = m_InitScale;
        }
    }
    private void HandleObjectiveStarted(ObjectiveRuntime obj)
    {
        ObjectiveData data = obj.GetObjectiveData();
        var popup = new ObjectiveDataPopup
        {
            Title = data != null ? data.m_DescriptionShortKey : "Objective",
            SubTitle = "开始",
            Icon = null // 如果你有图标来源再接上（ObjectiveData 里目前没有 icon 字段）
        };
        ShowNewObjective(popup);
    }

    private void HandleObjectiveCompleted(ObjectiveRuntime obj)
    {
        ObjectiveData data = obj.GetObjectiveData();
        var popup = new ObjectiveDataPopup
        {
            Title = data != null ? data.m_DescriptionCompleteShortKey : "Completed",
            SubTitle = "完成",
            Icon = null
        };
        ShowResultPopup(popup);
    }

    private void HandleObjectiveFailed(ObjectiveRuntime obj)
    {
        ObjectiveData data = obj.GetObjectiveData();
        var popup = new ObjectiveDataPopup
        {
            Title = data != null ? data.m_DescriptionFailShortKey : "Failed",
            SubTitle = "失败",
            Icon = null
        };
        ShowResultPopup(popup);
    }
}
