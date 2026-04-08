using UnityEngine;
using System.Collections.Generic;

//-----------------------------------
// ConditionAreaSideCompare
// 区域内单位数量与指定数比较成立时触发
//-----------------------------------
public class ConditionAreaSideCompare : ConditionBase
{
    public Transform m_Position;
    public float m_Radius;
    public GameConstants.Side m_Side = GameConstants.Side.SideB;
    public enum Compare { Less, LessEqual, Greater, GreaterEqual, Equal }
    public Compare m_Compare;
    public int m_Count;

    protected override void ConditionUpdate() { }

    protected override bool InternalCheckCondition()
    {
        if (!m_Position) m_Position = transform;
        List<UnitCore> units = LevelUnitManager.Instance.GetUnitCoreBySideWithinDistance(
            m_Side, m_Position.position, m_Radius);

        int c = units.Count;
        if (m_Compare == Compare.Less) return c < m_Count;
        if (m_Compare == Compare.LessEqual) return c <= m_Count;
        if (m_Compare == Compare.Greater) return c > m_Count;
        if (m_Compare == Compare.GreaterEqual) return c >= m_Count;
        if (m_Compare == Compare.Equal) return c == m_Count;
        return false;
    }
}
