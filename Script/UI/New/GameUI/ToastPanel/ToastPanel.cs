using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Localization.Components;

public class ToastPanel : GenericPanelBase
{
    //-----------------------------------
    // 提示类型枚举（信息、警告、错误）
    //-----------------------------------
    public enum HintType
    {
        Info,
        Warning,
        Error
    }

    //-----------------------------------
    // Toast 滑动方向枚举
    //-----------------------------------
    public enum ToastDirection
    {
        FromRight,
        FromTop
    }

    //-----------------------------------
    // 动画状态
    //-----------------------------------
    private enum ToastAnimState
    {
        Hidden,
        Showing,
        Waiting,
        Hiding
    }

    [Header("UI Elements")]
    public TextMeshProUGUI m_TitleText;
    public TextMeshProUGUI m_ContentText;
    public List<Image> m_IconImages;

    [Header("Animation Settings")]
    public float m_ShowDuration = 2.0f;
    public ToastDirection m_SlideDirection = ToastDirection.FromRight;

    private HintType m_HintType = HintType.Info;

    private RectTransform m_AnimatedRect;
    private Vector2 m_ShownContentPosition;
    private Vector2 m_OffscreenContentPosition;

    private float m_PanelWidth;
    private float m_PanelHeight;

    [SerializeField] private LocalizeStringEvent m_TitleTextLocale;
    [SerializeField] private LocalizeStringEvent m_ContentTextLocale;

    [Header("Train State Visual (Optional)")]
    [SerializeField] private List<Image> m_ColorChangeImages;
    [SerializeField] private bool m_HideIconsForRawTrainState = true;
    [SerializeField] private bool m_UseThemeColorOnContentText = false;

    //-----------------------------------
    // Update 动画字段
    //-----------------------------------
    private ToastAnimState m_AnimState = ToastAnimState.Hidden;
    private Vector2 m_AnimStartPosition;
    private Vector2 m_AnimTargetPosition;
    private float m_AnimElapsed = 0.0f;
    private float m_WaitElapsed = 0.0f;

    //-----------------------------------
    // 初始化面板：缓存 RectTransform、初始位置
    //-----------------------------------
    protected override void Awake()
    {
        base.Awake();

        m_AnimatedRect = m_Root;
        m_ShownContentPosition = m_AnimatedRect.anchoredPosition;

        RefreshSlidePositions();
    }

    //-----------------------------------
    // 尺寸变化时刷新滑动位置
    //-----------------------------------
    protected virtual void OnRectTransformDimensionsChange()
    {
        if (m_AnimatedRect == null)
        {
            return;
        }

        RefreshSlidePositions();
    }

    //-----------------------------------
    // Update：驱动显示/等待/隐藏
    //-----------------------------------
    private void Update()
    {
        if (m_AnimState == ToastAnimState.Hidden)
        {
            return;
        }

        float deltaTime = GetAnimationDeltaTime();

        switch (m_AnimState)
        {
            case ToastAnimState.Showing:
                {
                    UpdateMove(deltaTime, EaseOutCubic);

                    if (m_AnimElapsed >= m_SlideDuration)
                    {
                        m_AnimatedRect.anchoredPosition = m_ShownContentPosition;
                        m_AnimState = ToastAnimState.Waiting;
                        m_WaitElapsed = 0.0f;
                    }

                    break;
                }

            case ToastAnimState.Waiting:
                {
                    m_WaitElapsed += deltaTime;

                    if (m_WaitElapsed >= m_ShowDuration)
                    {
                        BeginHide();
                    }

                    break;
                }

            case ToastAnimState.Hiding:
                {
                    UpdateMove(deltaTime, EaseInCubic);

                    if (m_AnimElapsed >= m_SlideDuration)
                    {
                        m_AnimatedRect.anchoredPosition = m_ShownContentPosition;
                        m_AnimState = ToastAnimState.Hidden;
                        gameObject.SetActive(false);
                    }

                    break;
                }
        }
    }

    //-----------------------------------
    // 刷新滑动相关位置
    //-----------------------------------
    private void RefreshSlidePositions()
    {
        if (m_AnimatedRect == null)
        {
            return;
        }

        m_PanelWidth = m_AnimatedRect.rect.width;
        m_PanelHeight = m_AnimatedRect.rect.height;

        switch (m_SlideDirection)
        {
            case ToastDirection.FromRight:
                {
                    m_OffscreenContentPosition = m_ShownContentPosition + new Vector2(m_PanelWidth, 0.0f);
                    break;
                }

            case ToastDirection.FromTop:
                {
                    m_OffscreenContentPosition = m_ShownContentPosition + new Vector2(0.0f, m_PanelHeight);
                    break;
                }
        }
    }

    //-----------------------------------
    // 显示提示面板：设置文本、图标、动画并自动隐藏
    //-----------------------------------
    public void Show(string title, string content, HintType hintType, float time)
    {
        m_HintType = hintType;
        m_ShowDuration = time;

        if (m_TitleTextLocale != null)
        {
            m_TitleTextLocale.StringReference.TableEntryReference = title;
            m_TitleTextLocale.RefreshString();
        }

        if (m_ContentTextLocale != null)
        {
            m_ContentTextLocale.StringReference.TableEntryReference = content;
            m_ContentTextLocale.RefreshString();
        }

        SetIcon(m_HintType);
        RestoreDefaultRawVisual();

        PlayShowAnimation();
    }

    //-----------------------------------
    // 根据提示类型切换图标显示
    //-----------------------------------
    private void SetIcon(HintType hintType)
    {
        for (int i = 0; i < m_IconImages.Count; i++)
        {
            if (m_IconImages[i] != null)
            {
                m_IconImages[i].gameObject.SetActive(i == (int)hintType);
            }
        }
    }

    //-----------------------------------
    // 隐藏提示面板：执行隐藏动画后禁用 GameObject
    //-----------------------------------
    public void Hide()
    {
        if (!gameObject.activeSelf && m_AnimState == ToastAnimState.Hidden)
        {
            return;
        }

        RefreshSlidePositions();
        BeginHide();
    }

    //-----------------------------------
    // 列车状态专用：不走本地化图标逻辑，直接写文本和主题色
    //-----------------------------------
    public void ShowTrainState(string title, string content, Color themeColor, float time)
    {
        m_ShowDuration = time;

        if (m_HideIconsForRawTrainState)
        {
            SetAllIconsVisible(false);
        }

        if (m_TitleTextLocale != null)
        {
            m_TitleTextLocale.StringReference.TableEntryReference = title;
            m_TitleTextLocale.RefreshString();
        }

        if (m_ContentTextLocale != null)
        {
            m_ContentTextLocale.StringReference.TableEntryReference = content;
            m_ContentTextLocale.RefreshString();
        }

        ApplyRawThemeColor(themeColor);

        PlayShowAnimation();
    }

    //-----------------------------------
    // 批量隐藏 / 显示 icon
    //-----------------------------------
    private void SetAllIconsVisible(bool visible)
    {
        for (int i = 0; i < m_IconImages.Count; i++)
        {
            if (m_IconImages[i] != null)
            {
                m_IconImages[i].gameObject.SetActive(visible);
            }
        }
    }

    //-----------------------------------
    // 应用纯文本 Toast 的主题色
    //-----------------------------------
    private void ApplyRawThemeColor(Color themeColor)
    {
        for (int i = 0; i < m_ColorChangeImages.Count; i++)
        {
            if (m_ColorChangeImages[i] != null)
            {
                Color color = themeColor;
                color.a = m_ColorChangeImages[i].color.a;
                m_ColorChangeImages[i].color = color;
            }
        }

        if (m_UseThemeColorOnContentText && m_ContentText != null)
        {
            m_ContentText.color = themeColor;
        }
    }

    //-----------------------------------
    // 恢复旧 Toast 使用时的默认视觉
    //-----------------------------------
    private void RestoreDefaultRawVisual()
    {
        if (m_TitleText != null)
        {
            m_TitleText.color = Color.white;
        }

        if (m_ContentText != null)
        {
            m_ContentText.color = Color.white;
        }
    }

    //-----------------------------------
    // 开始播放显示动画
    //-----------------------------------
    private void PlayShowAnimation()
    {
        gameObject.SetActive(true);

        RefreshSlidePositions();

        m_AnimatedRect.anchoredPosition = m_OffscreenContentPosition;

        m_AnimStartPosition = m_OffscreenContentPosition;
        m_AnimTargetPosition = m_ShownContentPosition;
        m_AnimElapsed = 0.0f;
        m_WaitElapsed = 0.0f;
        m_AnimState = ToastAnimState.Showing;
    }

    //-----------------------------------
    // 开始播放隐藏动画
    //-----------------------------------
    private void BeginHide()
    {
        m_AnimStartPosition = m_AnimatedRect.anchoredPosition;
        m_AnimTargetPosition = m_OffscreenContentPosition;
        m_AnimElapsed = 0.0f;
        m_WaitElapsed = 0.0f;
        m_AnimState = ToastAnimState.Hiding;
    }

    //-----------------------------------
    // 更新位移动画
    //-----------------------------------
    private void UpdateMove(float deltaTime, System.Func<float, float> easeFunc)
    {
        if (m_SlideDuration <= 0.0f)
        {
            m_AnimElapsed = m_SlideDuration;
            m_AnimatedRect.anchoredPosition = m_AnimTargetPosition;
            return;
        }

        m_AnimElapsed += deltaTime;

        float t = Mathf.Clamp01(m_AnimElapsed / m_SlideDuration);
        float easedT = easeFunc(t);

        m_AnimatedRect.anchoredPosition = Vector2.LerpUnclamped(m_AnimStartPosition, m_AnimTargetPosition, easedT);
    }

    //-----------------------------------
    // 获取动画 deltaTime
    //-----------------------------------
    private float GetAnimationDeltaTime()
    {
        if (m_IgnoreTimeScale)
        {
            return Time.unscaledDeltaTime;
        }

        return Time.deltaTime;
    }

    //-----------------------------------
    // Ease.OutCubic
    //-----------------------------------
    private float EaseOutCubic(float t)
    {
        float inv = 1.0f - t;
        return 1.0f - inv * inv * inv;
    }

    //-----------------------------------
    // Ease.InCubic
    //-----------------------------------
    private float EaseInCubic(float t)
    {
        return t * t * t;
    }
}