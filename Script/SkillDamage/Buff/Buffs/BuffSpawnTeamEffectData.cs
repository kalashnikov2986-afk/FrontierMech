using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "BuffSpawnTeamEffectData", menuName = "ScriptableObjects/Buff/BuffData/SpawnTeamEffectData", order = 1)]
public class BuffSpawnTeamEffectData : BuffEffectData
{
    public string m_TeamGroupID;
    public override BuffRuntimeBase CreateRuntime(UnitCore dealer, UnitCore target, DataAssetBuff buffData) { return new BuffRuntimeSpawnTeam(dealer, target, buffData); }
}
