using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// LootBoxSlotPickMode
// - 槽位抽取模式
//-----------------------------------
public enum LootBoxSlotPickMode
{
    GuaranteedPickOne = 0,  // 必出 1 个
    GuaranteedPickMany = 1, // 必出多个
    OptionalPickOne = 2,    // 概率出 1 个
    OptionalPickMany = 3,   // 概率出多个
}

//-----------------------------------
// LootBoxSlotDefinition
// - 箱子模板中的一个槽位
// - 一个槽位对应一个候选池 DataAssetLootGroup
// - 运行时从池中抽 LootEntry，再落到具体 DataAssetLoot
//-----------------------------------
[Serializable]
public class LootBoxSlotDefinition
{
    //[Header("Identity")]
    //[SerializeField] private string m_SlotKey;         // 槽位唯一 key，主要用于调试/日志
    //[SerializeField] private string m_DisplayName;     // Inspector / 调试显示名

    [Header("Pick")]
    [SerializeField] private LootBoxSlotPickMode m_PickMode = LootBoxSlotPickMode.GuaranteedPickOne;
    [SerializeField] private DataAssetLootGroup m_SourceGroup; // 本槽位抽取的候选池
    [SerializeField] public int m_MinPickCount = 1;           // PickMany 时使用
    [SerializeField] public int m_MaxPickCount = 1;           // PickMany 时使用
    [Range(0.0f, 1.0f)]
    [SerializeField] public float m_Chance = 1.0f;            // OptionalPick 时使用

    [Header("Amount")]
    [Tooltip("相对于 LootEntry.AmountLevel 的额外修正，最终会 Clamp 到 Lv1~LvMax。")]
    [Range(-2, 2)]
    [SerializeField] private int m_AmountLevelOffset = 0;

    [Header("Filter Override (Optional)")]
    [SerializeField] private bool m_UseFilterOverride = false;
    [SerializeField] private LootReceiveFilter m_FilterOverride; // 若启用，则覆盖池的默认过滤

    [Header("Tag Filter (Optional)")]
    [SerializeField] private GameConstants.LootTagFlags m_RequiredTags = GameConstants.LootTagFlags.None;
    [SerializeField] private GameConstants.LootTagFlags m_ForbiddenTags = GameConstants.LootTagFlags.None;

    [Header("Duplicate Rules")]
    [SerializeField] private bool m_NoDuplicateInThisSlot = true;            // 本槽位内部不重复
    [SerializeField] private bool m_RespectItemNoDuplicateInSameBox = true;  // 尊重物品自己的整箱不可重复规则

    //public string GetSlotKey()
    //{
    //    return m_SlotKey;
    //}

    //public string GetDisplayName()
    //{
    //    return m_DisplayName;
    //}

    public LootBoxSlotPickMode GetPickMode()
    {
        return m_PickMode;
    }

    public DataAssetLootGroup GetSourceGroup()
    {
        return m_SourceGroup;
    }

    public int GetMinPickCount()
    {
        return Mathf.Max(0, m_MinPickCount);
    }

    public int GetMaxPickCount()
    {
        return Mathf.Max(GetMinPickCount(), m_MaxPickCount);
    }

    public float GetChance()
    {
        return Mathf.Clamp01(m_Chance);
    }

    public int GetAmountLevelOffset()
    {
        return m_AmountLevelOffset;
    }

    public bool UseFilterOverride()
    {
        return m_UseFilterOverride;
    }

    public LootReceiveFilter GetFilterOverride()
    {
        return m_FilterOverride;
    }

    public GameConstants.LootTagFlags GetRequiredTags()
    {
        return m_RequiredTags;
    }

    public GameConstants.LootTagFlags GetForbiddenTags()
    {
        return m_ForbiddenTags;
    }

    public bool NoDuplicateInThisSlot()
    {
        return m_NoDuplicateInThisSlot;
    }

    public bool RespectItemNoDuplicateInSameBox()
    {
        return m_RespectItemNoDuplicateInSameBox;
    }
}

//-----------------------------------
// DataAssetLootBoxTemplate
// - 箱子模板静态数据
// - 定义：
//   1. 箱子使用哪种容器规格（DataAssetInventory）
//   2. 箱子由哪些槽位组成
//   3. 箱子的基础预算与重复规则
//
// 说明：
// - 这是模板资产，不是运行时实例库存
// - 运行时生成出的具体内容，应写进实例化后的 Inventory 中
//-----------------------------------
[CreateAssetMenu(fileName = "DataAssetLootBoxTemplate_", menuName = "ScriptableObjects/Loot/DataAssetLootBoxTemplate", order = 10)]
public class DataAssetLootBoxTemplate : GuidAssetBase
{
    [Header("Identity")]
    [SerializeField] private string m_DisplayName;
    [TextArea]
    [SerializeField] private string m_Description;

    [Header("Presentation")]
    [SerializeField] private Sprite m_Icon;
    [SerializeField] private Color m_RarityColor = Color.white;

    [Header("Container")]
    [SerializeField] private DataAssetInventory m_InventoryStatic; // 箱子实例使用的容器规格
    [SerializeField] private bool m_OverrideSearchDuration = false;
    [SerializeField] private float m_SearchDuration = 0.0f;

    [Header("Base Budget")]
    [SerializeField] private int m_MinBudgetValue = 0;
    [SerializeField] private int m_MaxBudgetValue = 999999;

    [Header("Duplicate Rules")]
    [SerializeField] private bool m_UniqueItemsInBox = true; // 整箱尽量避免重复物品

    [Header("Slots")]
    [SerializeField] private List<LootBoxSlotDefinition> m_Slots = new List<LootBoxSlotDefinition>();

    public string GetDisplayName()
    {
        return m_DisplayName;
    }

    public string GetDescription()
    {
        return m_Description;
    }

    public Sprite GetIcon()
    {
        return m_Icon;
    }

    public Color GetRarityColor()
    {
        return m_RarityColor;
    }

    public DataAssetInventory GetInventoryStatic()
    {
        return m_InventoryStatic;
    }

    public bool OverrideSearchDuration()
    {
        return m_OverrideSearchDuration;
    }

    public float GetSearchDuration()
    {
        return m_SearchDuration;
    }

    public int GetMinBudgetValue()
    {
        return m_MinBudgetValue;
    }

    public int GetMaxBudgetValue()
    {
        return m_MaxBudgetValue;
    }

    public bool UniqueItemsInBox()
    {
        return m_UniqueItemsInBox;
    }

    public List<LootBoxSlotDefinition> GetSlots()
    {
        return m_Slots;
    }

    public int GetSlotCount()
    {
        if (m_Slots == null)
        {
            return 0;
        }

        return m_Slots.Count;
    }

    public LootBoxSlotDefinition GetSlotAt(int index)
    {
        if (m_Slots == null)
        {
            return null;
        }

        if (index < 0 || index >= m_Slots.Count)
        {
            return null;
        }

        return m_Slots[index];
    }

    protected override void OnValidate()
    {
        base.OnValidate();
        if (m_Slots == null)
        {
            return;
        }

        foreach (LootBoxSlotDefinition slot in m_Slots)
        {
            if (slot.m_MinPickCount <= 0)
            {
                slot.m_MinPickCount = 1;
            }
            if (slot.m_MaxPickCount <= 0)
            {
                slot.m_MaxPickCount = 1;
            }
            if (slot.m_Chance <= 0.0f)
            {
                slot.m_Chance = 1;
            }
        }
    }
}

/*
 * 
 * LBT_LightSustain        24
LBT_GeneralLogistics    20
LBT_IndustrialScavenge  15
LBT_EmergencyRepair     10
LBT_HeavyStrike          8
LBT_BlastClear           5
LBT_FlameControl         4
LBT_MedicalCraftCache    5
LBT_SurvivalStash        5
LBT_HiddenReward         3
LBT_KeycardCache         1
*/