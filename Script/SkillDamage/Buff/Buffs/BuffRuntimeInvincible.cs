using System.Collections.Generic;
using UnityEngine;

public class BuffRuntimeInvincible : BuffRuntimeBase
{
    private BuffInvincibleEffectData m_EffectData;
    public BuffRuntimeInvincible(UnitCore dealer, UnitCore target, DataAssetBuff buffData)
        : base(dealer, target, buffData)
    {
        m_EffectData = m_BuffData.m_Effect as BuffInvincibleEffectData;
    }

    public override void StartBuff()
    {
        base.StartBuff();
        m_Target.GetActionAbilitySystem().Apply((int)
            ActionAbilitySystem.AbilityAction.BeDamage,
            ActionAbilitySystem.AbilityOp.Block);
    }
    public override void EndBuff()
    {
        base.EndBuff();
        m_Target.GetActionAbilitySystem().Apply((int)
            ActionAbilitySystem.AbilityAction.BeDamage,
            ActionAbilitySystem.AbilityOp.Unblock);
    }
}
