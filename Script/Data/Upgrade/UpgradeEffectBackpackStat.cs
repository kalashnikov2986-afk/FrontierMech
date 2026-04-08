using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "BackpackStat_", menuName = "ScriptableObjects/Upgrade/Effects/BackpackStat")]
public class UpgradeEffectBackpackStat : UpgradeEffectBase
{
    [Header("Target Container")]
    public LootInventoryType m_BackpackType;

    [Header("Stat")]
    public UpgradeContainerStatType m_Stat;

    [Header("Operation")]
    public UpgradeValueOp m_Op = UpgradeValueOp.Add;

    [Header("Value")]
    public float m_Value = 0f;

    public override void ApplyEffect()
    {
        //m_Backpack; // 玩家背包数据实例
        //m_SecureBackpack; // 玩家背包数据实例
        //m_Storage; // 玩家仓库数据实例
        //m_Turrets; // 玩家炮塔实例
        InventoryDataInstance backpack = GlobalProfileManager.Instance.ActiveProfile.m_Backpack;
        if (m_BackpackType == LootInventoryType.Backpack)
        {
            backpack = GlobalProfileManager.Instance.ActiveProfile.m_Backpack;
        }
        else if (m_BackpackType == LootInventoryType.SecureBackpack)
        {
            backpack = GlobalProfileManager.Instance.ActiveProfile.m_SecureBackpack;
        }
        else if (m_BackpackType == LootInventoryType.Storage)
        {
            backpack = GlobalProfileManager.Instance.ActiveProfile.m_Storage;
        }
        else if (m_BackpackType == LootInventoryType.TurretPack)
        {
            backpack = GlobalProfileManager.Instance.ActiveProfile.m_Turrets;
        }
        if (m_Op == UpgradeValueOp.Add)
        {
            backpack.SetExtraSlotCount(backpack.GetExtraSlotCount() + (int)m_Value);
        }
        else if (m_Op == UpgradeValueOp.Set)
        {
            backpack.SetExtraSlotCount((int)m_Value);
        }
        else if (m_Op == UpgradeValueOp.Multiply)
        {
            float count = backpack.GetSlotCount() * (1.0f + m_Value);
            backpack.SetExtraSlotCount((int)(count));
        }
    }
}