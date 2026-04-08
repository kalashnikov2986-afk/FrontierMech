using UnityEngine;

[CreateAssetMenu(fileName = "BuffDroneEffectData", menuName = "ScriptableObjects/Buff/BuffData/BuffDroneData", order = 1)]
public class BuffDroneEffectData : BuffEffectData
{
    public DataAssetTeam m_TeamData;
    public override BuffRuntimeBase CreateRuntime(UnitCore dealer, UnitCore target, DataAssetBuff buffData) { return new BuffRuntimeDrone(dealer, target, buffData); }
}