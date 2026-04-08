using System;
using UnityEngine;

//-----------------------------------
// LootReceiveFilter
// - 强类型接收过滤规则（Inspector 可配置）
// - CategoryMask 先过滤大类，然后按大类再检查对应的允许列表
// - 允许列表为空 => 不限制（只要 WARNING: 仍需 CategoryMask 命中）
//-----------------------------------
[Serializable]
public struct LootReceiveFilter
{
    [Header("Category (Flags)")]
    public LootItemCategory m_CategoryMask;

    [Header("Optional: Inventory Type (if you want to limit by item.InventoryType)")]
    public LootInventoryType[] m_AllowedInventoryTypes;

    [Header("Weapon")]
    public LootWeaponType[] m_AllowedWeaponTypes;

    [Header("Ammo")]
    public LootAmmoType[] m_AllowedAmmoTypes;

    [Header("Grenade")]
    public LootGrenadeType[] m_AllowedGrenadeTypes;

    [Header("Equipment")]
    public LootEquipmentType[] m_AllowedEquipmentTypes;

    [Header("Repair/Augment")]
    public LootRepairAugmentType[] m_AllowedRepairAugmentTypes;

    [Header("Access Card")]
    public LootAccessCardType[] m_AllowedAccessCardTypes;

    [Header("Tool")]
    public LootToolType[] m_AllowedToolTypes;

    [Header("Misc")]
    public LootMiscType[] m_AllowedMiscTypes;

    //-----------------------------------
    // Quick presets helpers (optional)
    //-----------------------------------
    public static LootReceiveFilter CreateAcceptAll()
    {
        LootReceiveFilter f = new LootReceiveFilter();
        f.m_CategoryMask = ~LootItemCategory.None; // 允许所有（你 LootItemCategory 不是从 1<<0 开始也没关系）
        return f;
    }
}

//-----------------------------------
// LootAcceptFilterUtility
// - 统一的接收过滤判断入口
//-----------------------------------
public static class LootAcceptFilterUtility
{
    //-----------------------------------
    // CanAccept (main)
    //-----------------------------------
    public static bool CanAccept(DataAssetLoot item, LootReceiveFilter filter)
    {
        if (item == null)
            return false;

        // 1) Category mask
        LootItemCategory itemCat = item.GetItemType().GetCategoryType();
        if (!CategoryMatch(filter.m_CategoryMask, itemCat))
            return false;

        // 2) Optional inventory-type limit
        if (!ListMatch(item.GetItemType().GetInventoryType(), filter.m_AllowedInventoryTypes))
            return false;

        // 3) Per-category subtype checks
        // 注意：你的 LootItemCategory 是 [Flags]，但通常单个物品只应该填一个大类。
        // 这里用“优先按主要大类”判断：如果一个物品同时勾了多个大类，你可以按需要改成“全部都要过”。
        if (HasCategory(itemCat, LootItemCategory.Weapon))
            return ListMatch(item.GetItemType().GetWeaponType(), filter.m_AllowedWeaponTypes);

        if (HasCategory(itemCat, LootItemCategory.Ammo))
            return ListMatch(item.GetItemType().GetAmmoType(), filter.m_AllowedAmmoTypes);

        if (HasCategory(itemCat, LootItemCategory.Grenade))
            return ListMatch(item.GetItemType().GetGrenadeType(), filter.m_AllowedGrenadeTypes);

        if (HasCategory(itemCat, LootItemCategory.Equipment))
            return ListMatch(item.GetItemType().GetEquipmentType(), filter.m_AllowedEquipmentTypes);

        if (HasCategory(itemCat, LootItemCategory.RepairAugment))
            return ListMatch(item.GetItemType().GetRepairAugmentType(), filter.m_AllowedRepairAugmentTypes);

        if (HasCategory(itemCat, LootItemCategory.AccessCard))
            return ListMatch(item.GetItemType().GetAccessCardType(), filter.m_AllowedAccessCardTypes);

        if (HasCategory(itemCat, LootItemCategory.Tool))
            return ListMatch(item.GetItemType().GetToolType(), filter.m_AllowedToolTypes);

        if (HasCategory(itemCat, LootItemCategory.Misc))
            return ListMatch(item.GetItemType().GetMiscType(), filter.m_AllowedMiscTypes);

        // Inventory / TaskItem / None 等等：只要 CategoryMask 过了，就默认允许
        return true;
    }

    //-----------------------------------
    // Category helpers (bitwise, avoid HasFlag in hot path)
    //-----------------------------------
    private static bool CategoryMatch(LootItemCategory filterMask, LootItemCategory itemCategory)
    {
        if (filterMask == LootItemCategory.None)
            return false;

        return (filterMask & itemCategory) != 0;
    }

    private static bool HasCategory(LootItemCategory value, LootItemCategory bit)
    {
        return (value & bit) != 0;
    }

    private static bool ListMatch(LootInventoryType value, LootInventoryType[] allowed)
    {
        if (allowed == null || allowed.Length == 0) return true;
        for (int i = 0; i < allowed.Length; i++) if (allowed[i] == LootInventoryType.None) return true;
        for (int i = 0; i < allowed.Length; i++) if (allowed[i] == value) return true;
        return false;
    }

    private static bool ListMatch(LootWeaponType value, LootWeaponType[] allowed)
    {
        if (allowed == null || allowed.Length == 0) return true;
        for (int i = 0; i < allowed.Length; i++) if (allowed[i] == LootWeaponType.None) return true;
        for (int i = 0; i < allowed.Length; i++) if (allowed[i] == value) return true;
        return false;
    }

    private static bool ListMatch(LootAmmoType value, LootAmmoType[] allowed)
    {
        if (allowed == null || allowed.Length == 0) return true;
        for (int i = 0; i < allowed.Length; i++) if (allowed[i] == LootAmmoType.None) return true;
        for (int i = 0; i < allowed.Length; i++) if (allowed[i] == value) return true;
        return false;
    }

    private static bool ListMatch(LootGrenadeType value, LootGrenadeType[] allowed)
    {
        if (allowed == null || allowed.Length == 0) return true;
        for (int i = 0; i < allowed.Length; i++) if (allowed[i] == LootGrenadeType.None) return true;
        for (int i = 0; i < allowed.Length; i++) if (allowed[i] == value) return true;
        return false;
    }

    private static bool ListMatch(LootEquipmentType value, LootEquipmentType[] allowed)
    {
        if (allowed == null || allowed.Length == 0) return true;
        for (int i = 0; i < allowed.Length; i++) if (allowed[i] == LootEquipmentType.None) return true;
        for (int i = 0; i < allowed.Length; i++) if (allowed[i] == value) return true;
        return false;
    }

    private static bool ListMatch(LootRepairAugmentType value, LootRepairAugmentType[] allowed)
    {
        if (allowed == null || allowed.Length == 0) return true;
        for (int i = 0; i < allowed.Length; i++) if (allowed[i] == LootRepairAugmentType.None) return true;
        for (int i = 0; i < allowed.Length; i++) if (allowed[i] == value) return true;
        return false;
    }

    private static bool ListMatch(LootAccessCardType value, LootAccessCardType[] allowed)
    {
        if (allowed == null || allowed.Length == 0) return true;
        for (int i = 0; i < allowed.Length; i++) if (allowed[i] == LootAccessCardType.None) return true;
        for (int i = 0; i < allowed.Length; i++) if (allowed[i] == value) return true;
        return false;
    }

    private static bool ListMatch(LootToolType value, LootToolType[] allowed)
    {
        if (allowed == null || allowed.Length == 0) return true;
        for (int i = 0; i < allowed.Length; i++) if (allowed[i] == LootToolType.None) return true;
        for (int i = 0; i < allowed.Length; i++) if (allowed[i] == value) return true;
        return false;
    }

    private static bool ListMatch(LootMiscType value, LootMiscType[] allowed)
    {
        if (allowed == null || allowed.Length == 0) return true;
        for (int i = 0; i < allowed.Length; i++) if (allowed[i] == LootMiscType.None) return true;
        for (int i = 0; i < allowed.Length; i++) if (allowed[i] == value) return true;
        return false;
    }
    //-----------------------------------
    // Ammo <-> Weapon compatibility helper (optional)
    // 用于：比如“机枪单位弹药槽只能放 MachineGunAmmo”
    //-----------------------------------
    public static bool IsAmmoCompatibleWithWeapon(LootAmmoType ammoType, LootWeaponType weaponType)
    {
        switch (weaponType)
        {
            case LootWeaponType.AutoCannon:
                return ammoType == LootAmmoType.AutoCannonAmmo;

            case LootWeaponType.MissileLauncher:
                return ammoType == LootAmmoType.MissileAmmo;

            case LootWeaponType.MachineGun:
                return ammoType == LootAmmoType.MachineGunAmmo;

            case LootWeaponType.Canon:
                return ammoType == LootAmmoType.CanonAmmo;

            case LootWeaponType.Artillery:
                return ammoType == LootAmmoType.ArtilleryAmmo;

            case LootWeaponType.FlameThrower:
                return ammoType == LootAmmoType.FlameThrowerAmmo;

            case LootWeaponType.RocketLauncher:
                return ammoType == LootAmmoType.RocketAmmo;

            default:
                return false;
        }
    }
}
