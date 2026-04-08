using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using DG.Tweening;
using System;

public class GenericButton : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler,
    IPointerClickHandler, ISelectHandler, IDeselectHandler
{
    //-----------------------------------
    // 事件回调
    //-----------------------------------
    public Action m_OnHoverEnter;
    public Action m_OnHoverExit;
    public Action m_OnSelect;
    public Action m_OnDeselect;

    //-----------------------------------
    // 模式设置
    //-----------------------------------
    [Header("Mode settings")]
    public bool m_KeepSelectedOnClick = false;  // true = 点击后保持选中状态；false = 点击即触发但不保持
    public float m_AnimTime = 0.1f;

    //-----------------------------------
    // 音效枚举
    //-----------------------------------
    public enum ButtonSound { None, HoverEnter, HoverExit, Select, Deselect }
    public ButtonSound m_HoverEnterSound = ButtonSound.None;
    public ButtonSound m_HoverExitSound = ButtonSound.None;
    public ButtonSound m_SelectSound = ButtonSound.None;
    public ButtonSound m_DeselectSound = ButtonSound.None;

    //-----------------------------------
    // 外观反馈参数
    //-----------------------------------
    [Header("Scale settings")]
    public Vector3 m_NormalScale = Vector3.one;
    public Vector3 m_HoverScale = Vector3.one * 1.1f;
    public Vector3 m_SelectedScale = Vector3.one * 1.2f;

    [Header("Position offset settings")]
    // 这里偏移值是基于 anchoredPosition 的目标值，而不是 localPosition
    public Vector2 m_NormalOffset = Vector2.zero;
    public Vector2 m_HoverOffset = new Vector2(0f, 10f);
    public Vector2 m_SelectedOffset = new Vector2(0f, 20f);

    [Header("Highlight settings")]
    public Graphic m_HighlightGraphic;
    public Color m_NormalColor = Color.white;
    public Color m_HoverColor = Color.yellow;
    public Color m_SelectedColor = Color.green;

    [Header("Badge (tip) layer")]
    public GameObject m_BadgeObject;

    [Header("Content (for animations)")]
    public RectTransform m_Content;  // 已确认为 RectTransform
    private Vector2 m_AnchorPos;
    //-----------------------------------
    // 内部状态
    //-----------------------------------
    private enum ButtonState { Normal, Hover, Selected }
    private ButtonState m_CurrentState = ButtonState.Normal;

    //-----------------------------------
    // Unity 生命周期：初始化
    //-----------------------------------
    private void Awake()
    {
        Initialize();
    }
    private void Start()
    {
    }
    private void OnEnable()
    {
        //m_AnchorPos = m_Content.anchoredPosition;
        GameMain.Instance.StartDelayedTimeCall(0.5f, () => { m_AnchorPos = m_Content.anchoredPosition; });

    }
    //-----------------------------------
    // 初始化方法：无 badge、无 hover、无选中
    //-----------------------------------
    private void Initialize()
    {
        m_CurrentState = ButtonState.Normal;
        if (m_BadgeObject != null)
        {
            m_BadgeObject.SetActive(false);
        }

        if (m_Content != null)
        {
            m_Content.localScale = m_NormalScale;
            m_Content.anchoredPosition = m_NormalOffset + m_AnchorPos;
        }
        ApplyStateNormal();
    }

    //-----------------------------------
    // Unity 接口：鼠标／手柄
    //-----------------------------------
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (m_CurrentState == ButtonState.Normal)
        {
            ApplyStateHover();
            PlaySound(m_HoverEnterSound);
            m_OnHoverEnter?.Invoke();
            m_CurrentState = ButtonState.Hover;
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (m_CurrentState == ButtonState.Hover)
        {
            ApplyStateNormal();
            PlaySound(m_HoverExitSound);
            m_OnHoverExit?.Invoke();
            m_CurrentState = ButtonState.Normal;
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        HandleClick();
    }

    public void OnSelect(BaseEventData eventData)
    {
        if (m_CurrentState == ButtonState.Normal)
        {
            ApplyStateHover();
            PlaySound(m_HoverEnterSound);
            m_OnHoverEnter?.Invoke();
            m_CurrentState = ButtonState.Hover;
        }
    }

    public void OnDeselect(BaseEventData eventData)
    {
        if (m_CurrentState == ButtonState.Hover)
        {
            ApplyStateNormal();
            PlaySound(m_HoverExitSound);
            m_OnHoverExit?.Invoke();
            m_CurrentState = ButtonState.Normal;
        }
    }

    //-----------------------------------
    // 外部接口
    //-----------------------------------
    public void Select()
    {
        if (m_CurrentState == ButtonState.Selected)
            return;

        ApplyStateSelected();
        PlaySound(m_SelectSound);
        m_OnSelect?.Invoke();
        m_CurrentState = ButtonState.Selected;
    }

    public void Deselect()
    {
        if (m_CurrentState != ButtonState.Selected)
            return;

        ApplyStateNormal();
        PlaySound(m_DeselectSound);
        m_OnDeselect?.Invoke();
        m_CurrentState = ButtonState.Normal;
    }

    public void SetBadge(bool show)
    {
        if (m_BadgeObject != null)
        {
            m_BadgeObject.SetActive(show);
        }
    }

    //-----------------------------------
    // 点击处理（根据模式）
    //-----------------------------------
    private void HandleClick()
    {
        if (m_KeepSelectedOnClick)
        {
            // 保留模式：点击后维持 Selected 状态直到 Deselect 被外部调用
            Select();
        }
        else
        {
            // 无状态模式：点击触发 Selected 模拟动画，然后回 Hover 状态
            // 先进入 Selected 视觉反馈
            if (m_Content != null)
            {
                // 先停止旧动画
                m_Content.DOKill();
                m_Content.DOScale(m_SelectedScale, m_AnimTime)
                         .SetUpdate(true);
                m_Content.DOAnchorPos(m_NormalOffset + m_SelectedOffset, m_AnimTime)
                         .SetUpdate(true)
                         .OnComplete(() =>
                         {
                             // 动画完成后回 Hover 状态
                             ApplyStateHover();  // 会触发 hover 的动画
                             m_CurrentState = ButtonState.Hover;
                         });
            }
            else
            {
                ApplyStateSelected();
                m_CurrentState = ButtonState.Hover;
            }

            PlaySound(m_SelectSound);
            m_OnSelect?.Invoke();
        }
    }

    //-----------------------------------
    // 内部：状态应用方法（动画 +反馈）
    //-----------------------------------
    private void ApplyStateNormal()
    {
        if (m_Content != null)
        {
            m_Content.DOKill();
            m_Content.localScale = m_NormalScale;
            m_Content.DOAnchorPos(m_NormalOffset + m_AnchorPos, m_AnimTime)
                     .SetUpdate(true);

            m_Content.anchoredPosition = m_NormalOffset + m_AnchorPos;
        }
        if (m_HighlightGraphic != null)
        {
            m_HighlightGraphic.DOKill();
            m_HighlightGraphic.color = m_NormalColor;
        }
    }

    private void ApplyStateHover()
    {
        if (m_Content != null)
        {
            m_Content.DOKill();
            m_Content.DOScale(m_HoverScale, m_AnimTime)
                     .SetUpdate(true);
            // 使用 DOAnchorPos 而非 DOLocalMove
            m_Content.DOAnchorPos(m_HoverOffset + m_AnchorPos, m_AnimTime)
                     .SetUpdate(true);
        }
        if (m_HighlightGraphic != null)
        {
            m_HighlightGraphic.DOKill();
            m_HighlightGraphic.DOColor(m_HoverColor, m_AnimTime)
                             .SetUpdate(true);
        }
    }

    private void ApplyStateSelected()
    {
        if (m_Content != null)
        {
            m_Content.DOKill();
            m_Content.DOScale(m_SelectedScale, m_AnimTime)
                     .SetUpdate(true);
            m_Content.DOAnchorPos(m_AnchorPos + m_SelectedOffset, m_AnimTime)
                     .SetUpdate(true);
        }
        if (m_HighlightGraphic != null)
        {
            m_HighlightGraphic.DOKill();
            m_HighlightGraphic.DOColor(m_SelectedColor, m_AnimTime)
                             .SetUpdate(true);
        }
    }

    //-----------------------------------
    // 内部：播放音效（伪代码，需要你接入音效管理器） 
    //-----------------------------------
    private void PlaySound(ButtonSound sound)
    {
        if (sound == ButtonSound.None) return;
        // 假设你有一个 SoundManager.Play(sound);
    }
    //-----------------------------------
    // GenericButton - add silent visual api
    //-----------------------------------
    public void SetSelectedVisual(bool selected)
    {
        if (selected)
        {
            ApplyStateSelected();
            m_CurrentState = ButtonState.Selected;
        }
        else
        {
            ApplyStateNormal();
            m_CurrentState = ButtonState.Normal;
        }
    }
    public void SetNormalVisual()
    {
        ApplyStateNormal();
        m_CurrentState = ButtonState.Normal;
    }
}
