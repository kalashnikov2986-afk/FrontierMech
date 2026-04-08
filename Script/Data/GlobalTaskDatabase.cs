//-----------------------------------
// GlobalTaskDatabase
//-----------------------------------
using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "GlobalTaskDatabase", menuName = "ScriptableObjects/Global/GlobalTaskDatabase")]
public class GlobalTaskDatabase : DatabaseBase<DataAssetTask>
{
    protected override string GetGuid(DataAssetTask data)
    {
        return data.AssetGuid;
    }

    //-----------------------------------
    // Pick by progressTier (strict) + weight + seed
    //-----------------------------------
    public bool TryPickByWeightAndProgressTier(
        TaskType taskType,
        int progressTier,
        int seed,
        out DataAssetTask result)
    {
        result = null;

        List<DataAssetTask> all = GetAll();
        if (all == null || all.Count == 0)
        {
            return false;
        }

        // 1) sum total weight (strict tier filter)
        int totalWeight = 0;
        for (int i = 0; i < all.Count; i++)
        {
            DataAssetTask data = all[i];
            if (data == null)
            {
                continue;
            }

            if (data.m_TaskType != taskType)
            {
                continue;
            }

            if (!IsProgressTierMatch(data, progressTier))
            {
                continue;
            }

            int w = data.m_Weight;
            if (w <= 0)
            {
                continue;
            }

            totalWeight += w;
        }

        if (totalWeight <= 0)
        {
            return false;
        }

        // 2) deterministic roll
        System.Random rng = new System.Random(seed);
        int roll = rng.Next(totalWeight); // [0, totalWeight) :contentReference[oaicite:1]{index=1}

        // 3) walk cumulative weights
        int acc = 0;
        for (int i = 0; i < all.Count; i++)
        {
            DataAssetTask data = all[i];
            if (data == null)
            {
                continue;
            }

            if (data.m_TaskType != taskType)
            {
                continue;
            }

            if (!IsProgressTierMatch(data, progressTier))
            {
                continue;
            }

            int w = data.m_Weight;
            if (w <= 0)
            {
                continue;
            }

            acc += w;
            if (roll < acc)
            {
                result = data;
                return true;
            }
        }

        // 理论上不会走到这里（除非 totalWeight 与遍历条件不一致）
        return false;
    }

    public DataAssetTask PickByWeightAndProgressTier(TaskType taskType, int progressTier, int seed)
    {
        DataAssetTask result;
        bool ok = TryPickByWeightAndProgressTier(taskType, progressTier, seed, out result);
        return ok ? result : null;
    }

    private static bool IsProgressTierMatch(DataAssetTask data, int progressTier)
    {
        // progressTier 严格条件：必须落在区间内（含边界）
        // 如果你的 IntRange 字段名不是 m_Min/m_Max，请改这一行。
        return progressTier >= data.m_ProgressTier.m_Min && progressTier <= data.m_ProgressTier.m_Max;
    }
}