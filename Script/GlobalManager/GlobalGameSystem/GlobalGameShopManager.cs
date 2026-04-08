using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// GlobalGameShopManager
//-----------------------------------
public class GlobalGameShopManager
{
    private PlayerProfileRuntime m_Profile;
    private ShopProgressState m_State;
    private readonly Dictionary<string, GameShopRuntime> m_ShopsByGuid = new Dictionary<string, GameShopRuntime>(64);

    public void PostLoadProfile()
    {
        m_Profile = GlobalProfileManager.Instance.ActiveProfile;

        if (m_Profile == null)
        {
            m_State = null;
            m_ShopsByGuid.Clear();
            return;
        }

        if (m_Profile.m_ShopProgress == null)
        {
            m_Profile.m_ShopProgress = new ShopProgressState();
        }

        m_State = m_Profile.m_ShopProgress;
        BuildAllShops();
    }

    //-----------------------------------
    // Build
    //-----------------------------------
    private void BuildAllShops()
    {
        m_ShopsByGuid.Clear();
        List<DataAssetShop> all = GlobalStaticDataManager.Instance.m_GlobalShopDatabase.GetAll();
        for (int i = 0; i < all.Count; i++)
        {
            DataAssetShop asset = all[i];
            GameShopRuntime runtime = CreateShopRuntime(asset);
            m_ShopsByGuid[asset.AssetGuid] = runtime;
        }
    }

    private GameShopRuntime CreateShopRuntime(DataAssetShop asset)
    {
        DataAssetUpgradeTree tree = GlobalStaticDataManager.Instance.m_GlobalUpgradeTreeDatabase.GetByGuid(asset.m_UpgradeTreeGuid);
        GameShopRuntime rt = new GameShopRuntime();
        rt.m_Static = asset;
        rt.m_RuntimeState = m_State.GetShop(asset.AssetGuid);
        rt.LoadInitialShopOffers();
        UpgradableSystemModule module = new UpgradableSystemModule();
        module.m_SystemType = asset.m_UpgradableSystemType;
        module.Initialize( tree.AssetGuid, OnUpgrade, OnCanPayUpgradeCost, OnPayUpgradeCost, OnIsGateMet);
        rt.m_UpgradableSystemModule = module;
        GlobalGameManager.Instance.m_GlobalGameUpgradeManager.Register(module);
        return rt;
    }


    //-----------------------------------
    // Upgrade callbacks
    //-----------------------------------
    private void OnUpgrade(UpgradableSystemType type, UpgradableSystemModule module, UpgradeNodeDataAsset asset)
    {
        string nodeGuid = (asset != null) ? asset.NodeGuid : "NULL";
        Debug.Log("[ShopUpgrade] Upgraded: " + type + " node=" + nodeGuid);
    }

    private bool OnCanPayUpgradeCost(UpgradableSystemModule module, UpgradeNodeDataAsset asset)
    {
        if (asset == null) return false;

        GlobalGameEconomyManager eco = GlobalGameManager.Instance.m_GlobalGameEconomyManager;
        if (eco == null) return false;

        Dictionary<string, NeedSatisfyInfo> need;
        return eco.HasCost(asset.m_UpgradeCost, out need);
    }

    private void OnPayUpgradeCost(UpgradableSystemModule module, UpgradeNodeDataAsset asset)
    {
        if (asset == null) return;

        GlobalGameEconomyManager eco = GlobalGameManager.Instance.m_GlobalGameEconomyManager;
        if (eco == null) return;

        string reason;
        bool ok = eco.TryPayCost(asset.m_UpgradeCost, out reason);
        if (!ok)
        {
            Debug.LogWarning("[ShopUpgrade] Pay cost failed. node=" + asset.NodeGuid + " reason=" + reason);
        }
    }
    private bool OnIsGateMet(UpgradableSystemModule module, UpgradeNodeDataAsset asset)
    {
        if (asset == null) return false;

        PlayerProfileRuntime profile = GlobalProfileManager.Instance.ActiveProfile;
        if (profile == null) return false;

        UnlockGate gate = asset.m_Gate;
        if (gate == null) return true;

        if (gate.m_RequireStoryChapter > 0 && profile.m_StoryChapter < gate.m_RequireStoryChapter)
            return false;

        if (gate.m_RequireSystemLevel > 0)
        {
            if (module == null) return false;
            if (module.GetLevel() < gate.m_RequireSystemLevel) return false;
        }

        return true;
    }

    //-----------------------------------
    // Query
    //-----------------------------------
    public GameShopRuntime GetShop(string shopGuid)
    {
        GameShopRuntime r;
        m_ShopsByGuid.TryGetValue(shopGuid, out r);
        return r;
    }

    public bool UnlockShopOffer(string shopGuid, string offerGuid)
    {
        GlobalStaticDataManager.Instance.m_GlobalShopOfferDatabase.TryGetByGuid(offerGuid, out DataAssetShopOffer offer);
        if (offer == null) return false;

        GameShopRuntime shop = GetShop(shopGuid);
        return shop.AddShopOffer(offer);
    }
}