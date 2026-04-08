using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "BuffStatusModifierEffectData", menuName = "ScriptableObjects/Buff/BuffData/StatusModifierEffectData", order = 1)]
public class BuffStatusModifierEffectData : BuffEffectData
{
    public override BuffRuntimeBase CreateRuntime(UnitCore dealer, UnitCore target, DataAssetBuff buffData) { return new BuffRuntimeStatusModifier(dealer, target, buffData); }
}