using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class ShopSellPromptPanel : GenericPanelBase
{
    public BackpackPanel m_BackpackPanel;
    public SubContainerPanel m_SubContainerPanel;
    [SerializeField]
    private GenericButton m_SellBtn;

    protected override void Awake()
    {
        base.Awake();

        m_BackpackPanel.m_InventoryControl.m_OnSlotPointerClickCB += OnShelvesSelectionChanged;
        m_SellBtn.m_OnSelect = OnSell;
    }

    private void OnDestroy()
    {
        m_BackpackPanel.m_InventoryControl.m_OnSlotPointerClickCB -= OnShelvesSelectionChanged;
    }
    public void CloseShop()
    {
        HideInstant();
    }
    public void ShowSell(InventoryDataInstance backpack)
    {
        if (m_SellBtn != null)
            m_SellBtn.transform.parent.gameObject.SetActive(true);
        m_BackpackPanel.m_InventoryControl.BindData(backpack);
        m_BackpackPanel.ShowInstant();
        TrySelectDefaultCommodity();
        ShowInstant();
    }

    private void OnShelvesSelectionChanged(InventoryControl inventoryControl, int index, LootDataInstance dataInstance, PointerEventData eventData)
    {
        ShowSelectedCommodity(dataInstance);
    }

    private void ShowSelectedCommodity(LootDataInstance item)
    {
        if (m_SubContainerPanel == null)
            return;

        m_SubContainerPanel.ShowItem(item);
    }

    private void TrySelectDefaultCommodity()
    {
        InventoryControl control = m_BackpackPanel.m_InventoryControl;
        InventoryDataInstance inv = control.GetInventoryDataInstance();
        if (inv == null)
        {
            control.ClearSelection();
            ShowSelectedCommodity(null);
            return;
        }

        int slotCount = inv.GetSlotCount();
        for (int i = 0; i < slotCount; i++)
        {
            LootDataInstance item = inv.GetItemAt(i);
            if (item == null || item.GetStaticData() == null)
                continue;

            int page = i / control.GetPageSlotLimit();
            control.SetCurrentPage(page);
            control.SelectIndex(i);
            return;
        }
        control.ClearSelection();
        ShowSelectedCommodity(null);
    }

    public void RefreshAllVisibleInventoryControls()
    {
        m_BackpackPanel.m_InventoryControl.RefreshAll();

        if (m_SubContainerPanel != null && m_SubContainerPanel.gameObject.activeInHierarchy)
        {
            m_SubContainerPanel.m_InventoryControl.RefreshAll();
        }
    }

    public void RefreshAfterTrade()
    {
        m_BackpackPanel.m_InventoryControl.RefreshAll();
        LootDataInstance selected = m_BackpackPanel.m_InventoryControl.GetSelectedItem();
        if (selected != null && selected.GetStaticData() != null)
        {
            ShowSelectedCommodity(selected);
            return;
        }
        TrySelectDefaultCommodity();
    }

    protected override void OnShow(bool v)
    {
        base.OnShow(v);

        if (!v && m_SubContainerPanel != null)
        {
            m_SubContainerPanel.HideInstant();
        }
    }
    private void OnSell()
    {
        LootDataInstance item = m_BackpackPanel.m_InventoryControl.GetSelectedItem();
        if(item != null)
        {
            List<LootDataInstance> sells = new List<LootDataInstance>() { item };
            if(GlobalGameManager.Instance.m_GlobalGameTradeManager.TrySell(sells, out string reason))
            {
                RefreshAfterTrade();
                GlobalAudioManager.Instance.PlayAudioByName("TradeSFX");
                Debug.Log("Sell OK!");
            }
            else
            {
               
                Debug.Log("Sell error!");
            }
            //GlobalGameManager.Instance.m_GlobalGameEconomyManager.TryTransaction(item.GetStaticData().m_SellValue, false);
        
        }
    }
}