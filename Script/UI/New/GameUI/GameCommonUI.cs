using DG.Tweening;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameCommonUI : MonoBehaviour
{
    public ModalPromptPanel m_ModalPromptPanel;
    public ToastPanel m_SideToastPanel;
    public ToastPanel m_TopToastPanel;
    public ScreenFadePanel m_ScreenFaderPanel;
    public MenuPanel m_MenuPanel;
    public LossPanel m_LossPanel;
    public WinPanel m_WinPanel;
    public SettingPanel m_SettingPanel;
    //public ConfirmPanel m_ConfirmPanel;
    public ItemPromptPanel m_ItemPromptPanel;
    public QuickbarPanel m_QuickbarPanel;
    public SelfInformationPanel m_SelfInformationPanel;
    public CombatFeedPanel m_CombatFeedPanel;
    public static GameCommonUI Instance { get; private set; }

    [SerializeField]
    private CanvasGroup m_CanvasGroup;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void ShowCommonUI(bool show)
    {
        if (m_CanvasGroup == null)
            return;
        float targetAlpha = show ? 1f : 0f;
        float duration = 0.5f; // fade duration in seconds
        m_CanvasGroup.DOFade(targetAlpha, duration).SetUpdate(true);
    }
    public void ShowWinLoseUI()
    {
        m_ModalPromptPanel.HideFade(0.1f);
        m_SideToastPanel.HideFade(0.1f);
        m_TopToastPanel.HideFade(0.1f);
        //m_ConfirmPanel.ShowPanel(false, 0.1f);
        m_ItemPromptPanel.HideFade(0.1f);
        m_QuickbarPanel.HideFade(0.1f);
        m_SelfInformationPanel.HideFade(0.1f);
    }
}
