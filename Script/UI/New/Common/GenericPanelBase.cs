//-----------------------------------
// HUD 面板基类（轻量）
// 功能：淡入/淡出（可自动inactive）、左右/上下滑入滑出、Pop 弹出
// 特点：DOTween 中断安全、可选忽略TimeScale、常用事件
//-----------------------------------
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using DG.Tweening;
using System;

public class GenericPanelBase : MonoBehaviour
{
    public enum SlideDirection { Left, Right, Up, Down }

    [Header("必需引用")]
    [SerializeField] protected RectTransform m_Root;          // 面板根节点（默认取自身RectTransform）
    [SerializeField] protected CanvasGroup m_CanvasGroup;     // CanvasGroup（自动补齐）

    [Header("可选：背景遮罩（Dimmer）")]
    [SerializeField] protected Image m_OverlayDimmer;         // 可选：背后半透明遮罩
    [SerializeField] protected float m_OverlayTargetAlpha = 0.4f;
    [SerializeField] protected float m_OverlayFadeDuration = 0.15f;

    [Header("通用动画参数")]
    [SerializeField] protected bool m_IgnoreTimeScale = true;         // 暂停时仍播放动画
    [SerializeField] protected bool m_AutoDeactivateOnHide = true;    // 隐藏完成后自动 SetActive(false)
    [SerializeField] protected bool m_BlockInputWhileAnimating = true;// 动画期间禁止交互

    [SerializeField] protected float m_FadeDuration = 0.2f;
    [SerializeField] protected Ease m_FadeEase = Ease.OutQuad;

    [SerializeField] protected float m_SlideDuration = 0.25f;
    [SerializeField] protected Ease m_SlideEase = Ease.OutCubic;
    [SerializeField] protected float m_OffscreenPadding = 40f;        // 滑动时离屏额外像素

    [SerializeField] protected float m_PopDuration = 0.2f;
    [SerializeField] protected float m_PopScale = 1.06f;
    [SerializeField] protected Ease m_PopEase = Ease.OutBack;

    [Header("交互切换")]
    [SerializeField] protected bool m_InteractableOnShow = true;
    [SerializeField] protected bool m_BlocksRaycastsOnShow = true;

    // 1. 在 m_PopEase 后面新增
    [SerializeField] protected Image m_FlashImage;
    [SerializeField] protected float m_FlashTargetAlpha = 0.3f;
    [SerializeField] protected float m_FlashBlinkDuration = 0.20f;
    [SerializeField] protected float m_FlashScaleFactor = 1.05f;
    [SerializeField] protected float m_FlashScaleDuration = 0.18f;
    [SerializeField] protected Ease m_FlashScaleEase = Ease.OutBack;

    [Header("事件回调（可用于播放音效等）")]
    public UnityEvent OnShowBegin;
    public UnityEvent OnShowComplete;
    public UnityEvent OnHideBegin;
    public UnityEvent OnHideComplete;

    //-----------------------------------
    // 运行时状态
    //-----------------------------------
    protected Vector2 m_ShownAnchoredPos;
    protected Vector3 m_InitScale;
    protected bool m_IsAnimating = false;
    protected bool m_IsShown = false;

    // Tween 引用（中断安全）
    protected Tween m_FadeTween;
    protected Tween m_MoveTween;
    protected Tween m_ScaleTween;
    protected Tween m_OverlayTween;
    protected Sequence m_FlashSeq;

    //-----------------------------------
    // 生命周期
    //-----------------------------------
    protected virtual void Awake()
    {
        if (m_Root == null) m_Root = transform as RectTransform;
        if (m_CanvasGroup == null)
        {
            m_CanvasGroup = gameObject.GetComponent<CanvasGroup>();
            if (m_CanvasGroup == null) m_CanvasGroup = gameObject.AddComponent<CanvasGroup>();
        }

        m_ShownAnchoredPos = m_Root.anchoredPosition;
        m_InitScale = m_Root.localScale;
        if (m_InitScale == Vector3.zero)
        {
            // 防止把(0,0,0)当作初始缩放缓存，直接兜底成(1,1,1)
            m_InitScale = Vector3.one;
            m_Root.localScale = Vector3.one;
        }
        // 初始交互状态由当前 IsActive 决定
        /*
        bool active = gameObject.activeSelf;
        m_CanvasGroup.alpha = active ? 1f : 0f;
        m_CanvasGroup.interactable = active && m_InteractableOnShow;
        m_CanvasGroup.blocksRaycasts = active && m_BlocksRaycastsOnShow;
        */
        float a = m_CanvasGroup.alpha;
        bool shown = a > 0.001f;
        m_IsShown = shown;
        m_IsAnimating = false;
        m_CanvasGroup.interactable = shown && m_InteractableOnShow;
        m_CanvasGroup.blocksRaycasts = shown && m_BlocksRaycastsOnShow;

        if (m_OverlayDimmer != null)
        {
            Color c = m_OverlayDimmer.color;
            c.a = 0f;
            m_OverlayDimmer.color = c;
            m_OverlayDimmer.gameObject.SetActive(false);
        }
        ResetFlashVisual();
    }

    protected virtual void OnDisable()
    {
        if (!Application.isPlaying)
            return;     // 退出 Play / 关场景时别再动 DOTween
        KillAllTweens();
        m_IsAnimating = false;
        ResetFlashVisual();
    }

    //-----------------------------------
    // 常用即时接口（无动画）
    //-----------------------------------
    public void ShowInstant()
    {
        KillAllTweens();
        gameObject.SetActive(true);
        m_IsShown = true; m_IsAnimating = false;

        m_Root.anchoredPosition = m_ShownAnchoredPos;
        if (m_InitScale == Vector3.zero)
            m_InitScale = Vector3.one;
        m_Root.localScale = m_InitScale;

        m_CanvasGroup.alpha = 1f;
        m_CanvasGroup.interactable = m_InteractableOnShow;
        m_CanvasGroup.blocksRaycasts = m_BlocksRaycastsOnShow;

        if (m_OverlayDimmer != null)
        {
            m_OverlayDimmer.gameObject.SetActive(true);
            Color c = m_OverlayDimmer.color; c.a = m_OverlayTargetAlpha; m_OverlayDimmer.color = c;
        }
        OnShow(true);
    }

    protected virtual void OnShow(bool v){}

    public void ShowDev(bool b)
    {
        gameObject.SetActive(b);
        m_IsShown = b;
        m_IsAnimating = false;
        m_CanvasGroup.alpha = b?1.0f: 0;
        OnShow(true);
    }

    public void HideInstant()
    {
        KillAllTweens();
        m_IsShown = false; m_IsAnimating = false;

        m_CanvasGroup.alpha = 0f;
        m_CanvasGroup.interactable = false;
        m_CanvasGroup.blocksRaycasts = false;

        if (m_OverlayDimmer != null)
        {
            Color c = m_OverlayDimmer.color; c.a = 0f; m_OverlayDimmer.color = c;
            m_OverlayDimmer.gameObject.SetActive(false);
        }

        if (m_AutoDeactivateOnHide) gameObject.SetActive(false);
        OnShow(false);
    }

    public void Toggle(bool show)
    {
        if (show) ShowFade();
        else HideFade();
    }

    //-----------------------------------
    // 淡入 / 淡出
    //-----------------------------------
    public void ShowFade(float duration = -1f)
    {
        //if (m_CanvasGroup.alpha == 1.0f)
        //    return;
        PrepareShow();
        float d = duration > 0f ? duration : m_FadeDuration;

        OnShowBegin?.Invoke();
        m_FadeTween = m_CanvasGroup
            .DOFade(1f, d)
            .SetEase(m_FadeEase)
            .SetUpdate(m_IgnoreTimeScale)
            .OnComplete(() =>
            {
                EndShow();
                OnShowComplete?.Invoke();
            });

        FadeOverlay(true, m_OverlayFadeDuration);
        OnShow(true);
    }

    public void HideFade(float duration = -1f)
    {
        //if (m_CanvasGroup.alpha == 0)
        //    return;
        if (!BeginHide()) return;
        float d = duration > 0f ? duration : m_FadeDuration;

        OnHideBegin?.Invoke();
        m_FadeTween = m_CanvasGroup
            .DOFade(0f, d)
            .SetEase(m_FadeEase)
            .SetUpdate(m_IgnoreTimeScale)
            .OnComplete(() =>
            {
                EndHide();
                OnHideComplete?.Invoke();
            });

        FadeOverlay(false, m_OverlayFadeDuration);
        OnShow(false);
    }

    //-----------------------------------
    // 滑入 / 滑出
    //-----------------------------------
    public void ShowSlideIn(SlideDirection dir, float duration = -1f)
    {
        PrepareShow();
        float d = duration > 0f ? duration : m_SlideDuration;

        Vector2 from = ComputeOffscreenPos(dir);
        m_Root.anchoredPosition = from;

        OnShowBegin?.Invoke();
        m_MoveTween = m_Root
            .DOAnchorPos(m_ShownAnchoredPos, d)
            .SetEase(m_SlideEase)
            .SetUpdate(m_IgnoreTimeScale)
            .OnComplete(() =>
            {
                EndShow();
                OnShowComplete?.Invoke();
            });

        // 同时淡入（更柔和），不需要可删除
        m_CanvasGroup.alpha = 0f;
        m_FadeTween = m_CanvasGroup
            .DOFade(1f, Mathf.Min(d, m_FadeDuration))
            .SetEase(m_FadeEase)
            .SetUpdate(m_IgnoreTimeScale);

        FadeOverlay(true, m_OverlayFadeDuration);
        OnShow(true);
    }

    public void HideSlideOut(SlideDirection dir, float duration = -1f)
    {
        if (!BeginHide()) return;
        float d = duration > 0f ? duration : m_SlideDuration;

        Vector2 to = ComputeOffscreenPos(dir);

        OnHideBegin?.Invoke();
        m_MoveTween = m_Root
            .DOAnchorPos(to, d)
            .SetEase(m_SlideEase)
            .SetUpdate(m_IgnoreTimeScale)
            .OnComplete(() =>
            {
                EndHide();
                OnHideComplete?.Invoke();
            });

        // 同时淡出（更柔和），不需要可删除
        m_FadeTween = m_CanvasGroup
            .DOFade(0f, Mathf.Min(d, m_FadeDuration))
            .SetEase(m_FadeEase)
            .SetUpdate(m_IgnoreTimeScale);

        FadeOverlay(false, m_OverlayFadeDuration);
        OnShow(false);
    }

    //-----------------------------------
    // Pop 弹入 / 弹出
    //-----------------------------------
    public void ShowPop(float duration = -1f)
    {
        PrepareShow();
        float d = duration > 0f ? duration : m_PopDuration;
        if (m_InitScale == Vector3.zero) 
            m_InitScale = Vector3.one;
        m_Root.localScale = m_InitScale * (1f / m_PopScale);
        m_CanvasGroup.alpha = 0f;

        OnShowBegin?.Invoke();

        m_ScaleTween = m_Root
            .DOScale(m_InitScale, d)
            .SetEase(m_PopEase)
            .SetUpdate(m_IgnoreTimeScale);

        m_FadeTween = m_CanvasGroup
            .DOFade(1f, d * 0.85f)
            .SetEase(m_FadeEase)
            .SetUpdate(m_IgnoreTimeScale)
            .OnComplete(() =>
            {
                EndShow();
                OnShowComplete?.Invoke();
            });

        FadeOverlay(true, m_OverlayFadeDuration);
        OnShow(true);
    }

    public void HidePop(float duration = -1f)
    {
        if (!BeginHide()) return;
        float d = duration > 0f ? duration : m_PopDuration;

        OnHideBegin?.Invoke();

        m_ScaleTween = m_Root
            .DOScale(m_InitScale * (1f / m_PopScale), d * 0.9f)
            .SetEase(Ease.InQuad)
            .SetUpdate(m_IgnoreTimeScale);

        m_FadeTween = m_CanvasGroup
            .DOFade(0f, d)
            .SetEase(m_FadeEase)
            .SetUpdate(m_IgnoreTimeScale)
            .OnComplete(() =>
            {
                EndHide();
                OnHideComplete?.Invoke();
            });

        FadeOverlay(false, m_OverlayFadeDuration);
        OnShow(false);
    }

    //-----------------------------------
    // 其它常用接口
    //-----------------------------------
    public bool IsShown() { return m_IsShown; }
    public bool IsAnimating() { return m_IsAnimating; }

    public void SetInteractable(bool enable)
    {
        m_CanvasGroup.interactable = enable;
        m_CanvasGroup.blocksRaycasts = enable;
    }

    public void SetAlphaImmediate(float a)
    {
        m_CanvasGroup.alpha = Mathf.Clamp01(a);
    }

    public void KillAllTweens()
    {
        if (m_FadeTween != null && m_FadeTween.IsActive()) m_FadeTween.Kill(false);
        if (m_MoveTween != null && m_MoveTween.IsActive()) m_MoveTween.Kill(false);
        if (m_ScaleTween != null && m_ScaleTween.IsActive()) m_ScaleTween.Kill(false);
        if (m_OverlayTween != null && m_OverlayTween.IsActive()) m_OverlayTween.Kill(false);
        if (m_FlashSeq != null && m_FlashSeq.IsActive()) m_FlashSeq.Kill(false);

        ResetFlashVisual();
    }

    //-----------------------------------
    // 内部：显示/隐藏状态钩子
    //-----------------------------------
    protected void PrepareShow()
    {
        KillAllTweens();
        gameObject.SetActive(true);
        m_IsAnimating = true;
        m_IsShown = true;

        if (m_BlockInputWhileAnimating) SetInteractable(false);
    }

    protected bool BeginHide()
    {
        if (!gameObject.activeSelf && !m_IsShown) return false;
        KillAllTweens();
        m_IsAnimating = true;
        m_IsShown = false;

        if (m_BlockInputWhileAnimating) SetInteractable(false);
        return true;
    }

    protected void EndShow()
    {
        m_IsAnimating = false;
        m_CanvasGroup.alpha = 1f;
        m_Root.anchoredPosition = m_ShownAnchoredPos;
        if (m_InitScale == Vector3.zero)
            m_InitScale = Vector3.one;
        m_Root.localScale = m_InitScale;

        m_CanvasGroup.interactable = m_InteractableOnShow;
        m_CanvasGroup.blocksRaycasts = m_BlocksRaycastsOnShow;
    }

    protected void EndHide()
    {
        m_IsAnimating = false;
        m_CanvasGroup.alpha = 0f;
        m_CanvasGroup.interactable = false;
        m_CanvasGroup.blocksRaycasts = false;

        if (m_AutoDeactivateOnHide) gameObject.SetActive(false);
    }

    //-----------------------------------
    // 内部：计算离屏位置（基于父Rect尺寸）
    //-----------------------------------
    protected Vector2 ComputeOffscreenPos(SlideDirection dir)
    {
        RectTransform parent = m_Root.parent as RectTransform;
        float parentW = parent != null ? parent.rect.width : Screen.width;
        float parentH = parent != null ? parent.rect.height : Screen.height;

        float selfW = m_Root.rect.width;
        float selfH = m_Root.rect.height;

        float shiftX = (parentW + selfW) * 0.5f + m_OffscreenPadding;
        float shiftY = (parentH + selfH) * 0.5f + m_OffscreenPadding;

        Vector2 pos = m_ShownAnchoredPos;
        switch (dir)
        {
            case SlideDirection.Left: pos.x = m_ShownAnchoredPos.x - shiftX; break;
            case SlideDirection.Right: pos.x = m_ShownAnchoredPos.x + shiftX; break;
            case SlideDirection.Up: pos.y = m_ShownAnchoredPos.y + shiftY; break;
            case SlideDirection.Down: pos.y = m_ShownAnchoredPos.y - shiftY; break;
        }
        return pos;
    }

    //-----------------------------------
    // 内部：遮罩淡入淡出
    //-----------------------------------
    protected void FadeOverlay(bool show, float duration)
    {
        if (m_OverlayDimmer == null) return;

        if (m_OverlayTween != null && m_OverlayTween.IsActive()) m_OverlayTween.Kill(false);

        if (show)
        {
            m_OverlayDimmer.gameObject.SetActive(true);
            Color c = m_OverlayDimmer.color; c.a = m_OverlayDimmer.color.a; m_OverlayDimmer.color = c;

            m_OverlayTween = m_OverlayDimmer
                .DOFade(m_OverlayTargetAlpha, duration)
                .SetUpdate(m_IgnoreTimeScale);
        }
        else
        {
            m_OverlayTween = m_OverlayDimmer
                .DOFade(0f, duration)
                .SetUpdate(m_IgnoreTimeScale)
                .OnComplete(() =>
                {
                    if (m_OverlayDimmer != null)
                        m_OverlayDimmer.gameObject.SetActive(false);
                });
        }
    }
    public Transform GetRoot()
    {
        return m_Root;
    }
    // 6. 新增：手动调用的闪光 + 放大接口
    public void PlayFlashScale()
    {
        if (m_FlashSeq != null && m_FlashSeq.IsActive()) m_FlashSeq.Kill(false);
        ResetFlashVisual();

        Vector3 baseScale = m_Root.localScale;
        if (baseScale == Vector3.zero)
        {
            baseScale = m_InitScale == Vector3.zero ? Vector3.one : m_InitScale;
            m_Root.localScale = baseScale;
        }

        m_FlashSeq = DOTween.Sequence().SetUpdate(m_IgnoreTimeScale);

        if (m_FlashImage != null)
        {
            m_FlashImage.gameObject.SetActive(true);

            Color c = m_FlashImage.color;
            c.a = 0f;
            m_FlashImage.color = c;

            float half = Mathf.Max(0.02f, m_FlashBlinkDuration * 0.5f);
            m_FlashSeq.Join(
                m_FlashImage.DOFade(Mathf.Clamp01(m_FlashTargetAlpha), half)
                    .SetLoops(2, LoopType.Yoyo)
                    );
        }

        m_FlashSeq.Join(
            m_Root.DOScale(baseScale * m_FlashScaleFactor, m_FlashScaleDuration * 0.5f)
                .SetEase(m_FlashScaleEase)
        );

        m_FlashSeq.Append(
            m_Root.DOScale(baseScale, m_FlashScaleDuration * 0.5f)
                .SetEase(Ease.OutQuad)
        );

        m_FlashSeq.OnComplete(() =>
        {
            ResetFlashVisual();
            m_Root.localScale = baseScale;
        });
    }
    protected void ResetFlashVisual()
    {
        if (m_FlashImage == null) return;

        Color c = m_FlashImage.color;
        c.a = 0f;
        m_FlashImage.color = c;
        m_FlashImage.gameObject.SetActive(false);
    }
}
