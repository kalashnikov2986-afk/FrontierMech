using System.Collections.Generic;
using UnityEngine;
[CreateAssetMenu(fileName = "BuffSwitchPrimaryWeaponEffectData", menuName = "ScriptableObjects/Buff/BuffData/BuffSwitchPrimaryWeaponEffectData", order = 1)]
public class BuffSwitchPrimaryWeaponEffectData : BuffEffectData
{
    //public enum ApplyPhase
    //{
    //    Start,
    //    End,
    //}
    //public ApplyPhase m_ApplyPhase = ApplyPhase.Start;
    //public int m_WeaponIndex;
    //[SerializeField, EnumFlags]
    public ActionAbilitySystem.AbilityAction m_AbilityAction;
    public override BuffRuntimeBase CreateRuntime(UnitCore dealer, UnitCore target, DataAssetBuff buffData) { return new BuffRuntimeSwitchPrimaryWeapon(dealer, target, buffData); }
}
