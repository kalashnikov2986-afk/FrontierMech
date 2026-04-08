using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "BuffEvadeEffectData", menuName = "ScriptableObjects/Buff/BuffData/EvadeEffectData", order = 1)]
public class BuffEvadeEffectData : BuffEffectData
{
    public override BuffRuntimeBase CreateRuntime(UnitCore dealer, UnitCore target, DataAssetBuff buffData) { return new BuffRuntimeEvade(dealer, target, buffData); }
}

