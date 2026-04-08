using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

public class SubContainerPanel : GenericPanelBase
{
    public InventoryControl m_InventoryControl;
    public Image m_ItemIcon;
    public TextMeshProUGUI m_ItemNameText;
    public TextMeshProUGUI m_WeightText;
    public TextMeshProUGUI m_DescText;
    public List<ItemPropertyItem> m_ShownProperties;
    public List<ItemPropertyItem> m_MaxProperties;
    public RectTransform m_PropertiesRoot;
    private readonly ItemPromptProtocol m_TempProtocol = new ItemPromptProtocol();

    private LocalizeStringEvent m_NameLocale;
    private LocalizeStringEvent m_DescTextLocale;

    protected override void Awake()
    {
        base.Awake();
        if (m_NameLocale == null && m_ItemNameText != null)
        {
            m_NameLocale = m_ItemNameText.GetComponent<LocalizeStringEvent>();
        }
        if (m_DescTextLocale == null && m_DescText != null)
        {
            m_DescTextLocale = m_DescText.GetComponent<LocalizeStringEvent>();
        }
    }
    // 给外部：显示 Loot（协议由 Loot 生成）
    public void ShowLoot(LootDataInstance item)
    {
        if (item == null)
        {
            HideInstant();
            return;
        }

        item.BuildPromptProtocol(m_TempProtocol);
        ShowProtocol(m_TempProtocol);

        LayoutRebuilder.ForceRebuildLayoutImmediate(m_PropertiesRoot);
        LayoutRebuilder.ForceRebuildLayoutImmediate(m_Root);
    }
    // 统一渲染入口
    public void ShowProtocol(ItemPromptProtocol protocol)
    {
        if (protocol == null)
        {
            HideInstant();
            return;
        }

        if (m_ItemIcon != null) m_ItemIcon.sprite = protocol.m_Icon;
        if (m_NameLocale != null)
        {
            m_NameLocale.StringReference.TableEntryReference = protocol.m_Title;
            m_NameLocale.RefreshString();
        }
        if (m_DescTextLocale != null)
        {
            m_DescTextLocale.StringReference.TableEntryReference = protocol.m_Desc;
            m_DescTextLocale.RefreshString();
        }
        //    if (m_ItemNameText != null) m_ItemNameText.text = protocol.m_Title;
        //if (m_DescText != null) m_DescText.text = protocol.m_Desc;

        if (m_WeightText != null) m_WeightText.text = protocol.m_WeightText;

        RenderRows(protocol.m_Rows);
        ShowInstant();
    }

    private void RenderRows(List<ItemPropRow> rows)
    {
        if (m_MaxProperties == null) return;
        if (m_ShownProperties == null) m_ShownProperties = new List<ItemPropertyItem>(32);

        int need = rows != null ? rows.Count : 0;

        // 1) 确保池子有足够的行（这里假设 m_MaxProperties 已经在预制里配好了最大数量）
        // 如果你希望“池子不够时动态补充”，也可以在这里 Instantiate（你目前说是预制隐藏池，就不做 Instantiate 了）
        int poolCount = m_MaxProperties.Count;
        if (need > poolCount)
        {
            need = poolCount; // 超出上限就截断（避免越界）
        }

        // 2) 清空当前显示列表，然后把前 need 个池对象作为本次显示对象
        m_ShownProperties.Clear();

        for (int i = 0; i < poolCount; i++)
        {
            ItemPropertyItem ui = m_MaxProperties[i];
            if (ui == null) continue;

            bool active = i < need;
            ui.gameObject.SetActive(active);

            if (!active)
                continue;

            m_ShownProperties.Add(ui);

            ItemPropRow r = rows[i];

            if (ui.m_NameText != null)
                ui.m_NameText.text = r.m_Name;

            if (ui.m_ValueText != null)
            {
                if (!string.IsNullOrEmpty(r.m_Extra))
                    ui.m_ValueText.text = $"{r.m_Value}  {r.m_Extra}";
                else
                    ui.m_ValueText.text = r.m_Value;
            }
        }
    }
    public void ShowItem(LootDataInstance lootDataInstance)
    {
        if (lootDataInstance == null)
        {
            if (m_InventoryControl != null)
            {
                m_InventoryControl.BindData(null);
            }
            HideInstant();
            return;
        }

        InventoryDataInstance innerInv = lootDataInstance.GetInnerInventory();
        bool hasInnerInventory = innerInv != null;

        if (m_InventoryControl != null)
        {
            m_InventoryControl.gameObject.SetActive(hasInnerInventory);
            m_InventoryControl.BindData(innerInv);
        }

        ShowLoot(lootDataInstance);
        ShowInstant();
    }

    //--------------------------------------
    //  Shop Buy
    //--------------------------------------
    public void ShowShopBuyEntry(ShopOfferRuntimeRecord entry)
    {
        string guid = entry.GetShopOffer().m_Reward.m_Items[0].m_ItemGuid;
        DataAssetLoot lootStatic = GlobalStaticDataManager.Instance.m_GlobalLootDatabase.GetByGuid(guid);
        if (lootStatic == null)
        {
            if (m_InventoryControl != null)
            {
                m_InventoryControl.BindData(null);
                m_InventoryControl.gameObject.SetActive(false);
            }

            HideInstant();
            return;
        }

        if (m_InventoryControl != null)
        {
            m_InventoryControl.BindData(null);
            m_InventoryControl.gameObject.SetActive(false);
        }

        BuildShopBuyProtocol(lootStatic, entry, m_TempProtocol);
        ShowProtocol(m_TempProtocol);

        LayoutRebuilder.ForceRebuildLayoutImmediate(m_PropertiesRoot);
        LayoutRebuilder.ForceRebuildLayoutImmediate(m_Root);
    }
    private void BuildShopBuyProtocol(DataAssetLoot lootStatic, ShopOfferRuntimeRecord entry, ItemPromptProtocol protocol)
    {
        protocol.Reset();

        protocol.m_Icon = lootStatic.GetIcon();
        protocol.m_Title = lootStatic.GetDisplayName();
        protocol.m_Desc = lootStatic.GetDescription();
        protocol.m_RarityColor = lootStatic.GetRarityColor();
        protocol.m_WeightText = $"{lootStatic.GetLootWeight():0.##}";

        int order = 0;

        protocol.m_Rows.Add(new ItemPropRow(ItemPropGroup.Basic, order++, "重量", $"{lootStatic.GetLootWeight():0.##}"));

        if (lootStatic.GetMaxStack() > 1)
            protocol.m_Rows.Add(new ItemPropRow(ItemPropGroup.Basic, order++, "堆叠上限", $"{lootStatic.GetMaxStack()}"));

        if (lootStatic.GetMaxDurability() > 0f)
            protocol.m_Rows.Add(new ItemPropRow(ItemPropGroup.Basic, order++, "满耐久", $"{lootStatic.GetMaxDurability():0.#}"));

        protocol.m_Rows.Add(new ItemPropRow(ItemPropGroup.Basic, order++, "价格", BuildTransferBundleText(entry.GetShopOffer().m_Cost)));

        if (entry.m_Remaining >= 0)
            protocol.m_Rows.Add(new ItemPropRow(ItemPropGroup.Basic, order++, "限购", $"{entry.m_Remaining}"));

        List<StatModifier> mods = lootStatic.GetStatModifiers();
        if (mods != null && mods.Count > 0)
        {
            int attrOrder = 0;
            for (int i = 0; i < mods.Count; i++)
            {
                StatModifier m = mods[i];
                string line = m != null ? m.ToString() : string.Empty;
                if (string.IsNullOrEmpty(line))
                    continue;

                protocol.m_Rows.Add(new ItemPropRow(ItemPropGroup.Attributes, attrOrder++, "属性", line));
            }
        }

        protocol.SortRows();
    }

    private string BuildTransferBundleText(TransferBundle bundle)
    {
        List<string> parts = new List<string>();

        if (bundle.m_Currency.m_Credits > 0)
            parts.Add("Credits x" + bundle.m_Currency.m_Credits);

        if (bundle.m_Currency.m_RareCredits > 0)
            parts.Add("RareCredits x" + bundle.m_Currency.m_RareCredits);

        if (bundle.m_Items != null)
        {
            for (int i = 0; i < bundle.m_Items.Count; i++)
            {
                ItemAmount item = bundle.m_Items[i];
                if (item.m_Amount <= 0)
                    continue;

                DataAssetLoot st = GlobalStaticDataManager.Instance.m_GlobalLootDatabase.GetByGuid(item.m_ItemGuid);
                string name = st != null ? st.GetDisplayName() : item.m_ItemGuid;
                parts.Add(name + " x" + item.m_Amount);
            }
        }

        if (parts.Count == 0)
            return "-";

        return string.Join(" / ", parts);
    }
}

