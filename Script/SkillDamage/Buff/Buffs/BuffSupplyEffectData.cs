using UnityEngine;

[CreateAssetMenu(fileName = "BuffSupplyEffectData", menuName = "ScriptableObjects/Buff/BuffData/BuffSupplyData", order = 1)]
public class BuffSupplyEffectData : BuffEffectData
{
    public string m_SupplyID;
    public override BuffRuntimeBase CreateRuntime(UnitCore dealer, UnitCore target, DataAssetBuff buffData) { return new BuffRuntimeSupply(dealer, target, buffData); }
}