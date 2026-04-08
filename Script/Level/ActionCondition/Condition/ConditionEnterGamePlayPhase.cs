using UnityEngine;

//-----------------------------------
// ConditionEnterGamePlayPhase
// 进入 GamePlayPhase 时触发
//-----------------------------------
public class ConditionEnterGamePlayPhase : ConditionBase
{
    protected override void ConditionUpdate() { }

    protected override bool InternalCheckCondition()
    {
        return LevelCombatLevelManager.Instance.m_LevelCombatPhaseSwitcher.GetCurPhaseEnum()
               == CombatLevelPhase.Phase.GamePlayPhase;
    }
}
