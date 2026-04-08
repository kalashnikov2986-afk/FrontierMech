//-----------------------------------
// UpgradeTreeDataAsset
// - 支持多个入口节点（Entry Nodes）
// - 节点关系以 Node.Prerequisites 为准（单一事实来源）
// - Children 由 Tree 缓存反推（避免重复序列化数据不同步）
//-----------------------------------
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "DataAssetUpgradeTree_", menuName = "ScriptableObjects/Upgrade/DataAssetUpgradeTree")]
public class DataAssetUpgradeTree : GuidAssetBase
{
    [Header("TreeType")]
    public UpgradableSystemType m_UpgradableSystemType;
    [Header("Entry Nodes")]
    public List<UpgradeNodeDataAsset> m_EntryNodes = new List<UpgradeNodeDataAsset>();

    [Header("Optional: index for fast lookup / validation")]
    public List<UpgradeNodeDataAsset> m_AllNodes = new List<UpgradeNodeDataAsset>();

    // -----------------------------
    // Runtime/Editor cache (not serialized)
    // -----------------------------
    [System.NonSerialized] private Dictionary<string, UpgradeNodeDataAsset> m_ByGuid;
    [System.NonSerialized] private Dictionary<UpgradeNodeDataAsset, List<UpgradeNodeDataAsset>> m_ChildrenCache;

    public void BuildCache()
    {
        if (m_ByGuid == null)
            m_ByGuid = new Dictionary<string, UpgradeNodeDataAsset>(256);
        else
            m_ByGuid.Clear();

        if (m_ChildrenCache == null)
            m_ChildrenCache = new Dictionary<UpgradeNodeDataAsset, List<UpgradeNodeDataAsset>>(256);
        else
            m_ChildrenCache.Clear();

        // 1) ByGuid
        int nodeCount = (m_AllNodes != null) ? m_AllNodes.Count : 0;
        for (int i = 0; i < nodeCount; i++)
        {
            UpgradeNodeDataAsset node = m_AllNodes[i];
            if (node == null)
                continue;

            string guid = node.NodeGuid;
            if (string.IsNullOrEmpty(guid))
                continue;

            if (!m_ByGuid.ContainsKey(guid))
                m_ByGuid.Add(guid, node);
        }

        // 2) ChildrenCache (reverse from prerequisites)
        for (int i = 0; i < nodeCount; i++)
        {
            UpgradeNodeDataAsset child = m_AllNodes[i];
            if (child == null)
                continue;

            List<UpgradeNodeDataAsset> pres = child.m_Prerequisites;
            if (pres == null || pres.Count == 0)
                continue;

            int preCount = pres.Count;
            for (int p = 0; p < preCount; p++)
            {
                UpgradeNodeDataAsset parent = pres[p];
                if (parent == null)
                    continue;

                List<UpgradeNodeDataAsset> children;
                if (!m_ChildrenCache.TryGetValue(parent, out children))
                {
                    children = new List<UpgradeNodeDataAsset>(4);
                    m_ChildrenCache.Add(parent, children);
                }

                if (!children.Contains(child))
                    children.Add(child);
            }
        }
    }

    public UpgradeNodeDataAsset GetNodeByGuid(string nodeGuid)
    {
        if (string.IsNullOrEmpty(nodeGuid))
            return null;

        if (m_ByGuid == null)
            BuildCache();

        UpgradeNodeDataAsset node;
        if (m_ByGuid.TryGetValue(nodeGuid, out node))
            return node;

        return null;
    }

    public List<UpgradeNodeDataAsset> GetChildren(UpgradeNodeDataAsset parent)
    {
        if (parent == null)
            return null;

        if (m_ChildrenCache == null)
            BuildCache();

        List<UpgradeNodeDataAsset> children;
        if (m_ChildrenCache.TryGetValue(parent, out children))
            return children;

        return null;
    }
}
