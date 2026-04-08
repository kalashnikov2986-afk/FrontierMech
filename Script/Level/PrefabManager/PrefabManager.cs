using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// Prefab 库枚举（根据需要扩展）
//-----------------------------------
public enum PrefabGroup
{
    Common,     // 通用
    MainObjectiveStarter,   // 任务启动器
    MainObjectiveFinisher,  // 任务完成器
    SideObjectiveStarter,   // 任务启动器
    SideObjectiveFinisher,  // 任务完成器
    ProgressObjectiveStarter,   // 任务启动器
    ProgressObjectiveFinisher,  // 任务完成器
    LootInventory,  // 掉落物品
}
//-----------------------------------
// LevelPrefabManager (枚举 → PrefabIndexSO)
//-----------------------------------
public class PrefabManager : MonoBehaviour
{
    public static PrefabManager Instance { get; private set; }

    [System.Serializable]
    public struct GroupEntry
    {
        public PrefabGroup m_Group;      // 枚举
        public PrefabIndexSO m_IndexSO;  // 对应 SO
    }

    [Header("在 Inspector 里配置每个枚举对应的 PrefabIndexSO")]
    public List<GroupEntry> m_GroupEntries = new List<GroupEntry>();

    private Dictionary<PrefabGroup, PrefabIndexSO> m_Map = new Dictionary<PrefabGroup, PrefabIndexSO>();
    public List<Sprite> m_IconSprites = new List<Sprite>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        m_Map.Clear();
        for (int i = 0; i < m_GroupEntries.Count; i++)
        {
            GroupEntry entry = m_GroupEntries[i];
            if (!m_Map.ContainsKey(entry.m_Group) && entry.m_IndexSO != null)
            {
                m_Map.Add(entry.m_Group, entry.m_IndexSO);
            }
        }
    }

    //-----------------------------------
    // 获取 Prefab
    //-----------------------------------
    public GameObject GetPrefab(PrefabGroup group, string key)
    {
        PrefabIndexSO so;
        if (!m_Map.TryGetValue(group, out so) || so == null)
        {
            Debug.LogError("LevelPrefabManager: 未找到组 " + group);
            return null;
        }
        return so.GetPrefab(key);
    }

    //-----------------------------------
    // 实例化 Prefab
    //-----------------------------------
    public GameObject Spawn(PrefabGroup group, string key, Vector3 position, Quaternion rotation, Transform parent = null)
    {
        GameObject prefab = GetPrefab(group, key);
        if (prefab == null) return null;

        GameObject go = Instantiate(prefab, position, rotation, parent);
        go.name = group + ":" + key;
        return go;
    }

    public Sprite GetValidIcon(int m_IconIndex)
    {
        if(m_IconIndex >= 0 && m_IconIndex < m_IconSprites.Count)
        {
            return m_IconSprites[m_IconIndex];
        }
        return m_IconSprites[0];
    }
}
