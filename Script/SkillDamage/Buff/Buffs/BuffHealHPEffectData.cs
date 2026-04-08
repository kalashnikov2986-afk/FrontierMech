using UnityEngine;

[CreateAssetMenu(fileName = "BuffHealHPEffectData", menuName = "ScriptableObjects/Buff/BuffData/HealHPEffectData", order = 1)]
public class BuffHealHPEffectData : BuffEffectData
{
    public int m_HPAmount = 100;
    public override BuffRuntimeBase CreateRuntime(UnitCore dealer, UnitCore target, DataAssetBuff buffData) { return new BuffRuntimeHealHP(dealer, target, buffData); }
}
