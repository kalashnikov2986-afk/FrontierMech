using System;
using System.Collections.Generic;
using UnityEngine;

//[CreateAssetMenu(menuName = "ScriptableObjects/Upgrade/UpgradeEffectBase")]
public abstract class UpgradeEffectBase : ScriptableObject
{
    public enum UpgradeUnitCategory//或者使用PlayerUnitType
    {
        Mech,
        Turret,
        Train
    }

    public enum UpgradeStatType
    {
        // Common
        Attack,
        CritDamage,
        Recoil,
        FireCooldown,        // Mech/Turret

        // Mech-only / mostly
        Defense,
        MaxHP,
        Speed,

        // Backpack
        BackpackCapacity,    // Mech/Turret/Train

        // Train-only
        SkillCooldown        // Train
    }

    public enum UpgradeValueOp
    {
        Add,        // current += value
        Multiply,   // current *= value  (e.g. 1.1)
        Set         // current = value
    }

    public enum UpgradeLevelOp
    {
        Add,    // level += delta
        Set     // level = value
    }

    public enum UpgradeContainerStatType
    {
        Capacity,       // 容量：你可以解释为“格子数/体积上限/容量点数”等
        WeightLimit     // 负重上限
    }

    public abstract void ApplyEffect();
}

