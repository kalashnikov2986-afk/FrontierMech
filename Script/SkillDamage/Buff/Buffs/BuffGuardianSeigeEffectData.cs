using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "BuffGuardianSeigeEffectData", menuName = "ScriptableObjects/Buff/BuffData/GuardianSeigeEffectData", order = 1)]
public class BuffGuardianSeigeEffectData : BuffEffectData
{
    public override BuffRuntimeBase CreateRuntime(UnitCore dealer, UnitCore target, DataAssetBuff buffData) { return new BuffRuntimeGuardianSeige(dealer, target, buffData); }
}
