using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct PrefabEntry
{
    public string m_Key;                 // Prefab 的检索 key（唯一）
    public GameObject m_Prefab;          // 对应的 Prefab
}

//-----------------------------------
// Prefab 索引（ScriptableObject 资源库）
// 在 Project 视图：右键 Create → ScriptableObjects → PrefabIndexSO
//-----------------------------------
[CreateAssetMenu(menuName = "ScriptableObjects/Pooling/PrefabIndexSO", fileName = "PrefabIndexSO")]
public class PrefabIndexSO : ScriptableObject
{
    [Header("在此维护 key→Prefab 的映射（建议：common/level 专属分开多个 SO）")]
    public List<PrefabEntry> m_Entries = new List<PrefabEntry>();

    // 运行时字典（懒初始化）
    private Dictionary<string, GameObject> m_Map;

    //-----------------------------------
    // 初始化字典（按需）
    //-----------------------------------
    public void InitializeIfNeeded()
    {
        if (m_Map != null) return;

        m_Map = new Dictionary<string, GameObject>(m_Entries.Count);
        for (int i = 0; i < m_Entries.Count; i++)
        {
            PrefabEntry e = m_Entries[i];
            if (string.IsNullOrEmpty(e.m_Key) || e.m_Prefab == null)
            {
                continue;
            }

            if (!m_Map.ContainsKey(e.m_Key))
            {
                m_Map.Add(e.m_Key, e.m_Prefab);
            }
            else
            {
                Debug.LogWarning("PrefabIndexSO: 重复 key = " + e.m_Key, this);
            }
        }
    }

    //-----------------------------------
    // 是否包含某个 key
    //-----------------------------------
    public bool HasKey(string key)
    {
        InitializeIfNeeded();
        return m_Map != null && m_Map.ContainsKey(key);
    }

    //-----------------------------------
    // 取 Prefab（可能返回 null）
    //-----------------------------------
    public GameObject GetPrefab(string key)
    {
        InitializeIfNeeded();
        if (m_Map == null)
        {
            Debug.LogError("PrefabIndexSO: m_Map 尚未初始化", this);
            return null;
        }

        GameObject prefab;
        if (m_Map.TryGetValue(key, out prefab))
        {
            return prefab;
        }

        Debug.LogError("PrefabIndexSO 未找到 key = " + key, this);
        return null;
    }

    //-----------------------------------
    // 运行时临时注册：可用于 DLC/动态加载资源后补登记
    //-----------------------------------
    public bool RegisterAtRuntime(string key, GameObject prefab, bool overwrite = false)
    {
        InitializeIfNeeded();
        if (string.IsNullOrEmpty(key) || prefab == null) return false;

        if (m_Map.ContainsKey(key))
        {
            if (!overwrite) return false;
            m_Map[key] = prefab;
            return true;
        }
        m_Map.Add(key, prefab);
        return true;
    }

#if UNITY_EDITOR
    //-----------------------------------
    // 编辑器：当 Inspector 发生改动时自动触发
    // 1) 若 m_Key 为空且 m_Prefab 不为空 → 用 prefab.name 填充
    // 2) 自动去重：同名则追加 _1/_2/... 直到唯一
    // 3) 变更后重建运行时缓存
    //-----------------------------------
    private void OnValidate()
    {
        // 先按当前列表生成已占用 key 集合
        HashSet<string> used = new HashSet<string>();
        for (int i = 0; i < m_Entries.Count; i++)
        {
            string k = m_Entries[i].m_Key;
            if (!string.IsNullOrEmpty(k))
            {
                if (!used.Contains(k))
                {
                    used.Add(k);
                }
            }
        }

        for (int i = 0; i < m_Entries.Count; i++)
        {
            PrefabEntry entry = m_Entries[i];
            // 仅在 key 为空 且 prefab 非空 时自动填充
            if (string.IsNullOrEmpty(entry.m_Key) && entry.m_Prefab != null)
            {
                string baseKey = entry.m_Prefab.name; // 只取名字，不含路径
                string unique = MakeUniqueKey(baseKey, used);

                entry.m_Key = unique;
                m_Entries[i] = entry;
                used.Add(unique);
            }
        }

        // Inspector 改完后，重建运行时缓存
        Editor_RebuildMap();
    }

    //-----------------------------------
    // 生成唯一 key（若已存在则追加 _1/_2/...）
    //-----------------------------------
    private string MakeUniqueKey(string baseKey, HashSet<string> used)
    {
        if (!used.Contains(baseKey))
        {
            return baseKey;
        }

        int suffix = 1;
        string candidate = baseKey + "_" + suffix.ToString();
        while (used.Contains(candidate))
        {
            suffix++;
            candidate = baseKey + "_" + suffix.ToString();
        }
        return candidate;
    }

    //-----------------------------------
    // 仅编辑器调试用：清空缓存（比如变更列表后强制重建）
    //-----------------------------------
    public void Editor_RebuildMap()
    {
        m_Map = null;
        InitializeIfNeeded();
    }
#endif
}
