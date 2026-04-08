using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// DataAssetLoot
//-----------------------------------
[CreateAssetMenu(fileName = "DataAssetLoot_", menuName = "ScriptableObjects/Loot/DataAssetLoot", order = 0)]
public class DataAssetLoot : GuidAssetBase
{
    [SerializeField] private string m_DisplayName;
    [TextArea][SerializeField] private string m_Description;

    //-----------------------------------
    // Presentation
    //-----------------------------------
    [Header("Presentation")]
    [SerializeField] private Sprite m_Icon;
    [SerializeField] private float m_SearchDuration;
    [GenericObjectDropdown(GenericPoolingManager.GenericType.Item)]
    [SerializeField] private string m_ResGuid;
    [SerializeField] private float m_LootWeight;
    [SerializeField] private Color m_RarityColor = Color.white;

    //-----------------------------------
    // Useable Skill
    //-----------------------------------
    [Header("Useable Skill")]
    [SerializeField] private SkillData m_ItemSkillData;

    //-----------------------------------
    // Rules
    //-----------------------------------
    [Header("Rules")]
    [SerializeField] private LootItemTypeKey m_LootItemType;
    [SerializeField] private float m_EffectRate = 0f;
    [SerializeField] private int m_MaxStack = 99;
    [SerializeField] private float m_MaxDurability = 0.0f;
    [SerializeField] private float m_DurabilityPerUse = 0;

    [Header("Use")]
    [SerializeField] private float m_UseTime = 0.0f;

    //-----------------------------------
    // Attributes
    //-----------------------------------
    [Header("属性加成")]
    [SerializeField] private List<StatModifier> m_Attributes;

    //-----------------------------------
    // Inner Inventory
    //-----------------------------------
    [Header("内置容器（可选）")]
    [SerializeField] private bool m_HasInnerInventory = false;
    [SerializeField] private DataAssetInventory m_InnerInventoryStatic;

    //-----------------------------------
    // Granted Skills
    //-----------------------------------
    [Header("Granted Skills (equip/inventory driven)")]
    [SerializeField] private List<SkillGrantEntry> m_GrantedSkills;

    //-----------------------------------
    // Loot Meta
    //-----------------------------------
    [Header("Loot Meta")]
    [SerializeField] private GameConstants.LootTierKey m_LootTier;
    [SerializeField] private GameConstants.LootTagFlags m_LootTags;
    [SerializeField] private int m_LootBudgetValue = 0;
    [SerializeField] private bool m_bAllowInRandomLoot = true;
    [SerializeField] private bool m_bNoDuplicateInSameBox = false;

    //-----------------------------------
    // Shop Meta
    //-----------------------------------
    [Header("Shop Meta")]
    [SerializeField] public TransferBundle m_BuyBaseValue;
    [SerializeField] public TransferBundle m_SellBaseValue;
    [SerializeField] private int m_DefaultCount = 1;

    public LootItemTypeKey GetItemType() { return m_LootItemType; }
    public string GetDisplayName() { return m_DisplayName; }
    public string GetDescription() { return m_Description; }
    public Sprite GetIcon() { return m_Icon; }
    public Color GetRarityColor() { return m_RarityColor; }
    public float GetEffectRate() { return m_EffectRate; }
    public int GetMaxStack() { return m_MaxStack; }
    public float GetMaxDurability() { return m_MaxDurability; }
    public float GetDurabilityPerUse() { return m_DurabilityPerUse; }
    public string GetResGuid() { return m_ResGuid; }
    public float GetLootWeight() { return m_LootWeight; }
    public float GetUseTime() { return m_UseTime; }
    public List<StatModifier> GetStatModifiers() { return m_Attributes; }
    public SkillData GetItemSkillData() { return m_ItemSkillData; }
    public float GetSearchDuration() { return m_SearchDuration; }
    public List<SkillGrantEntry> GetGrantedSkills() { return m_GrantedSkills; }

    public bool HasInnerInventory()
    {
        return m_HasInnerInventory && m_InnerInventoryStatic != null;
    }

    public DataAssetInventory GetInnerInventoryStatic()
    {
        return m_InnerInventoryStatic;
    }

    public bool IsContainerItem()
    {
        return HasInnerInventory();
    }

    public bool IsUseDurability()
    {
        return m_MaxDurability > 0.0f;
    }

    public GameConstants.LootTierKey GetLootTier()
    {
        return m_LootTier;
    }

    public GameConstants.LootTagFlags GetLootTags()
    {
        return m_LootTags;
    }

    public int GetLootBudgetValue()
    {
        return m_LootBudgetValue;
    }

    public bool AllowInRandomLoot()
    {
        return m_bAllowInRandomLoot;
    }

    public bool NoDuplicateInSameBox()
    {
        return m_bNoDuplicateInSameBox;
    }

    public int GetDefaultCount()
    {
        return m_DefaultCount;
    }
}