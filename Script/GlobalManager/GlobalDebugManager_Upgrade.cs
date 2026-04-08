using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

//-----------------------------------
// GlobalDebugManager (Upgrade Console)
// - Dev only upgrade commands
//-----------------------------------
public partial class GlobalDebugManager
{
    //-----------------------------------
    // upg_help
    //-----------------------------------
    private void Upg_Help(string[] args)
    {
        StringBuilder sb = new StringBuilder(512);
        sb.AppendLine("[UPG] Commands:");
        sb.AppendLine("  upg_trees");
        sb.AppendLine("  upg_systems");
        sb.AppendLine("  upg_status <SystemType>");
        sb.AppendLine("  upg_can <SystemType> <NodeGuid>");
        sb.AppendLine("  upg_apply <SystemType> <NodeGuid>");
        sb.AppendLine("  upg_nodes <TreeGuid>");
        sb.AppendLine("  upg_dump <SystemType>");
        sb.AppendLine("  upg_reset <SystemType>");
        sb.AppendLine("");
        sb.AppendLine("[UPG] Notes:");
        sb.AppendLine("  - SystemType is enum name, e.g. SupplyShop_General / Workshop_General / GlobalSystemUpgrade");
        sb.AppendLine("  - NodeGuid is UpgradeNodeDataAsset filename-guid (your OnValidate sets it).");
        Debug.Log(sb.ToString());
    }

    //-----------------------------------
    // upg_trees : list all trees in UpgradeTreeDatabase
    //-----------------------------------
    private void Upg_Trees(string[] args)
    {
        GlobalUpgradeTreeDatabase db = GlobalStaticDataManager.Instance.m_GlobalUpgradeTreeDatabase;
        if (db == null)
        {
            Debug.LogWarning("[UPG] UpgradeTreeDatabase is null.");
            return;
        }

        List<DataAssetUpgradeTree> all = db.GetAll();
        if (all == null || all.Count == 0)
        {
            Debug.Log("[UPG] No upgrade trees.");
            return;
        }

        StringBuilder sb = new StringBuilder(1024);
        sb.AppendLine("[UPG] All Upgrade Trees:");
        for (int i = 0; i < all.Count; i++)
        {
            DataAssetUpgradeTree t = all[i];
            if (t == null) continue;

            int nodeCount = (t.m_AllNodes != null) ? t.m_AllNodes.Count : 0;
            int entryCount = (t.m_EntryNodes != null) ? t.m_EntryNodes.Count : 0;
            sb.AppendLine($"  - {t.AssetGuid} | nodes={nodeCount} | entries={entryCount}");
        }

        Debug.Log(sb.ToString());
    }

    //-----------------------------------
    // upg_systems : infer SystemType -> treeGuid from Shop/Workshop assets
    //-----------------------------------
    private void Upg_Systems(string[] args)
    {
        List<SystemTreeBind> binds = BuildSystemTreeBinds();

        if (binds.Count == 0)
        {
            Debug.Log("[UPG] No system binds found from ShopDatabase/WorkshopDatabase.");
            return;
        }

        StringBuilder sb = new StringBuilder(1024);
        sb.AppendLine("[UPG] System -> TreeGuid:");
        for (int i = 0; i < binds.Count; i++)
        {
            SystemTreeBind b = binds[i];
            sb.AppendLine($"  - {b.SystemType} => {b.TreeGuid}   ({b.Source})");
        }
        Debug.Log(sb.ToString());
    }

    //-----------------------------------
    // upg_status <SystemType>
    //-----------------------------------
    private void Upg_Status(string[] args)
    {
        if (!TryParseSystemType(args, 0, out UpgradableSystemType systemType))
        {
            Debug.LogWarning("[UPG] Usage: upg_status <SystemType>");
            return;
        }

        if (!TryGetTreeBySystem(systemType, out DataAssetUpgradeTree tree, out string treeGuid, out string reason))
        {
            Debug.LogWarning($"[UPG] {reason}");
            return;
        }

        UpgradeProgressState progress = GlobalProfileManager.Instance.ActiveProfile.m_SystemUpgradeProgressState.GetOrCreate(systemType);
        HashSet<string> unlocked = new HashSet<string>(progress.m_AppliedNodeGuids);

        int total = (tree.m_AllNodes != null) ? tree.m_AllNodes.Count : 0;
        int unlockedCount = unlocked.Count;
        int availableCount = 0;

        // compute available
        for (int i = 0; i < total; i++)
        {
            UpgradeNodeDataAsset node = tree.m_AllNodes[i];
            if (node == null) continue;
            string nodeGuid = node.NodeGuid;
            if (string.IsNullOrEmpty(nodeGuid)) continue;
            if (unlocked.Contains(nodeGuid)) continue;

            if (node.ArePrerequisitesMet(unlocked))
            {
                availableCount++;
            }
        }

        StringBuilder sb = new StringBuilder(1024);
        sb.AppendLine($"[UPG] Status: {systemType}");
        sb.AppendLine($"  TreeGuid: {treeGuid}");
        sb.AppendLine($"  Unlocked: {unlockedCount}/{total}");
        sb.AppendLine($"  Available Now: {availableCount}");
        sb.AppendLine("  Tip: use upg_dump <SystemType> to see node list with states.");
        Debug.Log(sb.ToString());
    }

    //-----------------------------------
    // upg_can <SystemType> <NodeGuid>
    //-----------------------------------
    private void Upg_Can(string[] args)
    {
        if (!TryParseSystemType(args, 0, out UpgradableSystemType systemType) || args == null || args.Length < 2)
        {
            Debug.LogWarning("[UPG] Usage: upg_can <SystemType> <NodeGuid>");
            return;
        }

        string nodeGuid = args[1];
        if (string.IsNullOrEmpty(nodeGuid))
        {
            Debug.LogWarning("[UPG] NodeGuid is empty.");
            return;
        }
        UpgradableSystemModule module = GlobalGameManager.Instance.m_GlobalGameUpgradeManager.GetModuleByType(systemType);
        if (module == null)
        {
            Debug.LogWarning($"[UPG] module null");
            return;
        }

        string canReason;
        bool can = module.CanUpgrade(nodeGuid, out canReason);
        Debug.Log(can
            ? $"[UPG] CAN upgrade: {systemType} / {nodeGuid}"
            : $"[UPG] CANNOT upgrade: {systemType} / {nodeGuid} | reason={canReason}");
    }

    //-----------------------------------
    // upg_apply <SystemType> <NodeGuid>
    //-----------------------------------
    private void Upg_Apply(string[] args)
    {
        if (!TryParseSystemType(args, 0, out UpgradableSystemType systemType) || args == null || args.Length < 2)
        {
            Debug.LogWarning("[UPG] Usage: upg_apply <SystemType> <NodeGuid>");
            return;
        }

        string nodeGuid = args[1];
        if (string.IsNullOrEmpty(nodeGuid))
        {
            Debug.LogWarning("[UPG] NodeGuid is empty.");
            return;
        }
        UpgradableSystemModule module = GlobalGameManager.Instance.m_GlobalGameUpgradeManager.GetModuleByType(systemType);
        if (module == null)
        {
            Debug.LogWarning($"[UPG] module null");
            return;
        }

        string failReason;
        bool ok = module.TryUpgrade(nodeGuid, out failReason);
        if (!ok)
        {
            Debug.LogWarning($"[UPG] Upgrade failed: {systemType} / {nodeGuid} | reason={failReason}");
            return;
        }

        Debug.Log($"[UPG] Upgrade OK: {systemType} / {nodeGuid}");

        // convenience: print status after apply
        Upg_Status(new string[] { systemType.ToString() });
    }

    //-----------------------------------
    // upg_nodes <TreeGuid>
    //-----------------------------------
    private void Upg_Nodes(string[] args)
    {
        if (args == null || args.Length < 1)
        {
            Debug.LogWarning("[UPG] Usage: upg_nodes <TreeGuid>");
            return;
        }
        if (!TryParseSystemType(args, 0, out UpgradableSystemType systemType))
        {
            Debug.LogWarning("[UPG] Usage: upg_dump <SystemType>");
            return;
        }
        string treeGuid = args[0];
        DataAssetUpgradeTree tree = GlobalStaticDataManager.Instance.m_GlobalUpgradeTreeDatabase.GetByGuid(treeGuid);
        if (tree == null)
        {
            Debug.LogWarning("[UPG] Tree not found: " + treeGuid);
            return;
        }
        UpgradableSystemModule module = GlobalGameManager.Instance.m_GlobalGameUpgradeManager.GetModuleByType(systemType);

        PrintTreeNodes(module, tree, null, $"[UPG] Nodes of Tree: {treeGuid}");
    }

    //-----------------------------------
    // upg_dump <SystemType>
    //-----------------------------------
    private void Upg_Dump(string[] args)
    {
        if (!TryParseSystemType(args, 0, out UpgradableSystemType systemType))
        {
            Debug.LogWarning("[UPG] Usage: upg_dump <SystemType>");
            return;
        }

        if (!TryGetTreeBySystem(systemType, out DataAssetUpgradeTree tree, out string treeGuid, out string reason))
        {
            Debug.LogWarning($"[UPG] {reason}");
            return;
        }
        UpgradableSystemModule module = GlobalGameManager.Instance.m_GlobalGameUpgradeManager.GetModuleByType(systemType);
        UpgradeProgressState progress = GlobalProfileManager.Instance.ActiveProfile.m_SystemUpgradeProgressState.GetOrCreate(systemType);
        HashSet<string> unlocked = new HashSet<string>(progress.m_AppliedNodeGuids);

        PrintTreeNodes(module, tree, unlocked, $"[UPG] Dump: {systemType} => {treeGuid}\nLegend: [X]=unlocked, [>]=available, [ ]=locked");
    }

    //-----------------------------------
    // upg_reset <SystemType>  (DEV ONLY)
    //-----------------------------------
    private void Upg_Reset(string[] args)
    {
        if (!TryParseSystemType(args, 0, out UpgradableSystemType systemType))
        {
            Debug.LogWarning("[UPG] Usage: upg_reset <SystemType>");
            return;
        }

        UpgradeProgressState progress = GlobalProfileManager.Instance.ActiveProfile.m_SystemUpgradeProgressState.GetOrCreate(systemType);
        progress.ResetAll();
        progress.BuildCache();

        // also clear module cache so future CanUpgrade reads cleanly
        UpgradableSystemModule sys = GlobalGameManager.Instance.m_GlobalGameUpgradeManager.GetModuleByType(systemType);

        Debug.Log("[UPG] Reset progress: " + systemType);
        Upg_Status(new string[] { systemType.ToString() });
    }
    private void Upg_SetLevel(string[] args)
    {
        if (args.Length > 1 && int.TryParse(args[1], out int level))
        {

            if (!TryParseSystemType(args, 0, out UpgradableSystemType systemType))
            {
                Debug.LogWarning("[UPG] Usage: upg_reset <SystemType>");
                return;
            }

            // also clear module cache so future CanUpgrade reads cleanly
            UpgradableSystemModule sys = GlobalGameManager.Instance.m_GlobalGameUpgradeManager.GetModuleByType(systemType);

            sys.SetLevel(level);
        }
    }
    private void Upg_Unlock(string[] args)
    {
        if (args.Length > 0 )
        {

            if (!TryParseSystemType(args, 0, out UpgradableSystemType systemType))
            {
                Debug.LogWarning("[UPG] Usage: upg_reset <SystemType>");
                return;
            }

            // also clear module cache so future CanUpgrade reads cleanly
            UpgradableSystemModule sys = GlobalGameManager.Instance.m_GlobalGameUpgradeManager.GetModuleByType(systemType);

            sys.SetStatus(UpgradableSystemModule.SystemStatus.Unlocked);
        }
    }
    


    // ======================================================================
    // Helpers
    // ======================================================================

    private struct SystemTreeBind
    {
        public UpgradableSystemType SystemType;
        public string TreeGuid;
        public string Source; // Shop/Workshop
    }

    private List<SystemTreeBind> BuildSystemTreeBinds()
    {
        List<SystemTreeBind> list = new List<SystemTreeBind>(64);

        GlobalShopDatabase shopDb = GlobalStaticDataManager.Instance.m_GlobalShopDatabase;
        if (shopDb != null)
        {
            List<DataAssetShop> shops = shopDb.GetAll();
            if (shops != null)
            {
                for (int i = 0; i < shops.Count; i++)
                {
                    DataAssetShop s = shops[i];
                    if (s == null) continue;
                    if (s.m_UpgradableSystemType == UpgradableSystemType.None) continue;
                    if (string.IsNullOrEmpty(s.m_UpgradeTreeGuid)) continue;

                    SystemTreeBind b = new SystemTreeBind();
                    b.SystemType = s.m_UpgradableSystemType;
                    b.TreeGuid = s.m_UpgradeTreeGuid;
                    b.Source = "Shop:" + s.AssetGuid;
                    list.Add(b);
                }
            }
        }
        
        // Optional fallback: if you also have a global system tree whose guid == enum name,
        // users can still use upg_nodes <TreeGuid> to inspect it.
        return list;
    }

    private bool TryGetTreeBySystem(
        UpgradableSystemType systemType,
        out DataAssetUpgradeTree tree,
        out string treeGuid,
        out string reason)
    {
        tree = null;
        treeGuid = string.Empty;
        reason = string.Empty;

        if (systemType == UpgradableSystemType.None)
        {
            reason = "SystemType is None.";
            return false;
        }

        // 1) From Shop/Workshop mapping
        string resolved;
        if (TryResolveTreeGuidFromAssets(systemType, out resolved))
        {
            treeGuid = resolved;
            tree = GlobalStaticDataManager.Instance.m_GlobalUpgradeTreeDatabase.GetByGuid(treeGuid);
            if (tree != null) return true;

            reason = $"TreeGuid resolved ({treeGuid}) but tree not found in UpgradeTreeDatabase.";
            return false;
        }

        // 2) Fallback: try enum name as TreeGuid (useful for GlobalSystemUpgrade etc.)
        string fallbackGuid = systemType.ToString();
        DataAssetUpgradeTree fallbackTree = GlobalStaticDataManager.Instance.m_GlobalUpgradeTreeDatabase.GetByGuid(fallbackGuid);
        if (fallbackTree != null)
        {
            treeGuid = fallbackGuid;
            tree = fallbackTree;
            return true;
        }

        reason = $"Cannot resolve treeGuid for systemType={systemType}. (Not found in Shop/Workshop and no tree named '{fallbackGuid}')";
        return false;
    }

    private bool TryResolveTreeGuidFromAssets(UpgradableSystemType systemType, out string treeGuid)
    {
        treeGuid = string.Empty;

        GlobalShopDatabase shopDb = GlobalStaticDataManager.Instance.m_GlobalShopDatabase;
        if (shopDb != null)
        {
            List<DataAssetShop> shops = shopDb.GetAll();
            if (shops != null)
            {
                for (int i = 0; i < shops.Count; i++)
                {
                    DataAssetShop s = shops[i];
                    if (s == null) continue;
                    if (s.m_UpgradableSystemType != systemType) continue;
                    if (string.IsNullOrEmpty(s.m_UpgradeTreeGuid)) continue;
                    treeGuid = s.m_UpgradeTreeGuid;
                    return true;
                }
            }
        }

        return false;
    }

    private void OnUpgradeByConsole(UpgradableSystemType systemType, UpgradeNodeDataAsset node)
    {
        string ng = (node != null) ? node.NodeGuid : "null";
        Debug.Log($"[UPG] OnUpgradeCB: {systemType} / {ng}");
    }
    private bool OnCanPayCost(UpgradeNodeDataAsset asset)
    {
        Debug.Log($"[UPG] OnCanPayCost");
        return true;
    }
    private void OnPayCost(UpgradeNodeDataAsset asset)
    {
        Debug.Log($"[UPG] OnPayCost");
    }
    private bool OnIsGateMet(UpgradeNodeDataAsset asset)
    {
        Debug.Log($"[UPG] OnIsGateMet");
        return true;
    }
    private bool TryParseSystemType(string[] args, int idx, out UpgradableSystemType systemType)
    {
        systemType = UpgradableSystemType.None;
        if (args == null || args.Length <= idx) return false;

        string s = args[idx];
        if (string.IsNullOrEmpty(s)) return false;

        return Enum.TryParse<UpgradableSystemType>(s, true, out systemType);
    }

    private void PrintTreeNodes(UpgradableSystemModule module, DataAssetUpgradeTree tree, HashSet<string> unlocked, string title)
    {
        if (tree == null)
        {
            Debug.LogWarning("[UPG] tree is null.");
            return;
        }

        int total = (tree.m_AllNodes != null) ? tree.m_AllNodes.Count : 0;

        StringBuilder sb = new StringBuilder(2048);
        sb.AppendLine(title);
        sb.AppendLine($"Status: {module.GetStatus().ToString()}");
        sb.AppendLine($"Tree: {tree.AssetGuid} | nodes={total}");

        for (int i = 0; i < total; i++)
        {
            UpgradeNodeDataAsset node = tree.m_AllNodes[i];
            if (node == null) continue;

            string nodeGuid = node.NodeGuid;
            if (string.IsNullOrEmpty(nodeGuid)) continue;

            char stateChar = ' ';
            if (unlocked != null)
            {
                if (unlocked.Contains(nodeGuid))
                {
                    stateChar = 'X';
                }
                else
                {
                    // available if prereq met
                    if (node.ArePrerequisitesMet(unlocked)) stateChar = '>';
                    else stateChar = ' ';
                }
            }
            else
            {
                stateChar = ' ';
            }

            string preStr = BuildPrereqString(node);
            sb.AppendLine($"[{stateChar}] {nodeGuid}{preStr}");
        }

        Debug.Log(sb.ToString());
    }

    private string BuildPrereqString(UpgradeNodeDataAsset node)
    {
        if (node == null) return string.Empty;
        List<UpgradeNodeDataAsset> pres = node.m_Prerequisites;
        if (pres == null || pres.Count == 0) return " (pre: none)";

        StringBuilder sb = new StringBuilder(128);
        sb.Append(" (pre: ");
        for (int i = 0; i < pres.Count; i++)
        {
            UpgradeNodeDataAsset p = pres[i];
            if (p == null)
            {
                sb.Append("null");
            }
            else
            {
                sb.Append(p.NodeGuid);
            }

            if (i != pres.Count - 1) sb.Append(", ");
        }
        sb.Append(")");
        return sb.ToString();
    }
}