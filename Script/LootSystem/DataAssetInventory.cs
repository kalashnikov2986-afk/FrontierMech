using UnityEngine;
using System;

[CreateAssetMenu(fileName = "DataAssetInventory_", menuName = "ScriptableObjects/Loot/DataAssetInventory", order = 0)]
public class DataAssetInventory : GuidAssetBase
{
    //-----------------------------------
    // 基本标识
    //-----------------------------------
    [SerializeField] private string m_DisplayName;           // 显示名（调试/UI）

    // 容量与布局（先支持简单容量，如需网格可扩展）
    [Header("Capacity")]
    [SerializeField] private int m_BaseSlotCount = 16;            // 容器最多能容纳多少「物品堆」
    [SerializeField] private float m_BaseWeightLimit = 16f;         // 0 或以下 = 不限重量（可选，用于将来负重）
    [Header("资源PREFAB")]
    public string m_ResName;
    [Header("全局接收过滤")]
    [SerializeField] private LootReceiveFilter m_Filter;
    [Header("是否允许该容器被放入其他容器")]
    [SerializeField] private bool m_CanBePutInsideOtherContainers = true;
    // 每个槽位独立的类型限制（可选）
    [Header("每个槽位指定额外的类型限制")]
    [Tooltip("按索引为每个槽位指定额外的类型限制；未填或越界时使用全局 m_AllowedItemTypes。")]
    [SerializeField]
    private InventorySlotConfig[] m_SlotConfigs;
    public string GetDisplayName() { return m_DisplayName; }
    public int GetBaseSlotCount() { return Mathf.Max(0, m_BaseSlotCount); }
    public float GetBaseWeightLimit() { return m_BaseWeightLimit; }
    public bool CanBePutInsideOtherContainers()
    {
        return m_CanBePutInsideOtherContainers;
    }
    public bool IsItemAllowed(DataAssetLoot item)
    {
        return LootAcceptFilterUtility.CanAccept(item, m_Filter);
    }
    //-----------------------------------
    // 按槽位判断是否允许（已展开“最终规则选择”，不再需要 GetSlotAllowedItemTypesMask）
    //-----------------------------------
    public bool IsItemAllowedInSlot(DataAssetLoot itemStatic, int slotIndex)
    {
        if (itemStatic == null)
            return false;

        // 1) 取槽位配置（可能为 null）
        InventorySlotConfig config = GetSlotConfig(slotIndex);

        // 2) 计算“最终过滤规则”：槽位覆盖优先，否则用全局
        LootReceiveFilter finalFilter = m_Filter;
        if (config != null)// && config.m_OverrideFilter)
        {
            finalFilter = config.m_FilterOverride;
        }

        // 3) 执行过滤
        return LootAcceptFilterUtility.CanAccept(itemStatic, finalFilter);
    }
    public InventorySlotConfig GetSlotConfig(int slotIndex)
    {
        if (m_SlotConfigs == null || m_SlotConfigs.Length == 0)
            return null;

        if (slotIndex < 0 || slotIndex >= m_SlotConfigs.Length)
            return null;

        return m_SlotConfigs[slotIndex];
    }
}
[Serializable]
public class InventorySlotConfig
{
    [Tooltip("槽位序号（0-based），用于对齐 Editor 显示；也可以不用存，按数组下标即可。")]
    public int m_Index;
    //[Header("Override Filter (Optional)")]
    //public bool m_OverrideFilter = false;
    [Tooltip("槽位类型限制，m_OverrideFilter为 false 表示使用全局或不限制。")]
    public LootReceiveFilter m_FilterOverride;
}

