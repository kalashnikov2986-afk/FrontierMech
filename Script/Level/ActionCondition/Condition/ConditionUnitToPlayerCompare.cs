using UnityEngine;
using System.Collections.Generic;

//-----------------------------------
// ConditionUnitToPlayerCompare
// 以玩家为中心，统计特定Side单位数量并比较
//-----------------------------------
public class ConditionUnitToPlayerCompare : ConditionBase
{
    public float m_Radius;
    public GameConstants.Side m_Side;
    public enum Compare { Less, LessEqual, Greater, GreaterEqual, Equal }
    public Compare m_Compare;
    public int m_Count;

    protected override void ConditionUpdate() { }

    protected override bool InternalCheckCondition()
    {
        Transform trans = LevelUnitManager.Instance.GetCurrentControl()?.transform;
        if (!trans) return false;

        List<UnitCore> units = LevelUnitManager.Instance.GetUnitCoreBySideWithinDistance(m_Side, trans.position, m_Radius);
        int c = units.Count;
        if (m_Compare == Compare.Less) return c < m_Count;
        if (m_Compare == Compare.LessEqual) return c <= m_Count;
        if (m_Compare == Compare.Greater) return c > m_Count;
        if (m_Compare == Compare.GreaterEqual) return c >= m_Count;
        if (m_Compare == Compare.Equal) return c == m_Count;
        return false;
    }
}
