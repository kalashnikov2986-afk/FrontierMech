//-----------------------------------
// GlobalGameRewardManager
//-----------------------------------
using System;
using UnityEngine;

public class GlobalGameRewardManager
{
    //-----------------------------------
    // Refs
    //-----------------------------------
    private GlobalRewardDatabase m_RewardDb;
    private GlobalRewardGroupDatabase m_RewardGroupDb;
    private GlobalGameEconomyManager m_Econ;

    //-----------------------------------
    // Initialize
    //-----------------------------------
    public void PostLoadProfile()
    {
        GlobalStaticDataManager sm = GlobalStaticDataManager.Instance;

        m_RewardDb = sm.m_GlobalRewardDatabase;
        m_RewardGroupDb = sm.m_GlobalRewardGroupDatabase;
        m_Econ = GlobalGameManager.Instance.m_GlobalGameEconomyManager;
    }

    //-----------------------------------
    // 单条 Reward
    //-----------------------------------
    public bool TryGrantRewardByGuid(
    string rewardGuid,
    bool allowOverflowToMail,
    out int mailId,
    out TransferBundle grantedReward)
    {
        mailId = -1;
        grantedReward = default;

        if (string.IsNullOrEmpty(rewardGuid))
        {
            Debug.LogWarning("[Reward] rewardGuid is null or empty.");
            return false;
        }

        if (m_RewardDb == null)
        {
            Debug.LogWarning("[Reward] Reward database is null.");
            return false;
        }

        DataAssetReward reward = m_RewardDb.GetByGuid(rewardGuid);
        if (reward == null)
        {
            Debug.LogWarning("[Reward] Reward not found. guid=" + rewardGuid);
            return false;
        }

        return GrantRewardInternal(reward, allowOverflowToMail, out mailId, out grantedReward);
    }

    //-----------------------------------
    // RewardGroup：按 seed 抽
    //-----------------------------------
    public bool TryGrantRewardGroupByGuid(
     string rewardGroupGuid,
     bool allowOverflowToMail,
     out int mailId,
     out TransferBundle grantedReward,
     int seed = int.MinValue)
    {
        mailId = -1;
        grantedReward = default;

        if (string.IsNullOrEmpty(rewardGroupGuid))
        {
            Debug.LogWarning("[Reward] rewardGroupGuid is null or empty.");
            return false;
        }

        if (m_RewardGroupDb == null)
        {
            Debug.LogWarning("[Reward] RewardGroup database is null.");
            return false;
        }

        DataAssetRewardGroup group = m_RewardGroupDb.GetByGuid(rewardGroupGuid);
        if (group == null)
        {
            Debug.LogWarning("[Reward] RewardGroup not found. guid=" + rewardGroupGuid);
            return false;
        }

        DataAssetReward reward = null;

        if (seed == int.MinValue)
        {
            reward = group.RollOne();
        }
        else
        {
            System.Random rng = new System.Random(seed);
            float t01 = (float)rng.NextDouble();
            reward = group.GetByNormalized01(t01);
        }

        if (reward == null)
        {
            Debug.LogWarning("[Reward] RewardGroup resolved null reward. guid=" + rewardGroupGuid);
            return false;
        }

        return GrantRewardInternal(reward, allowOverflowToMail, out mailId, out grantedReward);
    }

    //-----------------------------------
    // RewardGroup：按归一化值取
    // 给任务 completeLevel 这种场景用
    //-----------------------------------
    public bool TryGrantRewardGroupByNormalized01(
        string rewardGroupGuid,
        float t01,
        bool allowOverflowToMail,
        out int mailId,
        out TransferBundle grantedReward)
    {
        mailId = -1;
        grantedReward = default;

        if (string.IsNullOrEmpty(rewardGroupGuid))
        {
            Debug.LogWarning("[Reward] rewardGroupGuid is null or empty.");
            return false;
        }

        if (m_RewardGroupDb == null)
        {
            Debug.LogWarning("[Reward] RewardGroup database is null.");
            return false;
        }

        DataAssetRewardGroup group = m_RewardGroupDb.GetByGuid(rewardGroupGuid);
        if (group == null)
        {
            Debug.LogWarning("[Reward] RewardGroup not found. guid=" + rewardGroupGuid);
            return false;
        }

        DataAssetReward reward = group.GetByNormalized01(t01);
        if (reward == null)
        {
            Debug.LogWarning("[Reward] RewardGroup resolved null reward. guid=" + rewardGroupGuid + " t01=" + t01);
            return false;
        }

        return GrantRewardInternal(reward, allowOverflowToMail, out mailId, out grantedReward);
    }
    //-----------------------------------
    // Internal
    //-----------------------------------
    private bool GrantRewardInternal(
       DataAssetReward reward,
       bool allowOverflowToMail,
       out int mailId,
       out TransferBundle grantedReward)
    {
        mailId = -1;
        grantedReward = default;

        if (reward == null)
        {
            Debug.LogWarning("[Reward] Reward is null.");
            return false;
        }

        if (m_Econ == null)
        {
            Debug.LogWarning("[Reward] Economy manager is null.");
            return false;
        }

        grantedReward = reward.m_RewardOverride;
        return m_Econ.TryGrantReward(grantedReward, allowOverflowToMail, out mailId);
    }
}