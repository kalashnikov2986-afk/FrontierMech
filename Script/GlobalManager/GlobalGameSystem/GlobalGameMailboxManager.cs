using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// GlobalGameMailboxManager
//-----------------------------------
public class GlobalGameMailboxManager
{
    public event Action<int> m_OnMailAdded;          // mailId = mailbox slot index
    public event Action<int, bool> m_OnMailClaimed;  // mailId success

    private const int AUTO_EXPAND_SLOT_STEP = 16;

    private PlayerProfileRuntime m_Profile;

    public void PostLoadProfile()
    {
        m_Profile = GlobalProfileManager.Instance.ActiveProfile;

    }

    public InventoryDataInstance GetMailboxInventory()
    {
        if (m_Profile == null)
            return null;

        return m_Profile.m_Mailbox;
    }

    //-----------------------------------
    // Add Mail Batch
    //-----------------------------------
    public int AddItemMailBatch(Dictionary<string, int> items)
    {
        int firstMailId = -1;

        if (items == null || items.Count <= 0)
            return firstMailId;

        foreach (KeyValuePair<string, int> kv in items)
        {
            int mailId = AddItemMail(kv.Key, kv.Value);
            if (firstMailId < 0 && mailId >= 0)
            {
                firstMailId = mailId;
            }
        }

        return firstMailId;
    }

    //-----------------------------------
    // Add One Item Type As Mails
    // 一个槽位就是一封邮件，不并堆到旧邮件里
    //-----------------------------------
    public int AddItemMail(string itemGuid, int amount)
    {
        if (m_Profile == null)
            m_Profile = GlobalProfileManager.Instance.ActiveProfile;

        if (m_Profile == null || m_Profile.m_Mailbox == null)
            return -1;

        if (string.IsNullOrEmpty(itemGuid) || amount <= 0)
            return -1;

        DataAssetLoot st = GlobalStaticDataManager.Instance.m_GlobalLootDatabase.GetByGuid(itemGuid);
        if (st == null)
            return -1;

        InventoryDataInstance mailbox = m_Profile.m_Mailbox;

        int maxStack = Mathf.Max(1, st.GetMaxStack());
        bool canStack = (maxStack > 1) && (st.GetMaxDurability() <= 0.0f);
        float durability = st.GetMaxDurability() > 0.0f ? st.GetMaxDurability() : 0.0f;

        int firstMailId = -1;

        while (amount > 0)
        {
            int make = canStack ? Mathf.Min(amount, maxStack) : 1;

            int slotIndex = FindOrExpandFreeMailSlot(mailbox, st);
            if (slotIndex < 0)
            {
                Debug.LogError("[GlobalGameMailboxManager] Mailbox has no free slot. itemGuid=" + itemGuid);
                break;
            }

            LootDataInstance item = new LootDataInstance(st, make, durability, true);
            mailbox.RawSet(slotIndex, item);

            if (firstMailId < 0)
            {
                firstMailId = slotIndex;
            }

            m_OnMailAdded?.Invoke(slotIndex);
            amount -= make;
        }

        return firstMailId;
    }

    //-----------------------------------
    // Can Claim
    //-----------------------------------
    public bool CanClaim(int mailId)
    {
        if (m_Profile == null || m_Profile.m_Mailbox == null || m_Profile.m_Backpack == null)
            return false;

        LootDataInstance item = m_Profile.m_Mailbox.GetItemAt(mailId);
        if (item == null || item.GetStaticData() == null)
            return false;

        return m_Profile.m_Backpack.CanFullyAutoPlaceItem(item);
    }

    //-----------------------------------
    // Claim
    // 只允许领取到 Backpack
    //-----------------------------------
    public bool TryClaim(int mailId)
    {
        if (m_Profile == null || m_Profile.m_Mailbox == null || m_Profile.m_Backpack == null)
        {
            m_OnMailClaimed?.Invoke(mailId, false);
            return false;
        }

        LootDataInstance item = m_Profile.m_Mailbox.GetItemAt(mailId);
        if (item == null || item.GetStaticData() == null)
        {
            m_OnMailClaimed?.Invoke(mailId, false);
            return false;
        }

        if (!m_Profile.m_Backpack.CanFullyAutoPlaceItem(item))
        {
            m_OnMailClaimed?.Invoke(mailId, false);
            return false;
        }

        int want = item.GetCount();
        int moved = m_Profile.m_Backpack.AutoPlace(item);
        bool ok = moved == want;

        m_OnMailClaimed?.Invoke(mailId, ok);
        return ok;
    }

    //-----------------------------------
    // Helpers
    //-----------------------------------
    private int FindOrExpandFreeMailSlot(InventoryDataInstance mailbox, DataAssetLoot itemStatic)
    {
        int slotIndex = mailbox.FindFirstAllowedFreeSlot(itemStatic);
        if (slotIndex >= 0)
            return slotIndex;

        int oldExtra = mailbox.GetExtraSlotCount();
        mailbox.SetExtraSlotCount(oldExtra + AUTO_EXPAND_SLOT_STEP);

        return mailbox.FindFirstAllowedFreeSlot(itemStatic);
    }
}