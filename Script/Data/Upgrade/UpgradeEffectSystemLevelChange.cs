using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "SystemLevelChange_", menuName = "ScriptableObjects/Upgrade/Effects/SystemLevelChange")]
public class UpgradeEffectSystemLevelChange : UpgradeEffectBase
{
    [Header("Target")]
    public UpgradableSystemType m_SystemType;

    [Header("Level Operation")]
    public UpgradeLevelOp m_LevelOp = UpgradeLevelOp.Add;

    [Tooltip("Add 时解释为 Delta；Set 时解释为 Level。")]
    public int m_Value = 1;

    public override void ApplyEffect()
    {
        UpgradableSystemModule system = GlobalGameManager.Instance.m_GlobalGameUpgradeManager.GetModuleByType(m_SystemType);
        if(m_LevelOp == UpgradeLevelOp.Add)
        {
            int newLevel = system.GetLevel() + m_Value;
            system.SetLevel(newLevel);
        }
        else if(m_LevelOp == UpgradeLevelOp.Set)
        {
            system.SetLevel(m_Value);
        }
    }
}