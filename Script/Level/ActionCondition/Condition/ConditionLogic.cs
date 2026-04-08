using UnityEngine;

//-----------------------------------
// ConditionLogic
// 逻辑型条件（Always / 手动Trigger / 计数）
//-----------------------------------
public class ConditionLogic : ConditionBase
{
    public enum Logic { Always, Trigger, Count }
    public Logic m_Logic;

    private bool m_bTrigger = false;
    private int m_Count = 0;
    [SerializeField] private int m_CountTrigger = 3;

    protected override void ConditionUpdate() { }

    protected override bool InternalCheckCondition()
    {
        if (LevelCombatLevelManager.Instance.m_LevelCombatPhaseSwitcher.GetCurPhaseEnum()
            != CombatLevelPhase.Phase.GamePlayPhase)
            return false;

        if (m_Logic == Logic.Always) return true;
        if (m_Logic == Logic.Trigger) return m_bTrigger;
        if (m_Logic == Logic.Count) return m_Count == m_CountTrigger;
        return false;
    }

    public void Trigger()
    {
        if (m_Logic == Logic.Trigger) m_bTrigger = true;
        if (m_Logic == Logic.Count) m_Count++;
    }
}
