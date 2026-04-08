using System.Collections.Generic;
using UnityEngine;

public class BuffRuntimeFreeze : BuffRuntimeBase
{
    private BuffFreezeEffectData m_EffectData;
    public BuffRuntimeFreeze(UnitCore dealer, UnitCore target, DataAssetBuff buffData)
        : base(dealer, target, buffData)
    {
        m_EffectData = buffData.m_Effect as BuffFreezeEffectData;
    }
    public override void StartBuff()
    {
        base.StartBuff();
        m_Target.GetActionAbilitySystem().Apply((int)(
            ActionAbilitySystem.AbilityAction.Move |
            ActionAbilitySystem.AbilityAction.Turn |
            ActionAbilitySystem.AbilityAction.Fire |
            ActionAbilitySystem.AbilityAction.UseSkill |
            ActionAbilitySystem.AbilityAction.Think),
            ActionAbilitySystem.AbilityOp.Block);
    }
    public override void EndBuff()
    {
        base.EndBuff();
        m_Target.GetActionAbilitySystem().Apply((int)(
            ActionAbilitySystem.AbilityAction.Move |
            ActionAbilitySystem.AbilityAction.Turn |
            ActionAbilitySystem.AbilityAction.Fire |
            ActionAbilitySystem.AbilityAction.UseSkill |
            ActionAbilitySystem.AbilityAction.Think),
            ActionAbilitySystem.AbilityOp.Unblock);
    }
}
