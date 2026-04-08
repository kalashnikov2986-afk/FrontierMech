using System;
using System.Collections.Generic;
using UnityEngine;
using static UpgradableSystemModule;

[CreateAssetMenu(fileName = "SystemUnlock_", menuName = "ScriptableObjects/Upgrade/Effects/SystemUnlock")]
public class UpgradeEffectSystemUnlock : UpgradeEffectBase
{
    [Header("Target")]
    public UpgradableSystemType m_SystemType;

    [Header("Unlock")]
    public SystemStatus m_Status = SystemStatus.Unlocked;

    public override void ApplyEffect()
    {
        UpgradableSystemModule system = GlobalGameManager.Instance.m_GlobalGameUpgradeManager.GetModuleByType(m_SystemType);
        system.SetStatus(m_Status);
    }
}