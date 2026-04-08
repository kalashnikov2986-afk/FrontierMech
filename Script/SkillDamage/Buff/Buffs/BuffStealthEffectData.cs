using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "BuffStealthEffectData", menuName = "ScriptableObjects/Buff/BuffData/StealthEffectData", order = 1)]
public class BuffStealthEffectData : BuffEffectData
{
    public override BuffRuntimeBase CreateRuntime(UnitCore dealer, UnitCore target, DataAssetBuff buffData) { return new BuffRuntimeStealth(dealer, target, buffData); }
}