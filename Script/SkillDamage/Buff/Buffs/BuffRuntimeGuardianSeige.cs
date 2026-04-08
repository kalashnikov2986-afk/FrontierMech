using System.Collections.Generic;
using UnityEngine;

public class BuffRuntimeGuardianSeige : BuffRuntimeBase
{
    private BuffRemoteShieldEffectData m_EffectData;

    public BuffRuntimeGuardianSeige(UnitCore dealer, UnitCore target, DataAssetBuff buffData)
        : base(dealer, target, buffData)
    {
        m_EffectData = m_BuffData.m_Effect as BuffRemoteShieldEffectData;
    }
    public override void StartBuff()
    {
        base.StartBuff();
        int curIndex = m_Target.GetSlotWeaponSystem().GetSelectWeapon(GameConstants.BodyPartIndex.PrimarySlot);
        m_Target.GetSlotWeaponSystem().SelectWeapon(GameConstants.BodyPartIndex.PrimarySlot, 1 - curIndex, true);

        if(curIndex == 0)
        {
            m_Target.GetActionAbilitySystem().Apply((int)(
           ActionAbilitySystem.AbilityAction.Move),
           ActionAbilitySystem.AbilityOp.Block);
        }
        else
        {
            m_Target.GetActionAbilitySystem().Apply((int)(
           ActionAbilitySystem.AbilityAction.Move),
           ActionAbilitySystem.AbilityOp.Unblock);


        }
    }
    public override void EndBuff()
    {
        base.EndBuff();
    }
}
