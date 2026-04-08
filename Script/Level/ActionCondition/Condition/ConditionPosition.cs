using UnityEngine;

//-----------------------------------
// ConditionPosition
// 玩家进入指定半径范围时触发
//-----------------------------------
public class ConditionPosition : ConditionBase
{
    public Transform m_Transform;
    public Vector3 m_TargetPosition;
    public float m_Radius;

    protected override void ConditionUpdate() { }

    protected override bool InternalCheckCondition()
    {
        if (m_Transform != null)
            m_TargetPosition = m_Transform.position;

        UnitCore uc = LevelUnitManager.Instance.GetCurrentControl();
        return Vector3.Distance(uc.transform.position, m_TargetPosition) <= m_Radius;
    }
}
