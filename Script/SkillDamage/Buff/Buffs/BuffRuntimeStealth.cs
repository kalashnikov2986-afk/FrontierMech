using System.Collections.Generic;
using UnityEngine;

public class BuffRuntimeStealth : BuffRuntimeBase
{
    private BuffStealthEffectData m_EffectData;

    public BuffRuntimeStealth(UnitCore dealer, UnitCore target, DataAssetBuff buffData)
        : base(dealer, target, buffData)
    {
        m_EffectData = m_BuffData.m_Effect as BuffStealthEffectData;
    }
    public override void StartBuff()
    {
        base.StartBuff();
        m_Target.GetActionAbilitySystem().Apply((int)(
           ActionAbilitySystem.AbilityAction.Lock),
           ActionAbilitySystem.AbilityOp.Block);

    }
    public override void EndBuff()
    {
        base.EndBuff();
        m_Target.GetActionAbilitySystem().Apply((int)(
           ActionAbilitySystem.AbilityAction.Lock),
           ActionAbilitySystem.AbilityOp.Unblock);
    }
}
