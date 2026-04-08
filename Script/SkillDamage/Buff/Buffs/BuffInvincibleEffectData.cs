using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "BuffInvincibleEffectData", menuName = "ScriptableObjects/Buff/BuffData/InvincibleData", order = 1)]
public class BuffInvincibleEffectData : BuffEffectData
{
    public override BuffRuntimeBase CreateRuntime(UnitCore dealer, UnitCore target, DataAssetBuff buffData) { return new BuffRuntimeInvincible(dealer, target, buffData); }
}

