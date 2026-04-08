using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MenuPanel : GenericPanelBase
{
    [SerializeField]
    private GenericButton m_ResumeBtn;
    [SerializeField]
    private GenericButton m_OptionsBtn;
    [SerializeField]
    private GenericButton m_GiveUpBtn;
    [SerializeField]
    private GenericButton m_ExitToMainMenuBtn;

    protected override void Awake()
    {
        base.Awake();
        m_ResumeBtn.m_OnSelect += OnResume;
        m_OptionsBtn.m_OnSelect += Options;
        m_GiveUpBtn.m_OnSelect += OnGiveUp;
        m_ExitToMainMenuBtn.m_OnSelect += OnBackToMainMenu;
    }
    public void Show(bool bShow)
    {
        LevelPostProcessManager.Instance.SetMenuOpen(bShow);
        if (bShow)
        {
            ShowFade(0.3f);
            GameMain.Instance.PauseGame(true);
            GameMain.Instance.RequestLockCursor(false, GameMain.LockLevel.InGameMenu);
        }
        else
        {
            HideFade(0.3f);
            GameMain.Instance.PauseGame(false);
            GameMain.Instance.RequestLockCursor(true, GameMain.LockLevel.InGameMenu);
        }
    }

    public bool IsShow()
    {
        return gameObject.activeSelf;
    }
    public void OnResume()
    {
        Show(false);
    }
    public void OnGiveUp()
    {
        //m_SettingPanel.gameObject.SetActive(false);
        gameObject.SetActive(true);
    }

    public void OnBackToMainMenu()
    {
        //m_SettingPanel.gameObject.SetActive(false);
        gameObject.SetActive(true);
    }
    public void Options()
    {
        gameObject.SetActive(false);
        LevelUIManager.Instance.m_CommonUI.m_SettingPanel.Show(true);
        //m_SettingPanel.gameObject.SetActive(true);
    }
    /*
    public void ExitToMainMenu()
    {
        GameCommonUI.Instance.m_ConfirmPanel.Show("ConfirmToExit", "Confirm", "Cancel", () =>
        {
            SwitchSceneContext context = GameMain.Instance.GetSwitchSceneContext();
            if (context == null || context.m_SwitchSceneType == SwitchSceneContext.SwitchSceneType.MissionToLoadout)
            {
                Time.timeScale = 1.0f;
                context.m_SwitchSceneType = SwitchSceneContext.SwitchSceneType.LoadoutToMission;
                GameMain.Instance.LoadSceneWithLoadingScene("GameMain");
            }
        }, null);
    } 

    public void ExitToDesktop()
    {
        GameCommonUI.Instance.m_ConfirmPanel.Show("ConfirmToExit", "Confirm", "Cancel", () =>
        {
            Application.Quit();
        }, null);
    }
    */
}
