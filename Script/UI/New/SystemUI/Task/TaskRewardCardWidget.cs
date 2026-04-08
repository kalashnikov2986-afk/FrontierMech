//-----------------------------------
// TaskRewardGradeCardWidget
//-----------------------------------
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class TaskRewardCardWidget : MonoBehaviour
{
    [SerializeField]
    private TextMeshProUGUI m_LabelText;

    [SerializeField]
    private TextMeshProUGUI m_CreditsText;

    [SerializeField]
    private TextMeshProUGUI m_RareCreditsText;

    [SerializeField]
    private List<InventoryGridItem> m_ItemSlots = new List<InventoryGridItem>();

    public void Bind(string rewardID)
    {
        DataAssetReward reward = GlobalStaticDataManager.Instance.m_GlobalRewardDatabase.GetByGuid(rewardID);
        int credits = 0;
        int rareCredits = 0;
        if(reward)
        {
            credits = reward.m_RewardOverride.m_Currency.m_Credits;
            rareCredits = reward.m_RewardOverride.m_Currency.m_RareCredits;
        }

        if (m_CreditsText != null)
            m_CreditsText.text = credits.ToString();

        if (m_RareCreditsText != null)
            m_RareCreditsText.text = rareCredits.ToString();

        int slotCount = m_ItemSlots != null ? m_ItemSlots.Count : 0;
        int itemCount = 0;
        if (reward)
        {
            itemCount = reward.m_RewardOverride.m_Items.Count;
        }
        for (int i = 0; i < slotCount; i++)
        {
            InventoryGridItem slot = m_ItemSlots[i];
            if (slot == null)
                continue;
            
            if (i < itemCount)
            {
                string itemID = reward.m_RewardOverride.m_Items[i].m_ItemGuid;
                DataAssetLoot loot = GlobalStaticDataManager.Instance.m_GlobalLootDatabase.GetByGuid(itemID);
                slot.SetPreviewContent(loot, reward.m_RewardOverride.m_Items[i].m_Amount);
            }
            else
            {
                slot.SetPreviewContent(null, 0);
            }
        }
    }

    public void Clear()
    {
        if (m_LabelText != null)
            m_LabelText.text = "-";

        if (m_CreditsText != null)
            m_CreditsText.text = "0";

        if (m_RareCreditsText != null)
            m_RareCreditsText.text = "0";

        int slotCount = m_ItemSlots != null ? m_ItemSlots.Count : 0;
        for (int i = 0; i < slotCount; i++)
        {
            InventoryGridItem slot = m_ItemSlots[i];
            if (slot != null)
                slot.SetPreviewContent(null, 0);
        }
    }
}