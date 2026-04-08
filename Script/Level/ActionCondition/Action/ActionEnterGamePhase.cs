using UnityEngine;

//-----------------------------------
// ActionEnterGamePhase
// 切换关卡阶段（Gameplay/Tactical/Finish）
// 可选：等待阶段切完再返回完成
//-----------------------------------
public class ActionEnterGamePhase : ActionBase
{
    public CombatLevelPhase.Phase m_Phase;
    public bool m_bWin = false;
    public bool m_bWaitFinish = false;
    public int m_CombatResourceAdd = 0;
    public float m_WaitTime = 0;
    public Vector2 m_Boundary;

    private float m_WaitTransition = 0.5f;

    public override void StartExecute(ConditionBase condition)
    {
        m_WaitTransition = 0.5f;
        //if (m_CombatResourceAdd != 0)
        //    LevelCombatLevelManager.Instance.m_LevelCombatEconomy.AddCombatResource(m_CombatResourceAdd);

        if (m_Phase == CombatLevelPhase.Phase.GamePlayPhase)
            LevelCombatLevelManager.Instance.m_LevelCombatPhaseSwitcher.RequestGamePlayPhase(0.2f, 0.2f);
        //else if (m_Phase == CombatLevelPhase.Phase.TacticalPhase)
        //    LevelCombatLevelManager.Instance.m_LevelCombatPhaseSwitcher.RequestTacticalPhase(m_WaitTime, m_Boundary, 0.2f, 0.2f);
        else if (m_Phase == CombatLevelPhase.Phase.FinishPhase)
            LevelCombatLevelManager.Instance.m_LevelCombatPhaseSwitcher.RequestFinishPhase(m_bWin, 0.5f, 0.5f);
    }

    // 若不等待则立即完成；否则等待阶段切换结束
    public override bool IsComplete()
    {
        if (!m_bWaitFinish) return true;
        if (m_WaitTransition < 0)
            return LevelCombatLevelManager.Instance.m_LevelCombatPhaseSwitcher.GetCurPhaseEnum() != m_Phase;
        return false;
    }

    public override void UpdateExecute() { m_WaitTransition -= Time.deltaTime; }
    public override void EndExecute() { }
}
