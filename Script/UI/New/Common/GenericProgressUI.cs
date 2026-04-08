//-----------------------------------
// 通用进度条 UI（GenericProgressUI）- 完整版
// 功能：标题(可选)、数值文本(10/20 或 百分比 可选)、主填充+延迟效果层、增减瞬时颜色闪烁、阈值变色(可选)
// 以及“增长段高亮”避免增长时被主Fill遮挡
// 特点：DOTween 中断安全（Kill 旧Tween）、可选忽略 TimeScale、支持水平/垂直/径向 Filled
//-----------------------------------
using DG.Tweening;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;
public class GenericProgressUI : MonoBehaviour
{
    //-----------------------------------
    // 可选：数值文本显示模式
    //-----------------------------------
    public enum ValueTextMode
    {
        None,           // 不显示
        Slash,          // 10/20
        CurrentOnly,    // 10
        Percent,         // 50%
        TimeSlash,      // 01:15/03:00
        TimeCurrent,     // 01:15
        Override,
    }

    [Header("必需/主要引用")]
    [SerializeField] private Image m_FillImage;              // 主填充（要求 Image.Type = Filled）
    [SerializeField] private Image m_EffectImage;            // 延迟效果层（可空），显示“拖尾”
    [SerializeField] private TextMeshProUGUI m_TitleText;    // 标题（可空）
    private LocalizeStringEvent m_TitleLocalize; 
    [SerializeField] private TextMeshProUGUI m_ValueText;    // 数值文本（可空）
    private bool m_IsEnlarged = false;
    [Header("基础显示")]
    [SerializeField] private ValueTextMode m_ValueMode = ValueTextMode.Slash;
    [SerializeField] private bool m_IntegerText = true;           // 文本是否取整显示
    [SerializeField] private bool m_AlwaysShowText = true;        // 低于最小时也显示

    [Header("数值与范围")]
    [SerializeField] private float m_Current = 100f;
    [SerializeField] private float m_Max = 100f;

    [Tooltip("显示映射最小值（例如保持至少可见 5%）")]
    [SerializeField] private float m_MinDisplay01 = 0.0f;         // 0~1
    [Tooltip("显示映射最大值（通常=1）")]
    [SerializeField] private float m_MaxDisplay01 = 1.0f;         // 0~1

    [Header("动画参数")]
    [SerializeField] private bool m_IgnoreTimeScale = true;
    [SerializeField] private float m_FillDurationDecrease = 0.35f;   // 主条减少时动画
    [SerializeField] private float m_FillDurationIncrease = 0.25f;   // 主条增加时动画
    [SerializeField] private Ease m_FillEaseDecrease = Ease.OutCubic;
    [SerializeField] private Ease m_FillEaseIncrease = Ease.OutCubic;

    [Tooltip("延迟效果层：减少时的跟随时长（更慢看起来有拖尾）")]
    [SerializeField] private float m_EffectDurationDecrease = 0.6f;
    [Tooltip("延迟效果层：增加时的跟随时长（更快收敛）")]
    [SerializeField] private float m_EffectDurationIncrease = 0.35f;
    [SerializeField] private float m_EffectFadeOutTime = 0.25f;

    [Header("填充起止范围")]
    [SerializeField] private float m_StartFill = 0;
    [Header("结束填充范围")]
    [SerializeField] private float m_EndFill = 1.0f;

    [Header("颜色与阈值（可选）")]
    [Tooltip("正常颜色（高）")]
    [SerializeField] private Color m_ColorHigh = new Color(0.2f, 0.85f, 0.2f, 1f);
    [Tooltip("中等颜色（中）")]
    [SerializeField] private Color m_ColorMid = new Color(0.95f, 0.75f, 0.2f, 1f);
    [Tooltip("临界颜色（低）")]
    [SerializeField] private Color m_ColorLow = new Color(0.95f, 0.25f, 0.2f, 1f);
    [SerializeField] private float m_MidThreshold = 0.6f;  // >0.6 高；>0.3 中；否则低
    [SerializeField] private float m_LowThreshold = 0.3f;

    [Header("增减瞬时闪烁（可选）")]
    [SerializeField] private Image m_FlashOverlay;          // 一张覆盖在Fill上的半透明图（可空）
    [SerializeField] private Color m_FlashColorIncrease = new Color(0.2f, 1f, 0.2f, 0.85f);
    [SerializeField] private Color m_FlashColorDecrease = new Color(1f, 0.2f, 0.2f, 0.85f);
    [SerializeField] private float m_FlashInTime = 0.06f;
    [SerializeField] private float m_FlashHoldTime = 0.05f;
    [SerializeField] private float m_FlashOutTime = 0.18f;

    [Header("增长段（可选，避免被主Fill遮挡）")]
    [SerializeField] private Image m_IncreaseImage;         // 将其放在层级：m_FillImage 上方（或作为其子物体）
    [SerializeField] private Color m_IncreaseColor = new Color(0.2f, 1f, 0.2f, 0.85f);
    [SerializeField] private float m_IncreaseDuration = 0.25f;
    [SerializeField] private float m_IncreaseFadeOutTime = 0.15f;

    [Header("IconImage")]
    [SerializeField] private Image m_IconImage;
    //------------------------------
    // 放大→回弹 Pulse（可选）
    //------------------------------
    [Header("Pulse（可选：放大→回弹）")]
    [SerializeField] private RectTransform m_PulseTarget;   // 留空则用 m_FillImage.rectTransform
    [SerializeField] private bool m_PulseOnIncrease = true; // 增长时允许 Pulse
    [SerializeField] private bool m_PulseOnDecrease = false;// 减少时允许 Pulse
    [SerializeField] private float m_PulseScale = 1.08f; // 放大倍数
    [SerializeField] private float m_PulseUpTime = 0.08f; // 变大时长
    [SerializeField] private float m_PulseDownTime = 0.16f; // 回落时长
    [SerializeField] private Ease m_PulseUpEase = Ease.OutQuad;
    [SerializeField] private Ease m_PulseDownEase = Ease.OutBack;

    private Vector3 m_PulseBaseScale = Vector3.one;
    private Tween m_PulseTween;

    [Header("事件（可选）")]
    public Action<float, float> OnValueChanged;  // (cur, max)
    public Action OnBecameLow;                   // 下降到低阈值以下
    public Action OnRecoveredFromLow;            // 从低阈值回到上方

    [Header("Follow Image（Horizontal Only）")]
    [SerializeField] private RectTransform m_FollowRT;

    //-----------------------------------
    // 运行时
    //-----------------------------------
    private float m_LastRatio = 1f;
    private float m_LastValue = 0f;
    private float m_LastChangeTime = float.NegativeInfinity;

    // DOTween 引用（中断安全）
    private Tween m_FillTween;
    private Tween m_EffectTween;
    private Tween m_EffectFadeTween;
    private Sequence m_FlashSeq;

    private Tween m_IncreaseSizeTween;
    private Tween m_IncreaseFadeTween;

    private bool m_IsLowState = false;

    private void Awake()
    {
        // 标题
        if (m_TitleLocalize == null && m_TitleText != null)
        {
            m_TitleLocalize = m_TitleText.GetComponent<LocalizeStringEvent>();
        }

        // 初始化显示
        ApplyInstant(m_Current, m_Max);
        UpdateNumericText();

        // 初始化增长段
        if (m_IncreaseImage != null)
        {
            m_IncreaseImage.raycastTarget = false;

            // 初始化透明
            Color c = m_IncreaseColor;
            c.a = 0f;
            m_IncreaseImage.color = c;

            // 初始为横向锚点（具体在播放时再设置）
            RectTransform rt = m_IncreaseImage.rectTransform;
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.sizeDelta = new Vector2(0f, rt.sizeDelta.y);
        }

        if (m_PulseTarget == null && m_FillImage != null)
            m_PulseTarget = m_FillImage.rectTransform;
        if (m_PulseTarget != null)
            m_PulseBaseScale = m_PulseTarget.localScale;
        if(m_FlashOverlay != null)
            m_FlashOverlay.color = new Color(0,0,0,0);

        if (m_FollowRT != null && m_FillImage != null)
        {
            // 让 Follow 在 Fill 的坐标系里移动
            RectTransform container = m_FillImage.rectTransform;
            m_FollowRT.SetParent(container, true);
            m_FollowRT.SetAsLastSibling();

            // 左中锚点，便于用 anchoredPosition.x 表示“进度像素”
            m_FollowRT.anchorMin = new Vector2(0f, 0.5f);
            m_FollowRT.anchorMax = new Vector2(0f, 0.5f);
            m_FollowRT.pivot = new Vector2(0.5f, 0.5f);
        }
    }

    //-----------------------------------
    // 外部接口：设置标题 / 模式
    //-----------------------------------
    public void SetTitleLocale(string title)
    {
        if (m_TitleLocalize != null)
        {
            m_TitleLocalize.StringReference.TableEntryReference = title;
            m_TitleLocalize.RefreshString();
            // 同时确保可见
            if (m_TitleText != null && !m_TitleText.gameObject.activeSelf)
                m_TitleText.gameObject.SetActive(true);
        }
        else
        {
            // 兼容：若未配置 Localize 组件，则退回到直接显示 entry 或回退文案
            if (m_TitleText != null) m_TitleText.text = title;
        }
    }

    public void SetValueTextMode(ValueTextMode mode, bool integerText = true)
    {
        m_ValueMode = mode;
        m_IntegerText = integerText;
        UpdateNumericText();
    }

    public void SetIconImage(Sprite icon)
    {
        if (m_IconImage != null)
        {
            m_IconImage.sprite = icon;
            m_IconImage.gameObject.SetActive(icon != null);
        }
    }

    //-----------------------------------
    // 外部接口：即时刷新（无Tween）
    //-----------------------------------
    public void ApplyInstant(float current, float max)
    {
        m_Current = Mathf.Max(0f, current);
        m_Max = Mathf.Max(0f, max);

        float ratio = GetRatio01();
        //float mapped = Mathf.Lerp(m_MinDisplay01, m_MaxDisplay01, ratio);
        float mapped = MapToFill01(ratio);
        // 主填充
        if (m_FillImage != null)
        {
            m_FillImage.fillAmount = mapped;
            UpdateFollowPosition(mapped);
            ApplyColorByRatio(ratio);
        }

        // 延迟效果层
        if (m_EffectImage != null)
        {
            m_EffectImage.fillAmount = mapped;
            m_EffectImage.color = Color.white;
            if (m_EffectFadeTween != null && m_EffectFadeTween.IsActive()) m_EffectFadeTween.Kill(false);
            Color c = m_EffectImage.color; c.a = 0f; m_EffectImage.color = c;
        }

        m_LastRatio = ratio;
        m_LastValue = m_Current;
        UpdateNumericText();
        UpdateLowStateFlag(ratio, true);

        // 重置增长段
        if (m_IncreaseImage != null)
        {
            if (m_IncreaseSizeTween != null && m_IncreaseSizeTween.IsActive()) m_IncreaseSizeTween.Kill(false);
            if (m_IncreaseFadeTween != null && m_IncreaseFadeTween.IsActive()) m_IncreaseFadeTween.Kill(false);

            RectTransform container = (m_FillImage != null) ? m_FillImage.rectTransform : m_IncreaseImage.rectTransform;
            RectTransform rt = m_IncreaseImage.rectTransform;

            float height = (container != null) ? Mathf.Max(1f, container.rect.height) : Mathf.Max(1f, rt.sizeDelta.y);
            rt.sizeDelta = new Vector2(0f, height);

            Color cInc = m_IncreaseColor; cInc.a = 0f; m_IncreaseImage.color = cInc;
        }
    }
    public void SetValueAutoFlash(float current, float max)
    {
        SetValue(current, max, current > m_LastValue && current > max, false);
    }
    public void SetValueAutoPulse(float current, float max)
    {
        SetValue(current, max, false, current > m_LastValue && current > max);
    }
    // 新增：可同时控制“闪烁覆盖层”和“Pulse形变”
    public void SetValue(float current, float max, bool playFlash = false, bool playPulse = false)
    {
        if (Mathf.Abs(current - m_LastValue) > Mathf.Epsilon)
            m_LastChangeTime = Time.time;

        m_Current = Mathf.Max(0f, current);
        m_Max = Mathf.Max(0f, max);

        float curRatio = GetRatio01();
        float prevRatio = m_LastRatio;
        //float mappedNew = Mathf.Lerp(m_MinDisplay01, m_MaxDisplay01, curRatio);
        //float mappedPrev = Mathf.Lerp(m_MinDisplay01, m_MaxDisplay01, prevRatio);
        float mappedNew = MapToFill01(curRatio);
        float mappedPrev = MapToFill01(prevRatio);


        bool isIncrease = curRatio > prevRatio;

        UpdateNumericText();
        ApplyColorByRatio(curRatio);

        //=== 主填充 / 增长段（保持你的原逻辑） ===
        if (m_FillImage != null)
        {
            KillTween(ref m_FillTween);
            float mainDur = isIncrease ? m_FillDurationIncrease : m_FillDurationDecrease;
            Ease mainEase = isIncrease ? m_FillEaseIncrease : m_FillEaseDecrease;

            if (isIncrease && m_IncreaseImage != null)
            {
                m_FillImage.fillAmount = mappedNew;          // 增长：主条直接到目标
                PlayIncreaseSegment(mappedPrev, mappedNew);  // 显示增长段
            }
            else
            {
                m_FillTween = m_FillImage
                    .DOFillAmount(mappedNew, mainDur)
                    .SetEase(mainEase)
                    .SetUpdate(m_IgnoreTimeScale);
            }
        }

        //=== 拖尾层（保持你的原逻辑） ===
        if (m_EffectImage != null)
        {
            KillTween(ref m_EffectTween);
            KillTween(ref m_EffectFadeTween);

            m_EffectImage.fillAmount = mappedPrev;
            Color effectColor = isIncrease ? Color.white : new Color(1f, 0.25f, 0.25f, 1f);
            m_EffectImage.color = effectColor;

            float effDur = isIncrease ? m_EffectDurationIncrease : m_EffectDurationDecrease;
            m_EffectTween = m_EffectImage
                .DOFillAmount(mappedNew, effDur)
                .SetEase(Ease.Linear)
                .SetUpdate(m_IgnoreTimeScale)
                .OnComplete(() =>
                {
                    m_EffectFadeTween = m_EffectImage
                        .DOFade(0f, m_EffectFadeOutTime)
                        .SetUpdate(m_IgnoreTimeScale);
                });
            Color ec = m_EffectImage.color; ec.a = 1f; m_EffectImage.color = ec;
        }

        //=== 覆盖层闪烁 ===
        if (playFlash && m_FlashOverlay != null)
            PlayFlash(isIncrease ? m_FlashColorIncrease : m_FlashColorDecrease);

        //=== 形状 Pulse（新增） ===
        if (playPulse)
            PlayPulse(isIncrease);

        UpdateLowStateFlag(curRatio, false);
        m_LastRatio = curRatio;
        m_LastValue = m_Current;
        OnValueChanged?.Invoke(m_Current, m_Max);

        UpdateFollowPosition(mappedNew);
    }

    //-----------------------------------
    // 外部接口：仅设置文本/标题
    //-----------------------------------
    public void SetCurrentMax(float current, float max, bool instant = true)
    {
        if (instant) ApplyInstant(current, max);
        else SetValue(current, max);
    }

    public float GetLastUpdateTimeFromNow()
    {
        return Time.time - m_LastChangeTime;
    }

    //-----------------------------------
    // 私有：工具
    //-----------------------------------
    private float GetRatio01()
    {
        if (m_Max <= 0f) return 0f;
        return Mathf.Clamp01(m_Current / m_Max);
    }

    public void SetTextOverride(int num)
    {
        m_ValueText.text = $"{Mathf.RoundToInt(num)}";
    }

    private void UpdateNumericText()
    {
        if (m_ValueText == null) return;
        if (m_ValueMode == ValueTextMode.None)
        {
            m_ValueText.gameObject.SetActive(m_AlwaysShowText);
            if (!m_AlwaysShowText) return;
        }
        else
        {
            m_ValueText.gameObject.SetActive(true);
        }

        float curNum = m_IntegerText ? Mathf.Floor(m_Current) : m_Current;
        float maxNum = m_IntegerText ? Mathf.Floor(m_Max) : m_Max;

        switch (m_ValueMode)
        {
            case ValueTextMode.Slash:
                m_ValueText.text = $"{curNum}/{maxNum}";
                break;
            case ValueTextMode.CurrentOnly:
                m_ValueText.text = $"{curNum}";
                break;
            case ValueTextMode.Percent:
                float ratio = GetRatio01() * 100f;
                m_ValueText.text = m_IntegerText ? $"{Mathf.RoundToInt(ratio)}%" : $"{ratio:F1}%";
                break;
            case ValueTextMode.TimeSlash:
                m_ValueText.text = $"{FormatTimeAuto(curNum)}/{FormatTimeAuto(maxNum)}";
                break;

            case ValueTextMode.TimeCurrent:
                m_ValueText.text = $"{FormatTimeAuto(curNum)}";
                break;
            case ValueTextMode.Override:
                //m_ValueText.text = $"{FormatTimeAuto(curNum)}";
                break;
            default:
                m_ValueText.text = string.Empty;
                break;
        }
    }

    private void ApplyColorByRatio(float ratio01)
    {
        if (m_FillImage == null) return;

        if (ratio01 > m_MidThreshold)
            m_FillImage.color = m_ColorHigh;
        else if (ratio01 > m_LowThreshold)
            m_FillImage.color = m_ColorMid;
        else
            m_FillImage.color = m_ColorLow;
    }

    private void PlayFlash(Color flashColor)
    {
        if (m_FlashOverlay == null) return;

        if (m_FlashSeq != null && m_FlashSeq.IsActive()) m_FlashSeq.Kill(false);

        // 从透明 → 亮 → 持 → 退
        Color c0 = flashColor; c0.a = 0f;
        Color c1 = flashColor; // 使用给定 alpha
        m_FlashOverlay.color = c0;

        m_FlashSeq = DOTween.Sequence().SetUpdate(m_IgnoreTimeScale);
        m_FlashSeq.Append(m_FlashOverlay.DOColor(c1, m_FlashInTime));
        if (m_FlashHoldTime > 0f) m_FlashSeq.AppendInterval(m_FlashHoldTime);
        m_FlashSeq.Append(m_FlashOverlay.DOColor(c0, m_FlashOutTime));
    }

    private void UpdateLowStateFlag(float ratio, bool initializing)
    {
        bool nowLow = ratio <= m_LowThreshold;
        if (initializing)
        {
            m_IsLowState = nowLow;
            return;
        }
        if (!m_IsLowState && nowLow)
        {
            m_IsLowState = true;
            OnBecameLow?.Invoke();
        }
        else if (m_IsLowState && !nowLow)
        {
            m_IsLowState = false;
            OnRecoveredFromLow?.Invoke();
        }
    }

    private void KillTween(ref Tween t)
    {
        if (t != null && t.IsActive()) t.Kill(false);
        t = null;
    }

    //-----------------------------------
    // 增长段动画（横/竖精准、径向退化到Filled）
    //-----------------------------------
    private void PlayIncreaseSegment(float mappedPrev, float mappedNew)
    {
        if (m_IncreaseImage == null || m_FillImage == null) return;

        if (m_IncreaseSizeTween != null && m_IncreaseSizeTween.IsActive()) m_IncreaseSizeTween.Kill(false);
        if (m_IncreaseFadeTween != null && m_IncreaseFadeTween.IsActive()) m_IncreaseFadeTween.Kill(false);

        // 根据 FillMethod 选择实现
        switch (m_FillImage.fillMethod)
        {
            case Image.FillMethod.Horizontal:
                PlayIncreaseHorizontal(mappedPrev, mappedNew);
                break;
            case Image.FillMethod.Vertical:
                PlayIncreaseVertical(mappedPrev, mappedNew);
                break;
            default:
                // 径向等复杂情况：退化为另一个 Filled 动画（会覆盖之前区域，但视觉上可接受）
                PlayIncreaseRadial(mappedPrev, mappedNew);
                break;
        }
    }

    private void PlayIncreaseHorizontal(float from01, float to01)
    {
        if (m_FillImage == null || m_IncreaseImage == null) return;

        RectTransform container = m_FillImage.rectTransform;
        RectTransform inc = m_IncreaseImage.rectTransform;

        // 让增长段成为 Fill 的子物体，坐标/尺寸相对 Fill 统一计算，同时保证绘制在 Fill 之后
        inc.SetParent(container, true);
        inc.SetAsLastSibling();

        m_IncreaseImage.type = Image.Type.Simple;

        float width = Mathf.Max(1f, container.rect.width);
        float height = Mathf.Max(1f, container.rect.height);

        float fromPx = Mathf.Clamp01(from01) * width;
        float toPx = Mathf.Clamp01(to01) * width;
        float deltaPx = Mathf.Max(0f, toPx - fromPx);
        if (deltaPx <= 0.0001f) return;

        // 锚到左中，起点=旧边界（相对Fill）
        inc.anchorMin = new Vector2(0f, 0.5f);
        inc.anchorMax = new Vector2(0f, 0.5f);
        inc.pivot = new Vector2(0f, 0.5f);
        inc.anchoredPosition = new Vector2(fromPx, 0f);
        inc.sizeDelta = new Vector2(0f, height);

        // 显示颜色
        Color c = m_IncreaseColor; c.a = m_IncreaseColor.a; m_IncreaseImage.color = c;

        m_IncreaseSizeTween = inc
            .DOSizeDelta(new Vector2(deltaPx, height), m_IncreaseDuration)
            .SetEase(Ease.OutCubic)
            .SetUpdate(m_IgnoreTimeScale)
            .OnComplete(() =>
            {
                m_IncreaseFadeTween = m_IncreaseImage
                    .DOFade(0f, m_IncreaseFadeOutTime)
                    .SetUpdate(m_IgnoreTimeScale);
            });
    }

    private void PlayIncreaseVertical(float from01, float to01)
    {
        if (m_FillImage == null || m_IncreaseImage == null) return;

        RectTransform container = m_FillImage.rectTransform;
        RectTransform inc = m_IncreaseImage.rectTransform;

        inc.SetParent(container, true);
        inc.SetAsLastSibling();

        m_IncreaseImage.type = Image.Type.Simple;

        float width = Mathf.Max(1f, container.rect.width);
        float height = Mathf.Max(1f, container.rect.height);

        float fromPx = Mathf.Clamp01(from01) * height;
        float toPx = Mathf.Clamp01(to01) * height;
        float deltaPx = Mathf.Max(0f, toPx - fromPx);
        if (deltaPx <= 0.0001f) return;

        // 锚到下中，起点=旧边界（相对Fill）
        inc.anchorMin = new Vector2(0.5f, 0f);
        inc.anchorMax = new Vector2(0.5f, 0f);
        inc.pivot = new Vector2(0.5f, 0f);
        inc.anchoredPosition = new Vector2(0f, fromPx);
        inc.sizeDelta = new Vector2(width, 0f);

        Color c = m_IncreaseColor; c.a = m_IncreaseColor.a; m_IncreaseImage.color = c;

        m_IncreaseSizeTween = inc
            .DOSizeDelta(new Vector2(width, deltaPx), m_IncreaseDuration)
            .SetEase(Ease.OutCubic)
            .SetUpdate(m_IgnoreTimeScale)
            .OnComplete(() =>
            {
                m_IncreaseFadeTween = m_IncreaseImage
                    .DOFade(0f, m_IncreaseFadeOutTime)
                    .SetUpdate(m_IgnoreTimeScale);
            });
    }

    private void PlayIncreaseRadial(float from01, float to01)
    {
        if (m_FillImage == null || m_IncreaseImage == null) return;

        RectTransform container = m_FillImage.rectTransform;
        RectTransform inc = m_IncreaseImage.rectTransform;

        inc.SetParent(container, true);
        inc.SetAsLastSibling();

        // 退化方案：让增长段也用 Filled，从旧 fillAmount → 新 fillAmount
        m_IncreaseImage.type = Image.Type.Filled;
        m_IncreaseImage.fillMethod = m_FillImage.fillMethod;
        m_IncreaseImage.fillOrigin = m_FillImage.fillOrigin;
        m_IncreaseImage.fillClockwise = m_FillImage.fillClockwise;

        Color c = m_IncreaseColor; c.a = m_IncreaseColor.a; m_IncreaseImage.color = c;
        m_IncreaseImage.fillAmount = Mathf.Clamp01(from01);

        if (m_IncreaseSizeTween != null && m_IncreaseSizeTween.IsActive()) m_IncreaseSizeTween.Kill(false);
        m_IncreaseSizeTween = m_IncreaseImage
            .DOFillAmount(Mathf.Clamp01(to01), m_IncreaseDuration)
            .SetEase(Ease.OutCubic)
            .SetUpdate(m_IgnoreTimeScale)
            .OnComplete(() =>
            {
                m_IncreaseFadeTween = m_IncreaseImage
                    .DOFade(0f, m_IncreaseFadeOutTime)
                    .SetUpdate(m_IgnoreTimeScale);
            });
    }
    private void PlayPulse(bool isIncrease)
    {
        if (m_PulseTarget == null) return;

        // 是否允许本方向的 Pulse
        if ((isIncrease && !m_PulseOnIncrease) ||
            (!isIncrease && !m_PulseOnDecrease))
            return;

        if (m_PulseTween != null && m_PulseTween.IsActive())
            m_PulseTween.Kill(false);

        Vector3 baseScale = GetCurrentBaseScale();

        // 先回当前基础缩放，避免叠加
        m_PulseTarget.localScale = baseScale;

        Sequence seq = DOTween.Sequence().SetUpdate(m_IgnoreTimeScale);
        seq.Append(m_PulseTarget
            .DOScale(baseScale * m_PulseScale, m_PulseUpTime)
            .SetEase(m_PulseUpEase));
        seq.Append(m_PulseTarget
            .DOScale(baseScale, m_PulseDownTime)
            .SetEase(m_PulseDownEase));
        m_PulseTween = seq;
    }
    //-----------------------------------
    // 工具：自动 mm:ss 或 hh:mm:ss
    //-----------------------------------
    private static string FormatTimeAuto(float seconds)
    {
        if (seconds < 0f) seconds = 0f;

        int total = Mathf.FloorToInt(seconds);
        int h = total / 3600;
        int m = (total % 3600) / 60;
        int s = total % 60;

        if (h > 0)
            return $"{h:00}:{m:00}:{s:00}";
        else
            return $"{m + (h * 60):00}:{s:00}"; // m 可能≥60 也可正常显示
    }

    //-----------------------------------
    // 映射：进度比(0~1) → 最终 fillAmount
    // 先做显示可见映射(min/max)，再映射到起止填充范围(start/end)
    //-----------------------------------
    private float MapToFill01(float ratio01)
    {
        float visible01 = Mathf.Lerp(m_MinDisplay01, m_MaxDisplay01, Mathf.Clamp01(ratio01));
        return Mathf.Lerp(m_StartFill, m_EndFill, visible01);
    }

    private void OnValidate()
    {
        // 约束到 0~1，并保证区间有效
        m_StartFill = Mathf.Clamp01(m_StartFill);
        m_EndFill = Mathf.Clamp01(m_EndFill);
        if (m_EndFill < m_StartFill) m_EndFill = m_StartFill;

        m_MinDisplay01 = Mathf.Clamp01(m_MinDisplay01);
        m_MaxDisplay01 = Mathf.Clamp01(m_MaxDisplay01);
        if (m_MaxDisplay01 < m_MinDisplay01) m_MaxDisplay01 = m_MinDisplay01;
    }

    private void UpdateFollowPosition(float mappedFill01)
    {
        if (m_FollowRT == null || m_FillImage == null)
            return;

        if (m_FillImage.fillMethod != Image.FillMethod.Horizontal)
            return;

        RectTransform container = m_FillImage.rectTransform;
        float width = Mathf.Max(1f, container.rect.width);

        float t = Mathf.Clamp01(mappedFill01);

        // 如果是从右往左填充，反向一下
        if (m_FillImage.fillOrigin == (int)Image.OriginHorizontal.Right)
            t = 1f - t;

        m_FollowRT.anchoredPosition = new Vector2(t * width, 0f);
    }
    public void SetEnlarged(bool enlarged)
    {
        m_IsEnlarged = enlarged;

        if (m_PulseTarget == null && m_FillImage != null)
            m_PulseTarget = m_FillImage.rectTransform;

        if (m_PulseTarget == null)
            return;

        if (m_PulseTween != null && m_PulseTween.IsActive())
            m_PulseTween.Kill(false);

        m_PulseTarget.localScale = GetCurrentBaseScale();
    }

    private Vector3 GetCurrentBaseScale()
    {
        float scale = m_IsEnlarged ? 1.1f : 1f;
        return m_PulseBaseScale * scale;
    }
}
