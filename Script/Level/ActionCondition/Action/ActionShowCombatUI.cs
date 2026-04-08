using UnityEngine;

//-----------------------------------
// ActionShowCombatUI
// œ‘ æ/“˛≤ÿ’Ω∂∑UI
//-----------------------------------
public class ActionShowCombatUI : ActionBase
{
    [SerializeField] private bool m_ShowCombatUI = true;

    public override void StartExecute(ConditionBase condition)
    {
        LevelUIManager.Instance.m_CombatUI.ShowCombatUI(m_ShowCombatUI);
    }

    public override bool IsComplete() { return true; }
    public override void UpdateExecute() { }
    public override void EndExecute() { }
}
