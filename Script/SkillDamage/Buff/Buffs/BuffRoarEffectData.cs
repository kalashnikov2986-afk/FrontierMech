using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "BuffRoarEffectData", menuName = "ScriptableObjects/Buff/BuffData/BuffRoarEffectData", order = 1)]
public class BuffRoarEffectData : BuffEffectData
{
    public override BuffRuntimeBase CreateRuntime(UnitCore dealer, UnitCore target, DataAssetBuff buffData) { return new BuffRuntimeRoar(dealer, target, buffData); }
}