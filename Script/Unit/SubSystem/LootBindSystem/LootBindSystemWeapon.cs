using System;
using UnityEngine;

//-----------------------------------------
// 一个武器通道（主武 / 副武各一个）
//-----------------------------------------
[Serializable]
public class WeaponChannel
{
    public LootDataInstance m_WeaponLoot;
    public DataAssetPlayerWeapon m_PlayerWeaponData;
}

//-----------------------------------------
// 与玩家拾取绑定的载具系统
// (武器 + 内部武器背包) —— 取消弹夹：直接从背包扣弹
//-----------------------------------------
public partial class LootBindSystem
{
    [SerializeField] protected WeaponChannel m_PrimaryWeapon = new WeaponChannel();
    [SerializeField] protected WeaponChannel m_SecondaryWeapon = new WeaponChannel();

    //-----------------------------------
    // 单一绑定接口：根据 BodyPartIndex 绑定武器
    //-----------------------------------
    public void BindWeapon(GameConstants.BodyPartIndex slot, LootDataInstance weaponLoot)
    {
        WeaponChannel channel = GetChannel(slot);
        if (channel == null)
            return;

        channel.m_WeaponLoot = weaponLoot;
        channel.m_PlayerWeaponData = null;

        if (weaponLoot == null || weaponLoot.GetStaticData() == null)
            return;

        string weaponResId = weaponLoot.GetStaticData().AssetGuid;
        DataAssetPlayerWeapon playerWeaponData = GlobalStaticDataManager.Instance.m_GlobalPlayerWeaponDatabase.GetByGuid(weaponResId);
        channel.m_PlayerWeaponData = playerWeaponData;
    }

    //-----------------------------------
    // 从枚举映射到具体 WeaponChannel
    //-----------------------------------
    public WeaponChannel GetChannel(GameConstants.BodyPartIndex slot)
    {
        switch (slot)
        {
            case GameConstants.BodyPartIndex.PrimarySlot:
                return m_PrimaryWeapon;
            case GameConstants.BodyPartIndex.SecondarySlot:
                return m_SecondaryWeapon;
            default:
                return null;
        }
    }

    //-----------------------------------
    // 查询是否可以开火（背包弹药 >= ammoNeed）
    //-----------------------------------
    public bool CanWeaponFire(GameConstants.BodyPartIndex slot, int ammoNeed)
    {
        if (ammoNeed <= 0)
            return true;

        int total = GetWeaponAmmoTotal(slot);
        return total >= ammoNeed;
    }

    //-----------------------------------
    // 新：获取该武器可用弹药总量（机甲背包优先，玩家背包兜底）
    //-----------------------------------
    public int GetWeaponAmmoTotal(GameConstants.BodyPartIndex slot)
    {
        WeaponChannel channel = GetChannel(slot);
        if (channel == null || channel.m_PlayerWeaponData == null)
            return 0;
        LootAmmoType ammoType = channel.m_PlayerWeaponData.m_AmmoType;
        if (ammoType == LootAmmoType.None)
            return 0;

        int firstIndex = -1;

        int total = 0;
        total += InternalCountAmmoInInventory(m_MechDataInstance.GetInnerInventory(), ammoType, ref firstIndex);
        total += InternalCountAmmoInInventory(m_PlayerInventory, ammoType, ref firstIndex);

        return total;
    }

    //-----------------------------------
    // 新：消耗弹药（按 slotIndex 从小到大扣；机甲背包优先，玩家背包兜底）
    //-----------------------------------
    public int ConsumeWeaponAmmo(GameConstants.BodyPartIndex slot, int amount)
    {
        if (amount <= 0)
            return 0;

        WeaponChannel channel = GetChannel(slot);
        if (channel == null || channel.m_PlayerWeaponData == null)
            return 0;
        LootAmmoType ammoType = channel.m_PlayerWeaponData.m_AmmoType;
        if (ammoType == LootAmmoType.None)
            return 0;

        int remain = amount;
        int consumed = 0;

        int c1 = InternalConsumeAmmoFromInventory(m_MechDataInstance.GetInnerInventory(), ammoType, remain);
        consumed += c1;
        remain -= c1;

        if (remain > 0)
        {
            int c2 = InternalConsumeAmmoFromInventory(m_PlayerInventory, ammoType, remain);
            consumed += c2;
            remain -= c2;
        }

        return consumed;
    }
    //-----------------------------------
    // 内部：统计一个背包内符合 ammoMask 的总弹量
    //-----------------------------------
    private int InternalCountAmmoInInventory(InventoryDataInstance inv, LootAmmoType ammoType, ref int firstIndex)
    {
        if (inv == null)
            return 0;

        int total = 0;
        int slotCount = inv.GetSlotCount();

        for (int i = 0; i < slotCount; i++)
        {
            LootDataInstance item = inv.GetItemAt(i);
            if (item == null)
                continue;

            DataAssetLoot st = item.GetStaticData();
            if (st == null)
                continue;

            LootItemTypeKey type = st.GetItemType();
            if (type.GetAmmoType() != ammoType)
                continue;

            int add = 0;

            if (IsContinuousContainerItem(st))
            {
                // 容器型：Durability 作为“剩余量/进度条”
                float dur = item.GetDurability();
                if (dur <= 0.0f)
                    continue;

                add = Mathf.FloorToInt(dur);
            }
            else
            {
                // 堆叠型：Count 作为数量
                int count = item.GetCount();
                if (count <= 0)
                    continue;

                add = count;
            }

            if (add <= 0)
                continue;

            total += add;

            if (firstIndex == -1)
                firstIndex = i;
        }

        return total;
    }

    //-----------------------------------
    // 内部：按 slotIndex 从小到大消耗弹药
    //-----------------------------------
    private int InternalConsumeAmmoFromInventory(InventoryDataInstance inv, LootAmmoType ammoType, int need)
    {
        if (inv == null)
            return 0;

        if (need <= 0)
            return 0;

        int consumed = 0;
        int slotCount = inv.GetSlotCount();

        for (int i = 0; i < slotCount && need > 0; i++)
        {
            LootDataInstance item = inv.GetItemAt(i);
            if (item == null)
                continue;

            DataAssetLoot st = item.GetStaticData();
            if (st == null)
                continue;

            LootItemTypeKey type = st.GetItemType();
            if (type.GetAmmoType() != ammoType)
                continue;

            // -----------------------------
            // 连续容器型（燃料罐/电池/医疗箱进度条）
            // -----------------------------
            if (IsContinuousContainerItem(st))
            {
                float dur = item.GetDurability();
                if (dur <= 0.0f)
                    continue;

                int available = Mathf.FloorToInt(dur);
                if (available <= 0)
                    continue;

                int take = Mathf.Min(available, need);

                // 直接扣耐久当“剩余资源量”
                float newDur = dur - (float)take;
                item.SetDurability(newDur);

                consumed += take;
                need -= take;

                // 耗尽：把容器从槽位移除（Count 通常=1）
                if (item.GetDurability() <= 0.0001f)
                {
                    inv.ConsumeFromSlot(i, 1);
                }

                continue;
            }

            // -----------------------------
            // 离散堆叠型（子弹数量）
            // -----------------------------
            int availableCount = item.GetCount();
            if (availableCount <= 0)
                continue;

            int takeCount = Mathf.Min(availableCount, need);

            bool ok = inv.ConsumeFromSlot(i, takeCount);
            if (!ok)
                continue;

            consumed += takeCount;
            need -= takeCount;
        }

        return consumed;
    }
    //-----------------------------------
    // Helper：是否“连续容器型资源”
    // 规则：MaxDurability > 0 视为容器型；通常也会 MaxStack=1
    //-----------------------------------
    private bool IsContinuousContainerItem(DataAssetLoot st)
    {
        if (st == null)
            return false;

        return st.GetMaxDurability() > 0.0f;
    }
}

