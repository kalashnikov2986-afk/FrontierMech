using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//-------------------------------
// 结束阶段实现
//-------------------------------
public class CombatLevelFinishPhase : CombatLevelPhase
{
    public CombatLevelFinishPhase() : base() { }
    public enum FinishState
    {
        None,
        Win,
        Lose
    }
    public FinishState m_FinishState;
    public override void EnterPhase(float blackTime, float fadeTime)
    {
        //GameMain.Instance.StopGameLogic(true);
        GameMain.Instance.PauseGame(true);
        LevelUIManager.Instance.m_CombatUI.ShowCombatUI(false);
        LevelUIManager.Instance.m_CommonUI.ShowWinLoseUI();
        GameMain.Instance.StartDelayedUnscaledTimeCall(1.0f,() => 
        {
            GameMain.Instance.RequestLockCursor(false, GameMain.LockLevel.GamePhase);
            //GameMain.Instance.LockCursor(false);

            if (m_FinishState == FinishState.Win)
            {
                LevelUIManager.Instance.m_CommonUI.m_WinPanel.Show(true, () =>
                {
                    /*
                    LevelCombatReward.PendingSupply supplies = LevelCombatLevelManager.Instance.m_LevelCombatReward.GetPendingRewards();
                    LevelCombatReward.PendingSupply cpySupplies = new LevelCombatReward.PendingSupply();
                    supplies.CopyTo(cpySupplies);
                    LevelUIManager.Instance.m_CommonUI.m_PendingRewardPanel.Show(true, cpySupplies, () => 
                    {
                    //LevelUIManager.Instance.m_CommonUI.m_GameWinPanelUI.Show(true, () =>
                    //{
                        SwitchSceneContext context = GameMain.Instance.GetSwitchSceneContext();
                        if (context == null || context.m_SwitchSceneType == SwitchSceneContext.SwitchSceneType.MissionToLoadout)
                        {
                            Time.timeScale = 1.0f;
                            context.m_SwitchSceneType = SwitchSceneContext.SwitchSceneType.LoadoutToMission;
                            GameMain.Instance.LoadSceneWithLoadingScene("GameMain");
                        }
                    });
                    */
                });
                GlobalAudioManager.Instance.PlayBGMState(BGMState.Win);
                //LevelCombatLevelManager.Instance.m_LevelCombatReward.GetLevelReward();
                //LevelCombatLevelManager.Instance.m_LevelCombatReward.ApplyPendingRewards();
            }
            else if (m_FinishState == FinishState.Lose)
            {
                LevelUIManager.Instance.m_CommonUI.m_LossPanel.Show(true, () =>
                {
                    SwitchSceneContext context = GameMain.Instance.GetSwitchSceneContext();
                    if (context == null || context.m_SwitchSceneType == SwitchSceneContext.SwitchSceneType.MissionToLoadout)
                    {
                        Time.timeScale = 1.0f;
                        context.m_SwitchSceneType = SwitchSceneContext.SwitchSceneType.LoadoutToMission;
                        GameMain.Instance.LoadSceneWithLoadingScene("GameMain");
                    }
                });
                GlobalAudioManager.Instance.PlayBGMState(BGMState.Loss);
            }
        });
        //LevelUIManager.Instance.m_CommonUI.m_ScreenFader.FadeIn(blackTime, fadeTime);
        // 进入结束阶段
        
    }

    public override void UpdatePhase()
    {
        // 更新结束阶段逻辑
    }

    public override void ExitPhase()
    {
        // 退出结束阶段逻辑
        // 保存进度或清理场景
        GameMain.Instance.PauseGame(false);
        //GameMain.Instance.StopGameLogic(false);
    }

    public override Phase GetPhase()
    {
        return Phase.FinishPhase;
    }
}
