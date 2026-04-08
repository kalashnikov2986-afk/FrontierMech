using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// ConditionEliminate
// 指定单位全部死亡时触发
//-----------------------------------
public class ConditionEliminate : ConditionBase
{
    public List<UnitCore> m_Targets;

    protected override void ConditionUpdate() { }

    protected override bool InternalCheckCondition()
    {
        for (int i = 0; i < m_Targets.Count; i++)
        {
            if (m_Targets[i] != null && (m_Targets[i].GetBasicSystem().IsDead() || m_Targets[i].GetBasicSystem().IsDowned()))
                return false;
        }
        return true;
    }
}
