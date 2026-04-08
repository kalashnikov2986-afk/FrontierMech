using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

//-----------------------------------
// GlobalSystemUpgradeManager
//-----------------------------------
public class GlobalSystemUpgradeManager
{
    private GlobalSystemUpgradeRuntime m_GlobalSystemUpgradeRuntime;
    public void PostLoadProfile()
    {
        DataAssetUpgradeTree asset = GlobalStaticDataManager.Instance.m_GlobalUpgradeTreeDatabase.GetByGuid("GlobalSystemUpgrade");
        GlobalSystemUpgradeRuntime runtime = CreateGlobalSystemUpgradeRuntime(asset);
    }

    private GlobalSystemUpgradeRuntime CreateGlobalSystemUpgradeRuntime(DataAssetUpgradeTree tree)
    {
        GlobalSystemUpgradeRuntime rt = new GlobalSystemUpgradeRuntime();
        rt.m_Static = tree;

        UpgradableSystemModule module = new UpgradableSystemModule();
        module.m_SystemType = tree.m_UpgradableSystemType;
        module.Initialize(tree.AssetGuid, OnUpgrade, OnCanPayUpgradeCost, OnPayUpgradeCost, OnIsGateMet);

        rt.m_UpgradableSystemModule = module;

        // 注册到升级管理器（可选，但你提到希望 upgrade manager 统一管理）
        GlobalGameManager.Instance.m_GlobalGameUpgradeManager.Register(module);
        module.SetStatus(UpgradableSystemModule.SystemStatus.Unlocked);
        return rt;
    }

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

        // HasCost 会返回 need 诊断（你现在的回调签名用不到，就先不拿）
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

        // 1) story chapter
        if (gate.m_RequireStoryChapter > 0 && profile.m_StoryChapter < gate.m_RequireStoryChapter)
            return false;

        // 2) system level (use this module's level)
        if (gate.m_RequireSystemLevel > 0)
        {
            if (module == null) return false;
            if (module.GetLevel() < gate.m_RequireSystemLevel) return false;
        }

        return true;
    }

    public GlobalSystemUpgradeRuntime GetGlobalSystemUpgradeRuntime(string shopGuid)
    {
        return m_GlobalSystemUpgradeRuntime;
    }
}
