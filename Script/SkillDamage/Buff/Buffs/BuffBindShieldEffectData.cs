using UnityEngine;

[CreateAssetMenu(fileName = "BuffBindShieldEffectData", menuName = "ScriptableObjects/Buff/BuffData/BindShieldEffectData", order = 1)]
public class BuffBindShieldEffectData : BuffEffectData
{
    [GenericObjectDropdown(GenericPoolingManager.GenericType.Feedback)]
    public string m_ShieldPrefabKey;
    public override BuffRuntimeBase CreateRuntime(UnitCore dealer, UnitCore target, DataAssetBuff buffData) { return new BuffRuntimeBindShield(dealer, target, buffData); }
}