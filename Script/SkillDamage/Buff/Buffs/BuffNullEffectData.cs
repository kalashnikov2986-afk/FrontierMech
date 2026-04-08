using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "BuffNullEffectData", menuName = "ScriptableObjects/Buff/BuffData/NullEffectData", order = 1)]
public class BuffNullEffectData : BuffEffectData
{
    public override BuffRuntimeBase CreateRuntime(UnitCore dealer, UnitCore target, DataAssetBuff buffData) { return new BuffRuntimeNull(dealer, target, buffData); }
}
