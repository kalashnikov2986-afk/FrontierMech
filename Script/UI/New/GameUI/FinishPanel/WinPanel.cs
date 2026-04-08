//-----------------------------------
// WinPanel
// 胜利面板：Title 居中停留 -> 上移 -> 子面板依次 ShowFade
//-----------------------------------
using DG.Tweening;
using System;
using UnityEngine;

public class WinPanel : GenericPanelBase//, IPointerClickHandler
{
    [Header("Refs")]
    [SerializeField] private RectTransform m_Title;

    [SerializeField] private GenericPanelBase m_ObjectiveSubPanel;
    [SerializeField] private GenericPanelBase m_RankSubPanel;
    [SerializeField] private GenericPanelBase m_RewardLootSubPanel;
    [SerializeField] private GenericPanelBase m_RewardOtherSubPanel;
    [SerializeField] private GenericPanelBase m_ButtonPanel;
    [SerializeField] private GenericButton m_CloseButton;
    [Header("Timings")]
    [SerializeField] private float m_PanelFadeInDuration = 0.25f;
    [SerializeField] private float m_TitleCenterHoldSeconds = 1.2f; // 1~2 秒
    [SerializeField] private float m_TitleMoveUpDuration = 0.35f;
    [SerializeField] private float m_SubPanelFadeDuration = 0.25f;
    [SerializeField] private float m_SubPanelInterval = 0.12f;

    [Header("Title Positions")]
    [SerializeField] private RectTransform m_TitleTopAnchor; // 推荐：在 UI 里放一个空物体做 Top 目标位置
    [SerializeField] private float m_TitleMoveUpOffsetY = 300f; // 如果没配 TopAnchor，就用偏移

    private Action m_CloseCB;

    private Sequence m_ShowSeq;
    private Vector2 m_TitleCenterPos;
    private Vector2 m_TitleTopPos;

    protected override void Awake()
    {
        base.Awake();

        if (m_Title != null)
        {
            m_TitleCenterPos = m_Title.anchoredPosition;
            RefreshTitleTopPos();
        }
        m_CloseButton.m_OnSelect += Close;
        ResetSubPanelsToHidden();
    }

    private void RefreshTitleTopPos()
    {
        if (m_Title == null)
            return;

        if (m_TitleTopAnchor != null)
        {
            // 目标：让 Title 去到 TopAnchor 的 anchoredPosition
            m_TitleTopPos = m_TitleTopAnchor.anchoredPosition;
        }
        else
        {
            // 兜底：用偏移
            m_TitleTopPos = m_TitleCenterPos + new Vector2(0f, m_TitleMoveUpOffsetY);
        }
    }

    private void ResetSubPanelsToHidden()
    {
        if (m_ObjectiveSubPanel != null) m_ObjectiveSubPanel.HideInstant();
        if (m_RankSubPanel != null) m_RankSubPanel.HideInstant();
        if (m_RewardLootSubPanel != null) m_RewardLootSubPanel.HideInstant();
        if (m_RewardOtherSubPanel != null) m_RewardOtherSubPanel.HideInstant();
        if (m_ButtonPanel != null) m_ButtonPanel.HideInstant();
        
    }

    private void KillShowSequence()
    {
        if (m_ShowSeq != null && m_ShowSeq.IsActive())
        {
            m_ShowSeq.Kill(false);
            m_ShowSeq = null;
        }
    }

    public void Show(bool bShow, Action closeCB)
    {
        LevelPostProcessManager.Instance.SetMenuOpen(bShow);

        if (bShow)
        {
            m_CloseCB = closeCB;

            gameObject.SetActive(true);

            RefreshTitleTopPos();
            KillShowSequence();

            // 标题回到中心（默认位置）
            if (m_Title != null)
            {
                m_Title.DOKill(false);
                m_Title.anchoredPosition = m_TitleCenterPos;
            }

            // 子面板先全部隐藏，避免 alpha==1 时 ShowFade 直接 return
            ResetSubPanelsToHidden();

            // 先淡入整个 WinPanel
            ShowFade(m_PanelFadeInDuration);

            // 如果你希望“面板不可点击直到四个子面板播放完”，
            // 请在 Inspector 把 WinPanel 的 m_InteractableOnShow 设为 false，
            // 然后这里最后再 SetInteractable(true)。
            BuildAndPlaySequence();
        }
        else
        {
            KillShowSequence();

            // 可选：也把子面板收回去
            ResetSubPanelsToHidden();

            HideFade(1.0f);

            m_CloseCB?.Invoke();
            m_CloseCB = null;
        }
    }

    private void BuildAndPlaySequence()
    {
        float waitBeforeMove = m_PanelFadeInDuration + m_TitleCenterHoldSeconds;

        m_ShowSeq = DOTween.Sequence();
        m_ShowSeq.SetUpdate(m_IgnoreTimeScale); // 忽略 Time.timeScale :contentReference[oaicite:2]{index=2}
        m_ShowSeq.SetAutoKill(true);

        // 等待：面板淡入完成 + 标题停留
        m_ShowSeq.AppendInterval(waitBeforeMove); // AppendInterval :contentReference[oaicite:3]{index=3}

        // Title 上移（UI 用 DOAnchorPos）:contentReference[oaicite:4]{index=4}
        if (m_Title != null)
        {
            Tween t = m_Title
                .DOAnchorPos(m_TitleTopPos, m_TitleMoveUpDuration)
                .SetEase(Ease.OutCubic)
                .SetUpdate(m_IgnoreTimeScale);

            m_ShowSeq.Append(t);
        }

        // 四个子面板依次 ShowFade
        m_ShowSeq.AppendInterval(0.05f);

        m_ShowSeq.AppendCallback(() =>
        {
            if (m_ObjectiveSubPanel != null) m_ObjectiveSubPanel.ShowFade(m_SubPanelFadeDuration);
        });
        m_ShowSeq.AppendInterval(m_SubPanelInterval);

        m_ShowSeq.AppendCallback(() =>
        {
            if (m_RankSubPanel != null) m_RankSubPanel.ShowFade(m_SubPanelFadeDuration);
        });
        m_ShowSeq.AppendInterval(m_SubPanelInterval);

        m_ShowSeq.AppendCallback(() =>
        {
            if (m_RewardLootSubPanel != null) m_RewardLootSubPanel.ShowFade(m_SubPanelFadeDuration);
        });
        m_ShowSeq.AppendInterval(m_SubPanelInterval);

        m_ShowSeq.AppendCallback(() =>
        {
            if (m_RewardOtherSubPanel != null) m_RewardOtherSubPanel.ShowFade(m_SubPanelFadeDuration);
        });
        m_ShowSeq.AppendInterval(m_SubPanelInterval);

        m_ShowSeq.AppendCallback(() =>
        {
            if (m_ButtonPanel != null) m_ButtonPanel.ShowFade(m_SubPanelFadeDuration);
        });

        m_ShowSeq.OnComplete(() =>
        {
            // 如果你把 m_InteractableOnShow 设成 false，这里再打开交互
            // SetInteractable(true);
        });
    }

    public void Close()
    {
        Show(false, null);
    }
    /*
    public void OnPointerClick(PointerEventData eventData)
    {
        Close();
    }
    */
}
