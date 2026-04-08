using UnityEngine;

//-----------------------------------
// ConditionDamageTargetSurvive
// 目标在指定时长内仍存活时触发
//-----------------------------------
public class ConditionDamageTargetSurvive : ConditionBase
{
    private DamageTarget m_DT;
    public float m_Duration;
    private float m_ElapsedTime;

    protected override void ConditionUpdate() { }

    protected override bool InternalCheckCondition()
    {
        if (m_ElapsedTime >= m_Duration && m_DT.m_CurDamageTargetHP > 0)
            return true;

        m_ElapsedTime += Time.deltaTime;
        return false;
    }
}
