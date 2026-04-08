using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "BuffRecallEffectData", menuName = "ScriptableObjects/Buff/BuffData/BuffRecallEffectData", order = 1)]
public class BuffRecallEffectData : BuffEffectData
{
    public override BuffRuntimeBase CreateRuntime(UnitCore dealer, UnitCore target, DataAssetBuff buffData) { return new BuffRuntimeRecall(dealer, target, buffData); }
}