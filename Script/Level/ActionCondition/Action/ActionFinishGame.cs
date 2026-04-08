using UnityEngine;

//-----------------------------------
// ActionFinishgame
// 请求关卡结束（胜负可选）
//-----------------------------------
public class ActionFinishgame : ActionBase
{
    public bool m_bWin = true;

    public override void StartExecute(ConditionBase condition)
    {
        LevelCombatLevelManager.Instance.m_LevelCombatPhaseSwitcher.RequestFinishPhase(m_bWin, 0.5f, 0.5f);
    }

    public override bool IsComplete() { return true; }
    public override void UpdateExecute() { }
    public override void EndExecute() { }
}
