using System.Collections.Generic;
using UnityEngine;

public class BuffRuntimeEvade : BuffRuntimeBase
{
    private BuffEvadeEffectData m_EffectData;
    public BuffRuntimeEvade(UnitCore dealer, UnitCore target, DataAssetBuff buffData)
        : base(dealer, target, buffData)
    {
        m_EffectData = m_BuffData.m_Effect as BuffEvadeEffectData;
    }

    public override void StartBuff()
    {
        base.StartBuff();
        //m_Target.GetActionAbilitySystem().Apply((int)
        //    ActionAbilitySystem.AbilityAction.BeDamage,
        //    ActionAbilitySystem.AbilityOp.Block);
    }
    public override void EndBuff()
    {
        base.EndBuff();
        //base.StartBuff();
        //m_Target.GetActionAbilitySystem().Apply((int)
        //    ActionAbilitySystem.AbilityAction.BeDamage,
        //    ActionAbilitySystem.AbilityOp.Unblock);
    }
}
