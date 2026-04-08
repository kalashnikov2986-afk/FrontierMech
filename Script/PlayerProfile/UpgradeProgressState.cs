using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// UpgradeProgressState
//-----------------------------------
[Serializable]
public class UpgradeProgressState
{
    // 已点亮的节点 GUID（存档字段）
    [SerializeField]
    public List<string> m_AppliedNodeGuids = new List<string>();

    // 运行时缓存（不序列化）
    [NonSerialized]
    private HashSet<string> m_AppliedSet = new HashSet<string>();

    //-----------------------------------
    // Cache
    //-----------------------------------
    public void BuildCache()
    {
        m_AppliedSet.Clear();
        int i = 0;
        for (i = 0; i < m_AppliedNodeGuids.Count; i++)
        {
            string guid = m_AppliedNodeGuids[i];
            m_AppliedSet.Add(guid);
        }
    }

    //-----------------------------------
    // Query
    //-----------------------------------
    public bool HasApplied(string nodeGuid)
    {
        return m_AppliedSet.Contains(nodeGuid);
    }
    //-----------------------------------
    // Mutations
    //-----------------------------------
    public bool MarkApplied(string nodeGuid)
    {
        if (m_AppliedSet.Contains(nodeGuid))
        {
            Debug.LogError($"{nodeGuid} Already applied.");
            return false;
        }

        m_AppliedSet.Add(nodeGuid);
        m_AppliedNodeGuids.Add(nodeGuid);
        return true;
    }

    public int MarkAppliedRange(List<string> nodeGuids)
    {
        int added = 0;
        int i = 0;
        for (i = 0; i < nodeGuids.Count; i++)
        {
            string g = nodeGuids[i];
            if (m_AppliedSet.Add(g))
            {
                m_AppliedNodeGuids.Add(g);
                added++;
            }
        }
        return added;
    }
    public void ResetAll()
    {
        if (m_AppliedNodeGuids != null)
        {
            m_AppliedNodeGuids.Clear();
        }

        if (m_AppliedSet != null)
        {
            m_AppliedSet.Clear();
        }
    }
    public void OnAfterDeserialize()
    {
        // 反序列化后重建缓存
        BuildCache();
    }
}
//-----------------------------------
// UpgradeProgressState
//-----------------------------------
[Serializable]
public class SystemUpgradeProgressEntry
{
    public UpgradableSystemType m_SystemType;

    // 该系统对应的“树节点已升级集合”
    public UpgradeProgressState m_Progress = new UpgradeProgressState();
}
//-----------------------------------
// SystemUpgradeProgressState
//-----------------------------------
[Serializable]
public class SystemUpgradeProgressState
{
    public List<SystemUpgradeProgressEntry> m_Entries = new List<SystemUpgradeProgressEntry>();

    [NonSerialized]
    private Dictionary<UpgradableSystemType, UpgradeProgressState> m_Cache;

    public void BuildCache()
    {
        m_Cache = new Dictionary<UpgradableSystemType, UpgradeProgressState>();

        int i = 0;
        for (i = 0; i < m_Entries.Count; i++)
        {
            SystemUpgradeProgressEntry e = m_Entries[i];
            if (e == null) { continue; }
            if (!m_Cache.ContainsKey(e.m_SystemType))
            {
                if (e.m_Progress != null) { e.m_Progress.BuildCache(); }
                m_Cache.Add(e.m_SystemType, e.m_Progress);
            }
        }
    }

    public UpgradeProgressState GetOrCreate(UpgradableSystemType type)
    {
        if (m_Cache == null) { BuildCache(); }

        UpgradeProgressState state;
        if (m_Cache.TryGetValue(type, out state))
        {
            return state;
        }

        SystemUpgradeProgressEntry entry = new SystemUpgradeProgressEntry();
        entry.m_SystemType = type;
        //entry.m_Progress = new UpgradeProgressState();
        entry.m_Progress.BuildCache();

        m_Entries.Add(entry);
        m_Cache.Add(type, entry.m_Progress);
        return entry.m_Progress;
    }

    public bool HasApplied(UpgradableSystemType type, string nodeGuid)
    {
        UpgradeProgressState p = GetOrCreate(type);
        return p.HasApplied(nodeGuid);
    }

    public void MarkApplied(UpgradableSystemType type, string nodeGuid)
    {
        UpgradeProgressState p = GetOrCreate(type);
        p.MarkApplied(nodeGuid);
    }
}