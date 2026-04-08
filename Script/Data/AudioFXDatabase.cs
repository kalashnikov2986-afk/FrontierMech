using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

//-----------------------------------
// AudioFXEntry
// - 单条音效配置
// - 一个 key 对应一个 AudioClip
//-----------------------------------
[Serializable]
public class AudioFXEntry
{
    public string m_Key;
    public AudioClip m_Clip;
}

//-----------------------------------
// AudioFXDatabase
// - 独立的音效数据库
//-----------------------------------
[CreateAssetMenu(fileName = "AudioFXDatabase", menuName = "ScriptableObjects/Audio/Audio FX Database")]
public class AudioFXDatabase : ScriptableObject
{
    [SerializeField] public List<AudioFXEntry> m_Entries = new List<AudioFXEntry>();

    private Dictionary<string, AudioFXEntry> m_EntryMap;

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
            AudioFXEntry entry = m_Entries[i];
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
        m_EntryMap = new Dictionary<string, AudioFXEntry>();

        for (int i = 0; i < m_Entries.Count; i++)
        {
            AudioFXEntry entry = m_Entries[i];
            if (entry == null)
            {
                continue;
            }

            if (string.IsNullOrEmpty(entry.m_Key))
            {
                Debug.LogWarning("AudioFXDatabase has empty key.");
                continue;
            }

            if (m_EntryMap.ContainsKey(entry.m_Key))
            {
                Debug.LogWarning("Duplicate FX key: " + entry.m_Key);
                continue;
            }

            m_EntryMap.Add(entry.m_Key, entry);
        }
    }

    //-----------------------------------
    public AudioFXEntry GetEntry(string key)
    {
        if (m_EntryMap == null)
        {
            Initialize();
        }

        AudioFXEntry entry;
        if (m_EntryMap.TryGetValue(key, out entry))
        {
            return entry;
        }

        return null;
    }

    //-----------------------------------
    public AudioClip GetClip(string key)
    {
        AudioFXEntry entry = GetEntry(key);
        if (entry != null)
        {
            return entry.m_Clip;
        }

        return null;
    }
}