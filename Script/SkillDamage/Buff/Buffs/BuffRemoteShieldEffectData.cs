using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "BuffRemoteShieldEffectData", menuName = "ScriptableObjects/Buff/BuffData/RemoteShieldEffectData", order = 1)]
public class BuffRemoteShieldEffectData : BuffEffectData
{
    [GenericObjectDropdown(GenericPoolingManager.GenericType.Feedback)]
    public string m_ShieldPrefabKey;
    public override BuffRuntimeBase CreateRuntime(UnitCore dealer, UnitCore target, DataAssetBuff buffData) { return new BuffRuntimeRemoteShield(dealer, target, buffData); }
}

