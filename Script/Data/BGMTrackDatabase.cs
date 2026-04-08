using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

//-----------------------------------
// BGMTrackEntry
// - 单条 BGM 配置
// - 一个 key 对应一首曲子
//-----------------------------------
[Serializable]
public class BGMTrackEntry
{
    public string m_Key;
    public AudioClip m_Clip;
}

//-----------------------------------
// BGMTrackDatabase
// - 独立的背景音乐数据库
//-----------------------------------
[CreateAssetMenu(fileName = "BGMTrackDatabase", menuName = "ScriptableObjects/Audio/BGM Track Database")]
public class BGMTrackDatabase : ScriptableObject
{
    [SerializeField] public List<BGMTrackEntry> m_Entries = new List<BGMTrackEntry>();

    private Dictionary<string, BGMTrackEntry> m_EntryMap;

#if UNITY_EDITOR
    //-----------------------------------
    // OnValidate
    // - 空 key 时，自动使用 AudioClip 的资源文件名
    //-----------------------------------
    private void OnValidate()
    {
        if (m_Entries == null)
        {
            return;
        }

        for (int i = 0; i < m_Entries.Count; i++)
        {
            BGMTrackEntry entry = m_Entries[i];
            if (entry == null)
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(entry.m_Key) && entry.m_Clip != null)
            {
                string assetPath = AssetDatabase.GetAssetPath(entry.m_Clip);
                if (!string.IsNullOrEmpty(assetPath))
                {
                    entry.m_Key = Path.GetFileNameWithoutExtension(assetPath);
                }
            }
        }
    }
#endif

    //-----------------------------------
    public void Initialize()
    {
        m_EntryMap = new Dictionary<string, BGMTrackEntry>();

        for (int i = 0; i < m_Entries.Count; i++)
        {
            BGMTrackEntry entry = m_Entries[i];
            if (entry == null)
            {
                continue;
            }

            if (string.IsNullOrEmpty(entry.m_Key))
            {
                Debug.LogWarning("BGMTrackDatabase has empty key.");
                continue;
            }

            if (m_EntryMap.ContainsKey(entry.m_Key))
            {
                Debug.LogWarning("Duplicate BGM key: " + entry.m_Key);
                continue;
            }

            m_EntryMap.Add(entry.m_Key, entry);
        }
    }

    //-----------------------------------
    public BGMTrackEntry GetTrack(string key)
    {
        if (m_EntryMap == null)
        {
            Initialize();
        }

        BGMTrackEntry entry;
        if (m_EntryMap.TryGetValue(key, out entry))
        {
            return entry;
        }

        return null;
    }

    //-----------------------------------
    public BGMTrackEntry GetTrack(BGMState state)
    {
        return GetTrack(state.ToString());
    }
}