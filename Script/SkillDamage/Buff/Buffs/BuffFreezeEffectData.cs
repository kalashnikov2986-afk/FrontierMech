using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "BuffFreezeEffectData", menuName = "ScriptableObjects/Buff/BuffData/FreezeEffectData", order = 1)]
public class BuffFreezeEffectData : BuffEffectData
{
    public override BuffRuntimeBase CreateRuntime(UnitCore dealer, UnitCore target, DataAssetBuff buffData) { return new BuffRuntimeFreeze(dealer, target, buffData); }
}
