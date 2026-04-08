using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class MailboxPromptPanel : GenericPanelBase
{
    public BackpackPanel m_BackpackPanel;
    public SubContainerPanel m_SubContainerPanel;
    [SerializeField]
    private GenericButton m_ClaimBtn;

    protected override void Awake()
    {
        base.Awake();

        m_BackpackPanel.m_InventoryControl.m_OnSlotPointerClickCB += OnMailSelectionChanged;
        m_ClaimBtn.m_OnSelect = OnClaim;
    }

    private void OnDestroy()
    {
        m_BackpackPanel.m_InventoryControl.m_OnSlotPointerClickCB -= OnMailSelectionChanged;
    }
    public void CloseShop()
    {
        HideInstant();
    }
    public void ShowClaim(InventoryDataInstance backpack)
    {
        if (m_ClaimBtn != null)
            m_ClaimBtn.transform.parent.gameObject.SetActive(true);
        m_BackpackPanel.m_InventoryControl.BindData(backpack);
        m_BackpackPanel.ShowInstant();
        TrySelectDefaultCommodity();
        ShowInstant();
    }

    private void OnMailSelectionChanged(InventoryControl inventoryControl, int index, LootDataInstance dataInstance, PointerEventData eventData)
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

    public void RefreshAfterClaim()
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
    private void OnClaim()
    {
        InventoryControl control = m_BackpackPanel.m_InventoryControl;
        if (control == null)
            return;

        int mailId = control.GetSelectedIndex();
        if (mailId < 0)
        {
            Debug.Log("[MailboxUI] No mail selected.");
            return;
        }

        GlobalGameMailboxManager mailbox = GlobalGameManager.Instance.m_GlobalGameMailboxManager;
        if (mailbox == null)
        {
            Debug.LogError("[MailboxUI] Mailbox manager is null.");
            return;
        }

        bool ok = mailbox.TryClaim(mailId);
        if (ok)
        {
            RefreshAfterClaim();
            GlobalAudioManager.Instance.PlayAudioByName("TradeSFX");
            Debug.Log("[MailboxUI] Claim OK. mailId=" + mailId);
        }
        else
        {
            RefreshAfterClaim();
            Debug.Log("[MailboxUI] Claim failed. mailId=" + mailId);
        }
    }
}