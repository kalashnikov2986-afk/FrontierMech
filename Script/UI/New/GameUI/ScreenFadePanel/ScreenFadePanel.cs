using System;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

//-----------------------------------
// ScreenFadePanel
// - 控制全屏黑幕淡入淡出
// - FadeToBlack      : 透明 -> 黑（结束后保持显示）
// - FadeFromBlack    : 黑 -> 透明（结束后自动隐藏）
// - FadeThroughBlack : 透明 -> 黑 -> 透明（结束后自动隐藏）
//-----------------------------------
public class ScreenFadePanel : GenericPanelBase
{
    [SerializeField] private Image m_FadeImage;
    [SerializeField] private float m_DefaultDuration = 0.5f;
    [SerializeField] private Ease m_DefaultEase = Ease.Linear;

    private Tween m_PlayingTween;

    //-----------------------------------
    // Awake
    //-----------------------------------
    protected override void Awake()
    {
        base.Awake();
        EnsureRuntimeRefs();

        Color color = m_FadeImage.color;
        color.r = 0f;
        color.g = 0f;
        color.b = 0f;
        color.a = 0f;
        m_FadeImage.color = color;
    }

    //-----------------------------------
    // OnDestroy
    //-----------------------------------
    protected virtual void OnDestroy()
    {
        KillCurrentTween();
    }

    //-----------------------------------
    // 立即设为透明并隐藏
    //-----------------------------------
    public void SetTransparentImmediate()
    {
        EnsureRuntimeRefs();
        KillCurrentTween();

        SetFadeImageAlphaImmediate(0f);
        HidePanelImmediate();
    }

    //-----------------------------------
    // 立即设为纯黑并显示
    //-----------------------------------
    public void SetBlackImmediate()
    {
        EnsureRuntimeRefs();
        KillCurrentTween();

        ShowPanelImmediate();
        SetFadeImageAlphaImmediate(1f);

        m_IsAnimating = false;
        m_IsShown = true;
    }

    //-----------------------------------
    // FadeToBlack
    // 透明 -> 黑
    // 结束后保持 active（因为黑幕仍然在用）
    //-----------------------------------
    public void FadeToBlack(float duration = -1f, Action onComplete = null)
    {
        EnsureRuntimeRefs();
        KillCurrentTween();
        ShowPanelImmediate();

        float finalDuration = duration < 0f ? m_DefaultDuration : duration;

        m_IsAnimating = true;
        m_IsShown = true;

        m_PlayingTween = m_FadeImage
            .DOFade(1f, finalDuration)
            .SetEase(m_DefaultEase)
            .SetUpdate(m_IgnoreTimeScale)
            .OnComplete(() =>
            {
                m_PlayingTween = null;
                m_IsAnimating = false;
                m_IsShown = true;
                onComplete?.Invoke();
            });
    }

    //-----------------------------------
    // FadeFromBlack
    // 黑 -> 透明
    // 结束后自动隐藏
    //-----------------------------------
    public void FadeFromBlack(float duration = -1f, Action onComplete = null)
    {
        EnsureRuntimeRefs();
        KillCurrentTween();
        ShowPanelImmediate();
        SetFadeImageAlphaImmediate(1f);

        float finalDuration = duration < 0f ? m_DefaultDuration : duration;

        m_IsAnimating = true;
        m_IsShown = true;

        m_PlayingTween = m_FadeImage
            .DOFade(0f, finalDuration)
            .SetEase(m_DefaultEase)
            .SetUpdate(m_IgnoreTimeScale)
            .OnComplete(() =>
            {
                m_PlayingTween = null;
                HidePanelImmediate();
                onComplete?.Invoke();
            });
    }

    //-----------------------------------
    // FadeThroughBlack
    // 透明 -> 黑 -> 停留 -> 透明
    // onReachedBlack : 到达纯黑瞬间触发
    // onComplete     : 整个流程结束触发（且已自动隐藏）
    //-----------------------------------
    public void FadeThroughBlack(
        float fadeOutDuration = -1f,
        float blackHoldTime = 0f,
        float fadeInDuration = -1f,
        Action onReachedBlack = null,
        Action onComplete = null)
    {
        EnsureRuntimeRefs();
        KillCurrentTween();
        ShowPanelImmediate();

        float finalFadeOutDuration = fadeOutDuration < 0f ? m_DefaultDuration : fadeOutDuration;
        float finalFadeInDuration = fadeInDuration < 0f ? m_DefaultDuration : fadeInDuration;

        m_IsAnimating = true;
        m_IsShown = true;

        Sequence sequence = DOTween.Sequence();
        sequence.SetUpdate(m_IgnoreTimeScale);

        sequence.Append(m_FadeImage.DOFade(1f, finalFadeOutDuration).SetEase(m_DefaultEase));
        sequence.AppendCallback(() =>
        {
            onReachedBlack?.Invoke();
        });

        if (blackHoldTime > 0f)
        {
            sequence.AppendInterval(blackHoldTime);
        }

        sequence.Append(m_FadeImage.DOFade(0f, finalFadeInDuration).SetEase(m_DefaultEase));
        sequence.OnComplete(() =>
        {
            m_PlayingTween = null;
            HidePanelImmediate();
            onComplete?.Invoke();
        });

        m_PlayingTween = sequence;
    }

    //-----------------------------------
    // KillCurrentTween
    //-----------------------------------
    private void KillCurrentTween()
    {
        if (m_PlayingTween != null && m_PlayingTween.IsActive())
        {
            m_PlayingTween.Kill(false);
        }

        m_PlayingTween = null;
    }

    //-----------------------------------
    // 确保运行时引用可用
    // 兼容：对象默认 inactive，第一次使用时 Awake 可能还没帮你补引用
    //-----------------------------------
    private void EnsureRuntimeRefs()
    {
        if (m_Root == null)
        {
            m_Root = transform as RectTransform;
        }

        if (m_CanvasGroup == null)
        {
            m_CanvasGroup = gameObject.GetComponent<CanvasGroup>();
            if (m_CanvasGroup == null)
            {
                m_CanvasGroup = gameObject.AddComponent<CanvasGroup>();
            }
        }
    }

    //-----------------------------------
    // 立刻显示面板（用于开始 fade）
    // 注意：不仅要 active，还要恢复 CanvasGroup.alpha = 1
    //-----------------------------------
    private void ShowPanelImmediate()
    {
        if (!gameObject.activeSelf)
        {
            gameObject.SetActive(true);
        }

        m_CanvasGroup.alpha = 1f;
        m_CanvasGroup.interactable = m_InteractableOnShow;
        m_CanvasGroup.blocksRaycasts = m_BlocksRaycastsOnShow;

        Color color = m_FadeImage.color;
        color.r = 0f;
        color.g = 0f;
        color.b = 0f;
        m_FadeImage.color = color;
    }

    //-----------------------------------
    // 立刻隐藏面板（用于完全透明后收起）
    //-----------------------------------
    private void HidePanelImmediate()
    {
        SetFadeImageAlphaImmediate(0f);

        m_IsAnimating = false;
        m_IsShown = false;

        m_CanvasGroup.alpha = 0f;
        m_CanvasGroup.interactable = false;
        m_CanvasGroup.blocksRaycasts = false;

        gameObject.SetActive(false);
    }

    //-----------------------------------
    // 保持 RGB 为黑，只改 alpha
    //-----------------------------------
    private void SetFadeImageAlphaImmediate(float alpha)
    {
        Color color = m_FadeImage.color;
        color.r = 0f;
        color.g = 0f;
        color.b = 0f;
        color.a = alpha;
        m_FadeImage.color = color;
    }
}