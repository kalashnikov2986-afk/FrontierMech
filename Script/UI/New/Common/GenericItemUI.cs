//-----------------------------------
// 通用物品/技能图标 UI（GenericItemUI）
// - 支持 Highlight 与 Hover 双状态（可并存）
// - 统一位置/缩放补间，避免相互覆盖
// - 兼容冷却遮罩、就绪闪烁/放大（与原 SkillIconUI 对齐）
// - DOTween：中途打断安全（Kill 旧 Tween）
//-----------------------------------
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using DG.Tweening;
using UnityEngine.Localization.Components;

public class GenericItemUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("必需引用")]
    [SerializeField] private RectTransform m_ContentParent;     // 所有动画的父节点（建议指向 Content）
    [SerializeField] private Image m_IconImage;
    [SerializeField] private Image m_BackgroundImage;
    [SerializeField] private Image m_HighlightImage;            // 常亮/手动高亮
    [SerializeField] private Image m_HoverImage;                // 新增：Hover 专用可视层
    [SerializeField] private TextMeshProUGUI m_NameText;
    private LocalizeStringEvent m_NameLocalize;    // 绑定到 m_NameText 同节点或其上
    [Header("可选引用")]
    [SerializeField] private TextMeshProUGUI m_HotkeyText;      // 可空
    [SerializeField] private TextMeshProUGUI m_CooldownText;    // 可空

    

    [Header("高亮设置（Highlight）")]
    [SerializeField] private bool m_EnableLiftOnHighlight = true;
    [SerializeField] private float m_HighlightLiftYPixels = 16f;
    [SerializeField] private bool m_EnableScaleOnHighlight = false;
    [SerializeField] private float m_HighlightScale = 1.06f;

    [Header("悬停设置（Hover）")]
    [SerializeField] private bool m_UsePointerHover = true;     // 若为 true，自动响应鼠标 Enter/Exit
    [SerializeField] private bool m_EnableLiftOnHover = true;
    [SerializeField] private float m_HoverLiftYPixels = 10f;
    [SerializeField] private bool m_EnableScaleOnHover = true;
    [SerializeField] private float m_HoverScale = 1.04f;

    [Header("通用动画")]
    [SerializeField] private float m_StateTweenTime = 0.15f;
    [SerializeField] private Ease m_StateTweenEase = Ease.OutQuad;

    [Header("冷却设置（可选）")]
    [SerializeField] private bool m_EnableCooldown = true;
    [SerializeField] private string m_CooldownFormat = "{0:F1}s";
    [SerializeField] private bool m_IntegerCountdown = false;

    [Header("冷却遮罩")]
    [SerializeField] private Image m_CooldownMask;          // 暗色遮罩（倒计时期间显示）
    [SerializeField] private bool m_EnableMaskFill = true;
    [SerializeField] private Color m_MaskColor = new Color(0f, 0f, 0f, 0.55f);
    [SerializeField] private Image.FillMethod m_MaskFillMethod = Image.FillMethod.Radial360;
    [SerializeField] private bool m_MaskFillClockwise = false;

    [Header("就绪闪光/放大反馈（冷却结束）")]
    [SerializeField] private bool m_EnableReadyFlash = true;
    [SerializeField] private float m_ReadyBlinkDuration = 0.20f;   // 高亮图“亮-灭”一次总时长
    [SerializeField] private float m_ReadyScaleFactor = 1.12f;     // 放大系数
    [SerializeField] private float m_ReadyScaleDuration = 0.18f;   // 放大到回弹总时长
    [SerializeField] private Ease m_ReadyScaleEase = Ease.OutBack;

    [Header("提示层（Hint）")]
    [SerializeField] private Image m_HintImage;          // 流光/提示层
    [SerializeField] private bool m_HintStartsHidden = true;  // 初始是否隐藏

    [Header("事件（用于播放音效或额外逻辑）")]
    public UnityEvent OnHighlight;         // 高亮开启
    public UnityEvent OnUnhighlight;       // 高亮关闭
    public UnityEvent OnHoverEnter;        // Hover 开始
    public UnityEvent OnHoverExit;         // Hover 结束
    public UnityEvent OnCooldownStart;     // 冷却开始
    public UnityEvent OnCooldownReady;     // 冷却结束

    // 运行时状态
    private Vector2 m_ContentInitAnchoredPos;
    private Vector3 m_ContentInitScale;
    private bool m_IsHighlighted = false;
    private bool m_IsHovered = false;

    // Tween 引用（中断安全）
    private Tween m_MoveTween;
    private Tween m_ScaleTween;
    private Tween m_FlashTween;
    private Tween m_MaskFadeTween;
    private Sequence m_ReadySeq;

    // 冷却
    private Coroutine m_CooldownRoutine;
    private float m_RemainingCooldown = 0f;

    private void Awake()
    {
        if (m_ContentParent == null)
        {
            m_ContentParent = transform as RectTransform;
        }
        m_ContentInitAnchoredPos = m_ContentParent.anchoredPosition;
        m_ContentInitScale = m_ContentParent.localScale;

        if (m_NameLocalize == null && m_NameText != null)
        {
            m_NameLocalize = m_NameText.GetComponent<LocalizeStringEvent>();
        }

        if (m_HighlightImage != null) m_HighlightImage.gameObject.SetActive(false);
        if (m_HoverImage != null) m_HoverImage.gameObject.SetActive(false);
        if (m_CooldownText != null) m_CooldownText.gameObject.SetActive(false);

        if (m_CooldownMask != null)
        {
            m_CooldownMask.gameObject.SetActive(false);
            m_CooldownMask.color = m_MaskColor;

            if (m_EnableMaskFill)
            {
                m_CooldownMask.type = Image.Type.Filled;
                m_CooldownMask.fillMethod = m_MaskFillMethod;
                m_CooldownMask.fillClockwise = m_MaskFillClockwise;
                m_CooldownMask.fillAmount = 0f;
            }
            else
            {
                m_CooldownMask.type = Image.Type.Simple;
            }
        }
        if (m_HintImage != null) m_HintImage.gameObject.SetActive(!m_HintStartsHidden);
    }

    //-----------------------------------
    // 基础显示
    //-----------------------------------
    public void SetNameLocale(string nameText)
    {
        if (m_NameLocalize != null)
        {
            m_NameLocalize.StringReference.TableEntryReference = nameText;
            m_NameLocalize.RefreshString();
            // 同时确保可见
            if (m_NameText != null && !m_NameText.gameObject.activeSelf)
                m_NameText.gameObject.SetActive(true);
        }
        else
        {
            // 兼容：若未配置 Localize 组件，则退回到直接显示 entry 或回退文案
            if (m_NameText != null) m_NameText.text = nameText;
        }
    }

    public void SetHotkey(string hotkey)
    {
        if (m_HotkeyText == null) return;
        bool has = !string.IsNullOrEmpty(hotkey);
        m_HotkeyText.gameObject.SetActive(has);
        if (has) m_HotkeyText.text = hotkey;
    }

    public void SetIcon(Sprite sprite)
    {
        if (m_IconImage == null) return;
        m_IconImage.sprite = sprite;
        m_IconImage.enabled = sprite != null;
    }

    public void SetBackground(Sprite sprite)
    {
        if (m_BackgroundImage == null) return;
        m_BackgroundImage.sprite = sprite;
        m_BackgroundImage.enabled = sprite != null;
    }

    //-----------------------------------
    // Highlight（保持与旧接口一致）
    //-----------------------------------
    public void SetHighlight(bool highlight)
    {
        if (m_IsHighlighted == highlight) return;
        m_IsHighlighted = highlight;

        if (m_HighlightImage != null) m_HighlightImage.gameObject.SetActive(highlight);
        if (highlight) OnHighlight?.Invoke(); else OnUnhighlight?.Invoke();

        UpdateStateTween(); // 统一更新位置/缩放
    }

    public bool IsHighlighted()
    {
        return m_IsHighlighted;
    }

    //-----------------------------------
    // Hover（新增接口）
    //-----------------------------------
    public void SetHover(bool hover)
    {
        if (m_IsHovered == hover) return;
        m_IsHovered = hover;

        if (m_HoverImage != null) m_HoverImage.gameObject.SetActive(hover);
        if (hover) OnHoverEnter?.Invoke(); else OnHoverExit?.Invoke();

        UpdateStateTween(); // 统一更新位置/缩放
    }

    // 鼠标自动悬停（可选）
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!m_UsePointerHover) return;
        SetHover(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!m_UsePointerHover) return;
        SetHover(false);
    }

    //-----------------------------------
    // 冷却
    //-----------------------------------
    public void StartCooldown(float durationSeconds)
    {
        if (!m_EnableCooldown) return;

        if (m_CooldownRoutine != null)
        {
            StopCoroutine(m_CooldownRoutine);
            m_CooldownRoutine = null;
        }

        if (m_MaskFadeTween != null && m_MaskFadeTween.IsActive()) m_MaskFadeTween.Kill(false);
        if (m_CooldownMask != null)
        {
            m_CooldownMask.gameObject.SetActive(true);
            Color c = m_MaskColor;
            c.a = m_MaskColor.a;
            m_CooldownMask.color = c;

            if (m_EnableMaskFill) m_CooldownMask.fillAmount = 1f; // 先满后减
        }

        if (durationSeconds <= 0f)
        {
            if (m_CooldownText != null) m_CooldownText.gameObject.SetActive(false);
            FadeOutCooldownMaskQuick();
            PlayReadyBlinkAndScale();
            OnCooldownReady?.Invoke();
            return;
        }

        m_CooldownRoutine = StartCoroutine(CoCooldown(durationSeconds));
    }

    public bool IsOnCooldown()
    {
        return m_RemainingCooldown > 0f;
    }

    public void ForceReady()
    {
        if (m_CooldownRoutine != null)
        {
            StopCoroutine(m_CooldownRoutine);
            m_CooldownRoutine = null;
        }
        m_RemainingCooldown = 0f;

        if (m_CooldownText != null) m_CooldownText.gameObject.SetActive(false);

        FadeOutCooldownMaskQuick();
        PlayReadyBlinkAndScale();
        OnCooldownReady?.Invoke();
    }

    private IEnumerator CoCooldown(float duration)
    {
        OnCooldownStart?.Invoke();

        m_RemainingCooldown = duration;

        if (m_CooldownText != null) m_CooldownText.gameObject.SetActive(true);
        if (m_CooldownMask != null && !m_CooldownMask.gameObject.activeSelf)
            m_CooldownMask.gameObject.SetActive(true);

        while (m_RemainingCooldown > 0f)
        {
            m_RemainingCooldown -= Time.deltaTime;
            float showValue = Mathf.Max(0f, m_RemainingCooldown);

            if (m_CooldownText != null)
            {
                if (m_IntegerCountdown)
                    m_CooldownText.text = string.Format(m_CooldownFormat, Mathf.CeilToInt(showValue));
                else
                    m_CooldownText.text = string.Format(m_CooldownFormat, showValue);
            }

            if (m_EnableMaskFill && m_CooldownMask != null)
            {
                float ratio = Mathf.Clamp01(showValue / duration);
                m_CooldownMask.fillAmount = ratio;
            }

            yield return null;
        }

        m_RemainingCooldown = 0f;
        if (m_CooldownText != null) m_CooldownText.gameObject.SetActive(false);

        FadeOutCooldownMaskQuick();
        PlayReadyBlinkAndScale();
        OnCooldownReady?.Invoke();

        m_CooldownRoutine = null;
    }

    //-----------------------------------
    // 实用
    //-----------------------------------
    public void KillAllTweens()
    {
        if (m_MoveTween != null && m_MoveTween.IsActive()) m_MoveTween.Kill(false);
        if (m_ScaleTween != null && m_ScaleTween.IsActive()) m_ScaleTween.Kill(false);
        if (m_FlashTween != null && m_FlashTween.IsActive()) m_FlashTween.Kill(false);
        if (m_ReadySeq != null && m_ReadySeq.IsActive()) m_ReadySeq.Kill(false);
        if (m_MaskFadeTween != null && m_MaskFadeTween.IsActive()) m_MaskFadeTween.Kill(false);
    }

    private void FadeOutCooldownMaskQuick()
    {
        if (m_CooldownMask == null) return;

        if (m_MaskFadeTween != null && m_MaskFadeTween.IsActive()) m_MaskFadeTween.Kill(false);
        if (m_EnableMaskFill) m_CooldownMask.fillAmount = 0f;

        m_MaskFadeTween = m_CooldownMask.DOFade(0f, 0.12f).OnComplete(() =>
        {
            if (m_CooldownMask != null)
            {
                m_CooldownMask.gameObject.SetActive(false);
                m_CooldownMask.color = m_MaskColor;
            }
        });
    }

    private void PlayReadyBlinkAndScale()
    {
        if (!m_EnableReadyFlash) return;

        if (m_ReadySeq != null && m_ReadySeq.IsActive()) m_ReadySeq.Kill(false);

        // 计算“当前基准缩放”（考虑高亮与悬停）
        Vector3 baseScale = GetCurrentBaseScale();

        // 高亮图做一次闪烁（与旧类一致）
        Tween blinkTween = null;
        if (m_HighlightImage != null)
        {
            m_HighlightImage.gameObject.SetActive(true);
            Color hc = m_HighlightImage.color;
            hc.a = 0f;
            m_HighlightImage.color = hc;

            float half = Mathf.Max(0.02f, m_ReadyBlinkDuration * 0.5f);
            blinkTween = m_HighlightImage.DOFade(1f, half).SetLoops(2, LoopType.Yoyo)
                .OnComplete(() =>
                {
                    if (!m_IsHighlighted)
                    {
                        m_HighlightImage.gameObject.SetActive(false);
                    }
                    else
                    {
                        Color endc = m_HighlightImage.color;
                        endc.a = 1f;
                        m_HighlightImage.color = endc;
                    }
                });
        }

        // 放大→回到“当前基准”
        Tween scaleUp = m_ContentParent
            .DOScale(baseScale * m_ReadyScaleFactor, m_ReadyScaleDuration * 0.5f)
            .SetEase(m_ReadyScaleEase);

        Tween scaleDown = m_ContentParent
            .DOScale(baseScale, m_ReadyScaleDuration * 0.5f)
            .SetEase(Ease.OutQuad);

        m_ContentParent.localScale = baseScale;
        m_ReadySeq = DOTween.Sequence();
        if (blinkTween != null) m_ReadySeq.Join(blinkTween);
        m_ReadySeq.Join(scaleUp);
        m_ReadySeq.Append(scaleDown);
    }

    //-----------------------------------
    // 状态合成与补间（核心）
    //-----------------------------------
    private void UpdateStateTween()
    {
        // 目标位置：高亮上抬 + 悬停上抬 → Y 位移相加
        Vector2 targetPos = m_ContentInitAnchoredPos;
        if (m_EnableLiftOnHighlight && m_IsHighlighted)
        {
            targetPos.y += m_HighlightLiftYPixels;
        }
        if (m_EnableLiftOnHover && m_IsHovered)
        {
            targetPos.y += m_HoverLiftYPixels;
        }

        // 目标缩放：高亮缩放 × 悬停缩放（乘法叠加）
        Vector3 targetScale = GetCurrentBaseScale();

        // Kill 旧补间后开新补间
        if (m_MoveTween != null && m_MoveTween.IsActive()) m_MoveTween.Kill(false);
        if (m_ScaleTween != null && m_ScaleTween.IsActive()) m_ScaleTween.Kill(false);

        m_MoveTween = m_ContentParent.DOAnchorPos(targetPos, m_StateTweenTime).SetEase(m_StateTweenEase);
        m_ScaleTween = m_ContentParent.DOScale(targetScale, m_StateTweenTime).SetEase(m_StateTweenEase);
    }

    private Vector3 GetCurrentBaseScale()
    {
        float scale = 1f;

        if (m_EnableScaleOnHighlight && m_IsHighlighted)
        {
            scale *= m_HighlightScale;
        }
        if (m_EnableScaleOnHover && m_IsHovered)
        {
            scale *= m_HoverScale;
        }
        return m_ContentInitScale * scale;
    }
    //-----------------------------------
    // 提示层（Hint）接口 —— 仅负责可见性/资源入口
    //-----------------------------------
    /// <summary>显示/隐藏提示层（例如流光动画的 Image）。</summary>
    public void SetHintVisible(bool visible)
    {
        if (m_HintImage == null) return;
        m_HintImage.gameObject.SetActive(visible);
    }
}
