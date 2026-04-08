using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "BuffTrainStatusModifierEffectData", menuName = "ScriptableObjects/Buff/BuffData/TrainStatusModifierEffectData", order = 1)]
public class BuffTrainStatusModifierEffectData : BuffEffectData
{
    public DataAssetBuff m_Buff;
    public override BuffRuntimeBase CreateRuntime(UnitCore dealer, UnitCore target, DataAssetBuff buffData) { return new BuffRuntimeTrainStatusModifier(dealer, target, buffData); }
}