using UnityEngine;

[CreateAssetMenu(fileName = "BuffAutoAimEffectData", menuName = "ScriptableObjects/Buff/BuffData/AutoAimEffectData", order = 1)]
public class BuffAutoAimEffectData : BuffEffectData
{
    public override BuffRuntimeBase CreateRuntime(UnitCore dealer, UnitCore target, DataAssetBuff buffData) { return new BuffRuntimeAutoAim(dealer, target, buffData); }
}
