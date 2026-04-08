//-----------------------------------
// GlobalGameTradeManager
//-----------------------------------
using System.Collections.Generic;
using UnityEngine;
public class GlobalGameTradeManager
{
    private GlobalGameEconomyManager m_Economy;
    private GlobalGameShopManager m_Shops;

    public void PostLoadProfile()
    {
        m_Economy = GlobalGameManager.Instance.m_GlobalGameEconomyManager;
        m_Shops = GlobalGameManager.Instance.m_GlobalGameShopManager;
    }

    private GlobalGameEconomyManager GetEconomy()
    {
        if (m_Economy == null)
        {
            m_Economy = GlobalGameManager.Instance.m_GlobalGameEconomyManager;
        }
        return m_Economy;
    }
    private GlobalGameShopManager GetShops()
    {
        if (m_Shops == null)
        {
            m_Shops = GlobalGameManager.Instance.m_GlobalGameShopManager;
        }
        return m_Shops;
    }
    //-----------------------------------
    // Buy
    //-----------------------------------
    public bool TryBuy(string shopGuid, int offerIndex, int times, out string reason)
    {
        reason = string.Empty;
        GameShopRuntime shop = GetShops().GetShop(shopGuid);
        if (!shop.CanBuy(offerIndex, times, out reason))
        {
            return false;
        }
        ShopOfferRuntimeRecord offer = shop.GetOfferAt(offerIndex);
        if (offer == null)
        {
            reason = "Offer not found.";
            return false;
        }

        DataAssetShopOffer entry = GlobalStaticDataManager.Instance.m_GlobalShopOfferDatabase.GetByGuid(offer.m_ShopOfferGuid);

        bool ok = TryBuy(entry, times, out reason);
        if (!ok)
        {
            return false;
        }

        return shop.ConsumeLimit(offerIndex, times, out reason);
    }
    //-----------------------------------
    // Buy by entry
    //-----------------------------------
    private bool TryBuy(DataAssetShopOffer entry, int times, out string reason)
    {
        reason = string.Empty;
        GlobalGameEconomyManager.Report rep;
        bool ok = GetEconomy().TryTransaction(entry.m_Cost, entry.m_Reward, true, out rep);
        reason = rep.m_Message;
        return ok;
    }
    //-----------------------------------
    // Sell
    //-----------------------------------
    public bool TrySell(List<LootDataInstance> selectedItems, out string reason)
    {
        reason = string.Empty;

        if (GlobalProfileManager.Instance.ActiveProfile == null)
        {
            reason = "Profile not ready.";
            return false;
        }

        if (selectedItems == null || selectedItems.Count <= 0)
        {
            reason = "Selected items is empty.";
            return false;
        }

        TransferBundle reward;
        bool okReward = BuildSellReward(selectedItems, out reward, out reason);
        if (!okReward)
        {
            return false;
        }

        GlobalGameEconomyManager.Report rep;
        bool ok = GetEconomy().TryTransaction(selectedItems, reward, true, out rep);
        reason = rep.m_Message;
        return ok;
    }

    //-----------------------------------
    // Build Sell Reward
    //-----------------------------------
    private static bool BuildSellReward(
        List<LootDataInstance> selectedItems,
        out TransferBundle reward,
        out string reason)
    {
        reward = new TransferBundle();
        reason = string.Empty;

        Dictionary<string, int> itemDelta = new Dictionary<string, int>(16);
        int creditsDelta = 0;
        int rareDelta = 0;

        HashSet<LootDataInstance> visited = new HashSet<LootDataInstance>();

        for (int i = 0; i < selectedItems.Count; i++)
        {
            LootDataInstance item = selectedItems[i];
            if (item == null)
            {
                reason = "Selected item is null.";
                return false;
            }

            if (!visited.Add(item))
            {
                continue;
            }

            InventoryDataInstance inv = item.GetInventoryDataInstance();
            if (inv == null)
            {
                reason = "Selected item is not in inventory.";
                return false;
            }

            int slotIndex = item.GetSlotIndex();
            if (slotIndex < 0 || slotIndex >= inv.GetSlotCount())
            {
                reason = "Selected item slot invalid.";
                return false;
            }

            LootDataInstance cur = inv.GetItemAt(slotIndex);
            if (cur != item)
            {
                reason = "Selected item changed.";
                return false;
            }

            DataAssetLoot st = item.GetStaticData();
            if (st == null)
            {
                reason = "Selected item static is null.";
                return false;
            }

            if (item.GetCount() <= 0)
            {
                reason = "Selected item count invalid.";
                return false;
            }

            TransferBundle sellValue = st.m_SellBaseValue;
            AccumulateBundle(sellValue, item.GetCount(), ref creditsDelta, ref rareDelta, itemDelta);
        }

        reward = BuildBundleFromDelta(creditsDelta, rareDelta, itemDelta);
        return true;
    }

    //-----------------------------------
    // Helpers
    //-----------------------------------
    private static TransferBundle MultiplyBundle(TransferBundle b, int times)
    {
        TransferBundle r = new TransferBundle();

        r.m_Currency = new Currency();
        r.m_Currency.m_Credits = SafeMulInt(b.m_Currency.m_Credits, times);
        r.m_Currency.m_RareCredits = SafeMulInt(b.m_Currency.m_RareCredits, times);

        List<ItemAmount> src = b.m_Items;
        if (src != null && src.Count > 0)
        {
            List<ItemAmount> items = new List<ItemAmount>(src.Count);
            for (int i = 0; i < src.Count; i++)
            {
                ItemAmount ia = src[i];
                ia.m_Amount = SafeMulInt(ia.m_Amount, times);
                items.Add(ia);
            }
            r.m_Items = items;
        }
        else
        {
            r.m_Items = null;
        }

        return r;
    }

    private static bool BuildSingleItemBundle(string itemGuid, int times, out TransferBundle bundle)
    {
        bundle = new TransferBundle();

        if (string.IsNullOrEmpty(itemGuid)) return false;
        if (times <= 0) return false;

        bundle.m_Currency = new Currency();
        bundle.m_Currency.m_Credits = 0;
        bundle.m_Currency.m_RareCredits = 0;

        ItemAmount ia = new ItemAmount();
        ia.m_ItemGuid = itemGuid;
        ia.m_Amount = times;

        bundle.m_Items = new List<ItemAmount>(1);
        bundle.m_Items.Add(ia);

        return true;
    }

    private static void AccumulateBundle(
        TransferBundle bundle,
        int mul,
        ref int creditsDelta,
        ref int rareDelta,
        Dictionary<string, int> itemDelta)
    {
        creditsDelta += SafeMulInt(bundle.m_Currency.m_Credits, mul);
        rareDelta += SafeMulInt(bundle.m_Currency.m_RareCredits, mul);

        List<ItemAmount> items = bundle.m_Items;
        if (items == null || items.Count <= 0) return;

        for (int i = 0; i < items.Count; i++)
        {
            ItemAmount ia = items[i];
            if (string.IsNullOrEmpty(ia.m_ItemGuid)) continue;
            if (ia.m_Amount == 0) continue;

            int add = SafeMulInt(ia.m_Amount, mul);

            int cur;
            itemDelta.TryGetValue(ia.m_ItemGuid, out cur);
            itemDelta[ia.m_ItemGuid] = cur + add;
        }
    }

    private static TransferBundle BuildBundleFromDelta(
        int creditsDelta,
        int rareDelta,
        Dictionary<string, int> itemDelta)
    {
        TransferBundle r = new TransferBundle();
        r.m_Currency = new Currency();
        r.m_Currency.m_Credits = creditsDelta;
        r.m_Currency.m_RareCredits = rareDelta;

        if (itemDelta != null && itemDelta.Count > 0)
        {
            List<ItemAmount> items = new List<ItemAmount>(itemDelta.Count);
            foreach (KeyValuePair<string, int> kv in itemDelta)
            {
                if (kv.Value == 0) continue;

                ItemAmount ia = new ItemAmount();
                ia.m_ItemGuid = kv.Key;
                ia.m_Amount = kv.Value;
                items.Add(ia);
            }
            r.m_Items = items;
        }
        else
        {
            r.m_Items = null;
        }

        return r;
    }

    private static int SafeMulInt(int a, int b)
    {
        long v = (long)a * (long)b;
        if (v > int.MaxValue) return int.MaxValue;
        if (v < int.MinValue) return int.MinValue;
        return (int)v;
    }
}