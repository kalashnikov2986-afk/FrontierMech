using System;
using UnityEngine;

//-----------------------------------
// LootItemTypeKey
// - 无 interface
// - 可序列化：Unity Inspector 可显示/保存
// - 工具方法：整体相等 / 一级相等 / 二级相等 / 三级相等（预留）
//-----------------------------------
[Serializable]
public struct LootItemTypeKey
{
    // 一级分类（你现在是 [Flags]，建议单物品只选一个；这里做容错：取最低位当“主类”）
    [SerializeField] private LootItemCategory m_CategoryType;

    // 二级分类（按一级类别选其中一个生效，其余保持 None）
    [SerializeField] private LootInventoryType m_InventoryType;
    [SerializeField] private LootWeaponType m_WeaponType;
    [SerializeField] private LootAmmoType m_AmmoType;
    [SerializeField] private LootGrenadeType m_GrenadeType;
    [SerializeField] private LootEquipmentType m_EquipmentType;
    [SerializeField] private LootRepairAugmentType m_RepairAugmentType;
    [SerializeField] private LootAccessCardType m_AccessCardType;
    [SerializeField] private LootToolType m_ToolType;
    [SerializeField] private LootMiscType m_MiscType;

    // 三级分类（预留）
    [SerializeField] private int m_Tier3;


    //其他
    [SerializeField] private LootUseEffectType m_LootUseEffectType;
    //-----------------------------------
    // Getters
    //-----------------------------------
    public LootItemCategory GetCategoryType() { return m_CategoryType; }
    public LootInventoryType GetInventoryType() { return m_InventoryType; }
    public LootWeaponType GetWeaponType() { return m_WeaponType; }
    public LootAmmoType GetAmmoType() { return m_AmmoType; }
    public LootGrenadeType GetGrenadeType() { return m_GrenadeType; }
    public LootEquipmentType GetEquipmentType() { return m_EquipmentType; }
    public LootRepairAugmentType GetRepairAugmentType() { return m_RepairAugmentType; }
    public LootAccessCardType GetAccessCardType() { return m_AccessCardType; }
    public LootToolType GetToolType() { return m_ToolType; }
    public LootMiscType GetMiscType() { return m_MiscType; }
    public LootUseEffectType GetLootUseEffectType() { return m_LootUseEffectType; }
    //-----------------------------------
    // 完整相等：一级 + 所有二级字段
    //-----------------------------------
    public bool Equals(LootItemTypeKey other)
    {
        return m_CategoryType == other.m_CategoryType
            && m_InventoryType == other.m_InventoryType
            && m_WeaponType == other.m_WeaponType
            && m_AmmoType == other.m_AmmoType
            && m_GrenadeType == other.m_GrenadeType
            && m_EquipmentType == other.m_EquipmentType
            && m_RepairAugmentType == other.m_RepairAugmentType
            && m_AccessCardType == other.m_AccessCardType
            && m_ToolType == other.m_ToolType
            && m_MiscType == other.m_MiscType;
    }

    public override int GetHashCode()
    {
        unchecked
        {
            int hash = 17;
            hash = hash * 31 + (int)m_CategoryType;
            hash = hash * 31 + (int)m_InventoryType;
            hash = hash * 31 + (int)m_WeaponType;
            hash = hash * 31 + (int)m_AmmoType;
            hash = hash * 31 + (int)m_GrenadeType;
            hash = hash * 31 + (int)m_EquipmentType;
            hash = hash * 31 + (int)m_RepairAugmentType;
            hash = hash * 31 + (int)m_AccessCardType;
            hash = hash * 31 + (int)m_ToolType;
            hash = hash * 31 + (int)m_MiscType;
            return hash;
        }
    }

    public static bool operator ==(LootItemTypeKey a, LootItemTypeKey b)
    {
        return a.Equals(b);
    }

    public static bool operator !=(LootItemTypeKey a, LootItemTypeKey b)
    {
        return !a.Equals(b);
    }

    //-----------------------------------
    // 一级相等：只比“主类”
    //-----------------------------------
    public bool IsSamePrimary(LootItemTypeKey other)
    {
        LootItemCategory a = GetPrimaryCategorySingle(m_CategoryType);
        LootItemCategory b = GetPrimaryCategorySingle(other.m_CategoryType);
        return a != LootItemCategory.None && a == b;
    }

    //-----------------------------------
    // 二级相等：一级相等 + 对应二级字段相等
    //-----------------------------------
    public bool IsSameSecondary(LootItemTypeKey other)
    {
        LootItemCategory a = GetPrimaryCategorySingle(m_CategoryType);
        LootItemCategory b = GetPrimaryCategorySingle(other.m_CategoryType);
        if (a == LootItemCategory.None || a != b)
            return false;

        switch (a)
        {
            case LootItemCategory.Inventory: return m_InventoryType == other.m_InventoryType;
            case LootItemCategory.Weapon: return m_WeaponType == other.m_WeaponType;
            case LootItemCategory.Ammo: return m_AmmoType == other.m_AmmoType;
            case LootItemCategory.Grenade: return m_GrenadeType == other.m_GrenadeType;
            case LootItemCategory.Equipment: return m_EquipmentType == other.m_EquipmentType;
            case LootItemCategory.RepairAugment: return m_RepairAugmentType == other.m_RepairAugmentType;
            case LootItemCategory.AccessCard: return m_AccessCardType == other.m_AccessCardType;
            case LootItemCategory.Tool: return m_ToolType == other.m_ToolType;
            case LootItemCategory.Misc: return m_MiscType == other.m_MiscType;
            default:
                return true; // 没有二级的类别：默认认为二级一致
        }
    }

    //-----------------------------------
    // 三级相等：预留（你启用三级字段后在这里补比较）
    //-----------------------------------
    public bool IsSameTertiary(LootItemTypeKey other)
    {
        return IsSameSecondary(other);
    }

    //-----------------------------------
    // Helper: 从 Flags 里取“最低位”当主类
    //-----------------------------------
    private static LootItemCategory GetPrimaryCategorySingle(LootItemCategory flags)
    {
        if (flags == LootItemCategory.None)
            return LootItemCategory.None;

        int mask = (int)flags;
        int lowestBit = mask & -mask;
        return (LootItemCategory)lowestBit;
    }
    public bool Useable()
    {
        return m_CategoryType == LootItemCategory.Grenade || m_CategoryType == LootItemCategory.RepairAugment;
    }
}
