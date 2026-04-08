using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// ActionResetCondition
// 重置一组条件为未触发
//-----------------------------------
public class ActionResetCondition : ActionBase
{
    public List<ConditionBase> m_Conditions;

    public override void StartExecute(ConditionBase condition)
    {
        for (int i = 0; i < m_Conditions.Count; i++)
            m_Conditions[i].ResetCondition();
    }

    public override bool IsComplete() { return true; }
    public override void UpdateExecute() { }
    public override void EndExecute() { }
}
