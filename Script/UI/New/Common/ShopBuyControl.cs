using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
//-----------------------------------
// ShopBuyControl
//-----------------------------------
public class ShopBuyControl : MonoBehaviour
{
    [Header("Slots")]
    [SerializeField] private InventoryGridItem m_InventoryItemPrefab;
    [SerializeField] private List<InventoryGridItem> m_Slots = new List<InventoryGridItem>();
    [SerializeField] private RectTransform m_ItemContent;

    [Header("Tooltip")]
    [SerializeField] private ItemTooltipPanel m_TooltipPanel;
    [SerializeField] private Canvas m_TooltipCanvas;

    [Header("Pagination")]
    [SerializeField] private int m_PageSlotLimit = 35;
    [SerializeField] private int m_CurrentPage = 0;
    [SerializeField] private TextMeshProUGUI m_PageTMP;

    [SerializeField] private int m_SelectedIndex = -1;

    private GameShopRuntime m_ShopRuntime;

    public Action<ShopBuyControl, int, ShopOfferRuntimeRecord, PointerEventData> m_OnSlotPointerClickCB;

    protected void Awake()
    {
        if (m_TooltipCanvas == null)
            m_TooltipCanvas = GetComponentInParent<Canvas>();
    }

    //-----------------------------------
    // 绑定
    //-----------------------------------
    public void BindData(GameShopRuntime shopRuntime)
    {
        m_ShopRuntime = shopRuntime;
        m_SelectedIndex = -1;
        EnsureSlotSize();
        ClampCurrentPage();
        RefreshAll();
    }

    public void RefreshFromRuntime()
    {
        int oldSelected = m_SelectedIndex;
        int oldPage = m_CurrentPage;
        EnsureSlotSize();
        ClampCurrentPage();
        m_CurrentPage = Mathf.Clamp(oldPage, 0, GetPageCount() - 1);

        if (oldSelected >= 0 && oldSelected < GetOfferCount())
            m_SelectedIndex = oldSelected;
        else
            m_SelectedIndex = -1;

        RefreshAll();
    }

    public GameShopRuntime GetShopRuntime()
    {
        return m_ShopRuntime;
    }

    //-----------------------------------
    // 基础
    //-----------------------------------
    public int GetOfferCount()
    {
        return m_ShopRuntime.m_RuntimeState.m_Offers.Count;
    }

    private bool IsIndexValid(int index)
    {
        return index >= 0
            && index < GetOfferCount()
            && index < m_Slots.Count;
    }

    public ShopOfferRuntimeRecord GetShopOffer(int index)
    {
        if (!IsIndexValid(index))
            return default;

        return m_ShopRuntime.m_RuntimeState.m_Offers[index];
    }

    public DataAssetLoot GetMainItemStaticData(int index)
    {
        if (!IsIndexValid(index))
            return null;
        return GetShopOffer(index).GetMainRewardStaticData();
    }

    private void EnsureSlotSize()
    {
        int need = GetOfferCount();

        while (m_Slots.Count < need && m_InventoryItemPrefab != null)
        {
            InventoryGridItem go = Instantiate(m_InventoryItemPrefab, m_ItemContent);
            go.gameObject.name = $"ShopSlot_{m_Slots.Count}";
            go.gameObject.SetActive(true);
            m_Slots.Add(go);
        }

        for (int i = 0; i < m_Slots.Count; i++)
        {
            m_Slots[i].gameObject.SetActive(i < need);
        }

        for (int i = 0; i < need; i++)
        {
            m_Slots[i].BindShopPanel(this, i);
        }
    }

    private void RefreshSlot(int index)
    {
        if (!IsIndexValid(index))
            return;

        DataAssetLoot staticData = GetMainItemStaticData(index);
        if (staticData == null)
        {
            m_Slots[index].SetContent(null);
            return;
        }

        m_Slots[index].SetShopContent(GetShopOffer(index));
    }

    public void RefreshAll()
    {
        ClampCurrentPage();
        RefreshCurrentPage();
        RefreshSelectionVisual();
    }
    
    //-----------------------------------
    // Tooltip
    //-----------------------------------
    public void RequestShowTooltip(InventoryGridItem slot)
    {
        /*
        if (m_TooltipPanel == null || slot == null)
            return;

        int index = slot.GetIndex();
        DataAssetLoot staticData = GetStaticData(index);
        if (staticData == null)
            return;

        m_TooltipPanel.Show(
            staticData.GetDisplayName(),
            BuildCostText(m_Catalog[index].m_Cost),
            slot.transform as RectTransform);
        */
    }

    public void RequestHideTooltip()
    {
        /*
        if (m_TooltipPanel == null)
            return;

        m_TooltipPanel.Hide();
        */
    }

    private string BuildCostText(TransferBundle cost)
    {
        List<string> parts = new List<string>();

        if (cost.m_Currency.m_Credits > 0)
            parts.Add("Credits x" + cost.m_Currency.m_Credits);

        if (cost.m_Currency.m_RareCredits > 0)
            parts.Add("RareCredits x" + cost.m_Currency.m_RareCredits);

        if (cost.m_Items != null)
        {
            for (int i = 0; i < cost.m_Items.Count; i++)
            {
                ItemAmount item = cost.m_Items[i];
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

    //-----------------------------------
    // 点击
    //-----------------------------------
    public void OnSlotClick(InventoryGridItem inventoryGridItem, PointerEventData eventData)
    {
        if (inventoryGridItem == null)
            return;

        int index = inventoryGridItem.GetIndex();
        if (!IsIndexValid(index))
            return;

        DataAssetLoot staticData = GetMainItemStaticData(index);
        if (staticData == null)
            return;

        if (eventData != null && eventData.button == PointerEventData.InputButton.Left)
        {
            SelectIndex(index, false);
        }

        m_OnSlotPointerClickCB?.Invoke(this, index, GetShopOffer(index), eventData);
    }

    //-----------------------------------
    // 分页
    //-----------------------------------
    public int GetPageSlotLimit()
    {
        return Mathf.Max(1, m_PageSlotLimit);
    }
    public int GetPageCount()
    {
        int total = GetOfferCount();
        return Mathf.Max(1, Mathf.CeilToInt(total / (float)GetPageSlotLimit()));
    }
    public int GetCurrentPage()
    {
        return m_CurrentPage;
    }
    public void SetCurrentPage(int pageIndex)
    {
        int pageCount = GetPageCount();
        m_CurrentPage = Mathf.Clamp(pageIndex, 0, pageCount - 1);
        RefreshCurrentPage();
    }
    public void NextPage()
    {
        SetCurrentPage(m_CurrentPage + 1);
    }
    public void PrevPage()
    {
        SetCurrentPage(m_CurrentPage - 1);
    }
    public void OnClickPrevPage()
    {
        PrevPage();
    }
    public void OnClickNextPage()
    {
        NextPage();
    }
    private void ClampCurrentPage()
    {
        int pageCount = GetPageCount();
        m_CurrentPage = Mathf.Clamp(m_CurrentPage, 0, pageCount - 1);
    }
    private int GetCurrentPageStartIndex()
    {
        return m_CurrentPage * GetPageSlotLimit();
    }
    private int GetCurrentPageEndIndexExclusive()
    {
        return Mathf.Min(GetCurrentPageStartIndex() + GetPageSlotLimit(), GetOfferCount());
    }
    private void RefreshPageText()
    {
        if (m_PageTMP == null)
            return;

        m_PageTMP.text = $"{m_CurrentPage + 1}/{GetPageCount()}";
    }
    private void RefreshCurrentPage()
    {
        ClampCurrentPage();

        int total = GetOfferCount();
        int start = GetCurrentPageStartIndex();
        int end = Mathf.Min(start + GetPageSlotLimit(), total);

        for (int i = 0; i < m_Slots.Count; i++)
        {
            bool visible = i >= start && i < end && i < total;

            if (m_Slots[i] == null)
                continue;

            m_Slots[i].gameObject.SetActive(visible);

            if (visible)
            {
                RefreshSlot(i);
            }
        }

        RefreshPageText();
        RefreshSelectionVisual();
        //RequestHideTooltip();
    }

    //-----------------------------------
    // 选中
    //-----------------------------------
    public int GetSelectedIndex()
    {
        return m_SelectedIndex;
    }

    public void ClearSelection()
    {
        m_SelectedIndex = -1;
        RefreshSelectionVisual();
    }

    public void SelectIndex(int index, bool notify = true, PointerEventData eventData = null)
    {
        if (!IsIndexValid(index))
        {
            ClearSelection();
            return;
        }
        DataAssetLoot staticData = GetMainItemStaticData(index);
        if (staticData == null)
        {
            ClearSelection();
            return;
        }

        m_SelectedIndex = index;
        RefreshSelectionVisual();

        if (notify)
        {
            m_OnSlotPointerClickCB?.Invoke(this, index, GetShopOffer(index), eventData);
        }
    }

    private void RefreshSelectionVisual()
    {
        for (int i = 0; i < m_Slots.Count; i++)
        {
            if (m_Slots[i] == null)
                continue;

            m_Slots[i].SetSelected(i == m_SelectedIndex);
        }
    }
}