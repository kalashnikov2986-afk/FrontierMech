using System;
using UnityEngine;

//-----------------------------------
// LevelCombatPhase
//-----------------------------------
public class LevelCombatPhaseSwitcher
{
    private readonly LevelCombatLevelManager m_Manager;
    
    private CombatLevelPhase m_CurPhase;            // 当前阶段实例
    private CombatLevelPhase m_NextPhase;           // 等待切换的下一阶段

    // 切换过渡时长（Fade 黑入）
    private float m_BlackTime;                      // 阶段切换黑屏时间
    private float m_FadeInTime;                     // 阶段切换淡入时间

    // 三个阶段实例
    //private CombatLevelTacticalPhase m_TacticalPhase; // 战术阶段
    private CombatLevelGamePlayPhase m_GamePlayPhase; // 战斗阶段
    private CombatLevelFinishPhase m_FinishPhase;     // 收尾阶段
    public LevelCombatPhaseSwitcher(LevelCombatLevelManager manager)
    {
        m_Manager = manager;
        InitializePhases(CombatLevelPhase.Phase.GamePlayPhase, m_Manager.m_InitialBoundary, m_Manager.m_InitialWaitTime);
    }

    //-----------------------------------
    // 初始化阶段系统（等价于原先在 Manager.Initialize() 中的阶段初始化与首次入场）
    //-----------------------------------
    public void InitializePhases(CombatLevelPhase.Phase initialPhase, Vector2 initialBoundary, float initialWaitTime)
    {
        // 初始化所有阶段实例（原样）
        //m_TacticalPhase = new CombatLevelTacticalPhase();
        m_GamePlayPhase = new CombatLevelGamePlayPhase();
        m_FinishPhase = new CombatLevelFinishPhase();

        // 按初始阶段入场（与原逻辑一致）
        if (initialPhase == CombatLevelPhase.Phase.GamePlayPhase)
        {
            RequestNextCombatPhase(m_GamePlayPhase, 0.6f, 0.3f);
        }
        //else if (initialPhase == CombatLevelPhase.Phase.TacticalPhase)
        //{
            //m_TacticalPhase.m_WaitTime = initialWaitTime;
            //m_TacticalPhase.m_Boundary = initialBoundary;
            //RequestNextCombatPhase(m_TacticalPhase, 0.6f, 0.3f);
        //}
    }

    //-----------------------------------
    // 每帧驱动：处理切换与当前阶段 Update（原 Manager.Update 内对应片段）
    //-----------------------------------
    public void Tick()
    {
        // 切换点：保证 Exit -> Enter 原子性（原样）
        if (m_NextPhase != null)
        {
            if (m_CurPhase != null)
                m_CurPhase.ExitPhase();                // 退出当前阶段

            m_NextPhase.EnterPhase(m_BlackTime, m_FadeInTime); // 进入下一阶段（使用暂存的过渡时长）
            m_CurPhase = m_NextPhase;                 // 更新当前阶段
            m_NextPhase = null;                       // 清空等待阶段
        }

        // 暂停保护：只停阶段逻辑（原样）
        if (!GameMain.Instance.IsPauseGame())
        {
            m_CurPhase?.UpdatePhase();
        }
    }

    //-----------------------------------
    // 请求下一个阶段（由外部或当前阶段触发）
    // blackTime / fadeInTime 由下一个阶段入场时消化（原样）
    //-----------------------------------
    public void RequestNextCombatPhase(CombatLevelPhase phase, float blackTime, float fadeInTime)
    {
        m_BlackTime = blackTime;
        m_FadeInTime = fadeInTime;
        m_NextPhase = phase;
    }
    /*
    //-----------------------------------
    // 切换到“战术阶段”：先 FadeOut，再进入 TacticalPhase（原样）
    //-----------------------------------
    public void RequestTacticalPhase(float waitTime, Vector2 boundary, float fadeOutTime, float fadeInTime)
    {
        m_TacticalPhase.m_WaitTime = waitTime;
        m_TacticalPhase.m_Boundary = boundary;

        LevelUIManager.Instance.m_CommonUI.m_ScreenFaderPanel.FadeOut(fadeOutTime, () =>
        {
            RequestNextCombatPhase(m_TacticalPhase, 0, fadeInTime);
        });
    }
    */
    //-----------------------------------
    // 切换到“战斗阶段”（原样，且保持阶段计数+1 仍作用于 Manager）
    //-----------------------------------
    public void RequestGamePlayPhase(float fadeOutTime, float fadeInTime)
    {
        LevelUIManager.Instance.m_CommonUI.m_ScreenFaderPanel.FadeThroughBlack(fadeOutTime, 0.5f, fadeInTime, () =>
        {
            RequestNextCombatPhase(m_GamePlayPhase, 0, fadeInTime);
        });
    }

    //-----------------------------------
    // 切换到“收尾阶段”（胜/败）（原样）
    //-----------------------------------
    public void RequestFinishPhase(bool bWin, float fadeOutTime, float fadeInTime)
    {
        m_FinishPhase.m_FinishState = bWin
            ? CombatLevelFinishPhase.FinishState.Win
            : CombatLevelFinishPhase.FinishState.Lose;

        LevelUIManager.Instance.m_CommonUI.m_ScreenFaderPanel.FadeThroughBlack(fadeOutTime, 0.5f, fadeInTime, () =>
        {
            RequestNextCombatPhase(m_FinishPhase, 0, 0);
        });
    }

    //-----------------------------------
    // 查询接口（保持与原 Manager 上等价能力）
    //-----------------------------------
    public CombatLevelPhase GetCurPhase() => m_CurPhase;

    public CombatLevelPhase.Phase GetCurPhaseEnum()
    {
        if (m_CurPhase != null)
            return m_CurPhase.GetPhase();
        return CombatLevelPhase.Phase.None;
    }

    //public CombatLevelTacticalPhase GetTacticalPhase() => m_TacticalPhase;
    public CombatLevelGamePlayPhase GetGamePlayPhase() => m_GamePlayPhase;
    public CombatLevelFinishPhase GetFinishPhase() => m_FinishPhase;
}
