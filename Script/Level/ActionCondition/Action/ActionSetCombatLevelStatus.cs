using UnityEngine;

//-----------------------------------
// ActionSetCombatLevelStatus
// 设置战斗资源值与其UI显示状态
//-----------------------------------
public class ActionSetCombatLevelStatus : ActionBase
{
    public bool m_bSetCombatResource;
    public int m_CombatResourceValue;
    public bool m_bShowCombatResourceUI = false;
    public bool m_bCombatResourceUI = false;

    public override void StartExecute(ConditionBase condition)
    {
        //if (m_bSetCombatResource)
        //    LevelCombatLevelManager.Instance.m_LevelCombatEconomy.SetCombatResource(m_CombatResourceValue);
        //if (m_bShowCombatResourceUI)
       //     LevelUIManager.Instance.m_CommonUI.m_CombatResourceUI.Show(m_bCombatResourceUI);
    }

    public override bool IsComplete() { return true; }
    public override void UpdateExecute() { }
    public override void EndExecute() { }
}
