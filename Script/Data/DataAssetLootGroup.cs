//-----------------------------------
// DataAssetLootGroup
// 候选池（不是箱子本体）
//-----------------------------------
using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "DataAssetLootGroup_", menuName = "ScriptableObjects/Loot/DataAssetLootGroup")]
public class DataAssetLootGroup : GuidAssetBase
{
    [SerializeField] private string m_DisplayName;

    [Header("Pool Meta")]
    [SerializeField] private GameConstants.LootTagFlags m_GroupTags;
    [SerializeField] private LootReceiveFilter m_Filter;
    [SerializeField] private bool m_bAllowDuplicatePickInSameSlot = false;

    //-----------------------------------
    // LootEntry
    //-----------------------------------
    [Serializable]
    public class LootEntry
    {
        public enum AmountLevel
        {
            Lv1 = 1,
            Lv2 = 2,
            Lv3 = 3,
            LvMax = 4
        }

        [Header("基础配置")]
        public DataAssetLoot m_ItemStatic;
        [Min(0.0f)]
        public float m_Weight = 1.0f;

        [Header("份量档位（基于 MaxStack / MaxDurability）")]
        public AmountLevel m_AmountLv = AmountLevel.Lv3;

        [Header("可选限制")]
        public bool m_bOverrideAllowDuplicateInSameBox = false;
        public bool m_bNoDuplicateInSameBox = false;

        public bool IsValid()
        {
            return m_ItemStatic != null && m_Weight > 0.0f;
        }

        public bool NoDuplicateInSameBox()
        {
            if (m_bOverrideAllowDuplicateInSameBox)
            {
                return m_bNoDuplicateInSameBox;
            }

            return m_ItemStatic != null && m_ItemStatic.NoDuplicateInSameBox();
        }
    }

    [Header("Entries")]
    [SerializeField] private List<LootEntry> m_Entries = new List<LootEntry>();

    public string GetDisplayName()
    {
        return m_DisplayName;
    }

    public GameConstants.LootTagFlags GetGroupTags()
    {
        return m_GroupTags;
    }

    public LootReceiveFilter GetFilter()
    {
        return m_Filter;
    }

    public bool AllowDuplicatePickInSameSlot()
    {
        return m_bAllowDuplicatePickInSameSlot;
    }

    public List<LootEntry> GetEntries()
    {
        return m_Entries;
    }

    public int GetEntryCount()
    {
        if (m_Entries == null)
        {
            return 0;
        }

        return m_Entries.Count;
    }

    public LootEntry GetEntryAt(int index)
    {
        if (m_Entries == null)
        {
            return null;
        }

        if (index < 0 || index >= m_Entries.Count)
        {
            return null;
        }

        return m_Entries[index];
    }
}