//-----------------------------------
// DataAssetRewardGroup (Weighted Pick One + Normalized Pick)
//-----------------------------------
using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "DataAssetRewardGroup_", menuName = "ScriptableObjects/RewardGroup/DataAssetRewardGroup", order = 1)]
public class DataAssetRewardGroup : GuidAssetBase
{
    [Serializable]
    public class Entry
    {
        public DataAssetReward m_Reward;
        [Min(0)] public int m_Weight = 1;
    }

    [Header("RewardGroupAssets")]
    [SerializeField] private List<Entry> m_Entries = new List<Entry>();

    public IReadOnlyList<Entry> Entries
    {
        get { return m_Entries; }
    }

    public int TotalWeight
    {
        get { return GetTotalWeight(); }
    }

    public bool IsEmpty
    {
        get { return GetTotalWeight() <= 0; }
    }

    //-----------------------------------
    // Pick Random
    //-----------------------------------
    public DataAssetReward RollOne()
    {
        int totalWeight = GetTotalWeight();
        if (totalWeight <= 0)
            return null;

        int roll = UnityEngine.Random.Range(0, totalWeight);
        return GetByRoll(roll);
    }

    //-----------------------------------
    // Pick By Normalized [0,1]
    //-----------------------------------
    public DataAssetReward GetByNormalized01(float t01)
    {
        int totalWeight = GetTotalWeight();
        if (totalWeight <= 0)
            return null;

        float t = Mathf.Clamp01(t01);
        int roll = (int)(t * totalWeight);
        if (roll >= totalWeight)
            roll = totalWeight - 1;

        return GetByRoll(roll);
    }

    //-----------------------------------
    // Utility
    //-----------------------------------
    public DataAssetReward GetFirstValid()
    {
        for (int i = 0; i < m_Entries.Count; i++)
        {
            Entry entry = m_Entries[i];
            if (entry == null) continue;
            if (entry.m_Reward == null) continue;
            if (entry.m_Weight <= 0) continue;
            return entry.m_Reward;
        }

        return null;
    }

    private int GetTotalWeight()
    {
        int total = 0;

        for (int i = 0; i < m_Entries.Count; i++)
        {
            Entry entry = m_Entries[i];
            if (entry == null) continue;
            if (entry.m_Reward == null) continue;
            if (entry.m_Weight <= 0) continue;

            total += entry.m_Weight;
        }

        return total;
    }

    private DataAssetReward GetByRoll(int roll)
    {
        for (int i = 0; i < m_Entries.Count; i++)
        {
            Entry entry = m_Entries[i];
            if (entry == null) continue;
            if (entry.m_Reward == null) continue;
            if (entry.m_Weight <= 0) continue;

            roll -= entry.m_Weight;
            if (roll < 0)
                return entry.m_Reward;
        }

        return null;
    }
}