using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// ShopOfferRuntimeRecord
//-----------------------------------
[Serializable]
public class ShopOfferRuntimeRecord
{
    public string m_ShopOfferGuid;
    public bool m_Unlocked;
    public int m_Remaining;     // 当前剩余；-1 = 无限

    public bool ConsumeOne()
    {
        if (m_Remaining < 0)
            return true;

        if (m_Remaining <= 0)
            return false;

        m_Remaining -= 1;
        return true;
    }

    public DataAssetShopOffer GetShopOffer()
    {
        return GlobalStaticDataManager.Instance.m_GlobalShopOfferDatabase.GetByGuid(m_ShopOfferGuid);
    }
    public DataAssetLoot GetMainRewardStaticData()
    {
        string itemGuid = GetShopOffer().m_Reward.m_Items[0].m_ItemGuid;
        return GlobalStaticDataManager.Instance.m_GlobalLootDatabase.GetByGuid(itemGuid);
    }
}

//-----------------------------------
// ShopRuntimeState
//-----------------------------------
[Serializable]
public class ShopRuntimeState
{
    public string m_ShopGuid;

    public List<ShopOfferRuntimeRecord> m_Offers = new List<ShopOfferRuntimeRecord>();

    //public int m_LastRefreshDay = -1;
    //public int m_LastRefreshSeed = 0;
    public int m_RefreshCounter = 0;
    //public List<ShopOfferRuntimeRecord> m_Offers = new List<ShopOfferRuntimeRecord>();

    //[NonSerialized]
    //private Dictionary<string, int> m_OfferIdToIndex = new Dictionary<string, int>();
    //public void BuildCache() { }
    //public void BuildCache()
    //{
    /*
    if (m_OfferIdToIndex == null)
        m_OfferIdToIndex = new Dictionary<string, int>();
    else
        m_OfferIdToIndex.Clear();

    int count = m_Offers != null ? m_Offers.Count : 0;
    for (int i = 0; i < count; i++)
    {
        ShopOfferRuntimeRecord offer = m_Offers[i];
        if (offer == null || string.IsNullOrEmpty(offer.m_OfferId))
            continue;

        if (!m_OfferIdToIndex.ContainsKey(offer.m_OfferId))
            m_OfferIdToIndex.Add(offer.m_OfferId, i);
    }
    */
    //}

    public ShopOfferRuntimeRecord GetOfferAt(int index)
    {
        if (m_Offers == null)
            return null;
        if (index < 0 || index >= m_Offers.Count)
            return null;

        return m_Offers[index];
    }

    public void ReplaceOffers(List<ShopOfferRuntimeRecord> offers, int refreshDay, int refreshSeed)
    {
        if (m_Offers == null)
            m_Offers = new List<ShopOfferRuntimeRecord>();
        else
            m_Offers.Clear();

        if (offers != null)
        {
            int count = offers.Count;
            for (int i = 0; i < count; i++)
            {
                m_Offers.Add(offers[i]);
            }
        }

        //m_LastRefreshDay = refreshDay;
        //m_LastRefreshSeed = refreshSeed;
        //BuildCache();
    }
}

//-----------------------------------
// ShopProgressState
//-----------------------------------
[Serializable]
public class ShopProgressState
{
    public List<ShopRuntimeState> m_Shops = new List<ShopRuntimeState>();
    public ShopRuntimeState GetShop(string shopGuid)
    {
        for (int i = 0; i < m_Shops.Count; i++)
        {
            if (m_Shops[i].m_ShopGuid == shopGuid)
                return m_Shops[i];
        }
        ShopRuntimeState state = new ShopRuntimeState();
        state.m_ShopGuid = shopGuid;
        m_Shops.Add(state);
        return state;
    }
}