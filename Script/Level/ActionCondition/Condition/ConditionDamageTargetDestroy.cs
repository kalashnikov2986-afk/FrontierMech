using UnityEngine;

//-----------------------------------
// ConditionDamageTargetDestroy
// 目标破坏（HP<=0）时触发
//-----------------------------------
public class ConditionDamageTargetDestroy : ConditionBase
{
    private DamageTarget m_DT;

    protected override void ConditionUpdate() { }

    protected override bool InternalCheckCondition()
    {
        if (m_DT == null || m_DT.m_CurDamageTargetHP <= 0) return true;
        return false;
    }
}
