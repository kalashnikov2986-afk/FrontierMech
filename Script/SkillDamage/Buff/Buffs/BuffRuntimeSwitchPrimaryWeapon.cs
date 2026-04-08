using UnityEngine;

public class BuffRuntimeSwitchPrimaryWeapon : BuffRuntimeBase
{
    private BuffSwitchPrimaryWeaponEffectData m_EffectData;
    public BuffRuntimeSwitchPrimaryWeapon(UnitCore dealer, UnitCore target, DataAssetBuff buffData)
            : base(dealer, target, buffData)
    {
        m_EffectData = m_BuffData.m_Effect as BuffSwitchPrimaryWeaponEffectData;
    }

    public override void StartBuff()
    {
        base.StartBuff();
        m_Target.GetSlotWeaponSystem().EnableFire(GameConstants.BodyPartIndex.PrimarySlot, false);
        int currentWeaponIndex = m_Target.GetSlotWeaponSystem().GetSelectWeapon(GameConstants.BodyPartIndex.PrimarySlot);
        
        //if (m_EffectData.m_ApplyPhase == BuffSwitchPrimaryWeaponEffectData.ApplyPhase.Start)
        //{
            //m_Target.GetActionAbilitySystem().Apply((int)(
            //m_EffectData.m_AbilityAction),
            //ActionAbilitySystem.AbilityOp.Block);
            m_Target.GetSlotWeaponSystem().SelectWeapon(GameConstants.BodyPartIndex.PrimarySlot, 1 - currentWeaponIndex, true);
        //}
    }
    public override void EndBuff()    
    {
        base.EndBuff();
        //if (m_EffectData.m_ApplyPhase == BuffSwitchPrimaryWeaponEffectData.ApplyPhase.End)
        //{
            //m_Target.GetActionAbilitySystem().Apply((int)(
            //m_EffectData.m_AbilityAction),
            //ActionAbilitySystem.AbilityOp.Block);
        //    m_Target.GetSlotWeaponSystem().SelectWeapon(GameConstants.BodyPartIndex.PrimarySlot, m_EffectData.m_WeaponIndex, true);
        //}
        m_Target.GetSlotWeaponSystem().EnableFire(GameConstants.BodyPartIndex.PrimarySlot, true);
    }
}
