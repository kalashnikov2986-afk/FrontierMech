using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// GameShopRuntime
//-----------------------------------
public class GameShopRuntime
{
    public DataAssetShop m_Static;
    public UpgradableSystemModule m_UpgradableSystemModule;
    public ShopRuntimeState m_RuntimeState;

    public ShopOfferRuntimeRecord GetOfferAt(int index)
    {
        return m_RuntimeState.m_Offers[index];
    }

    public bool CanBuy(int offerIndex, int times, out string reason)
    {
        reason = string.Empty;
        ShopOfferRuntimeRecord offer = GetOfferAt(offerIndex);
        if (offer.m_Remaining < 0)
        {
            return true;
        }
        if (offer.m_Remaining < times)
        {
            reason = "Offer limit not enough.";
            return false;
        }
        return true;
    }

    public bool ConsumeLimit(int offerIndex, int times, out string reason)
    {
        reason = string.Empty;
        ShopOfferRuntimeRecord offer = GetOfferAt(offerIndex);
        if (offer.m_Remaining < 0)
        {
            return true;
        }
        if (offer.m_Remaining < times)
        {
            reason = "Offer limit not enough.";
            return false;
        }
        offer.m_Remaining -= times;
        return true;
    }
    public void LoadInitialShopOffers()
    {
        for(int k = 0; k < m_Static.m_InitialUnlockOffers.Count; k++)
        {
            DataAssetShopOffer offer = m_Static.m_InitialUnlockOffers[k];
            AddShopOffer(offer);
        }
    }
    public bool AddShopOffer(DataAssetShopOffer offerData)
    {
        bool found = false;
        for (int i = 0; i < m_RuntimeState.m_Offers.Count; i++)
        {
            if (m_RuntimeState.m_Offers[i].m_ShopOfferGuid == offerData.AssetGuid)
            {
                found = true;
                break;
            }
        }
        if (!found)
        {
            ShopOfferRuntimeRecord record = new ShopOfferRuntimeRecord();
            record.m_ShopOfferGuid = offerData.AssetGuid;
            record.m_Remaining = offerData.m_Limit;
            m_RuntimeState.m_Offers.Add(record);
            return true;
        }
        return false;
    }
}