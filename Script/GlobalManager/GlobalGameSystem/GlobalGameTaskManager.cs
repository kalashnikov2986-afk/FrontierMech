//-----------------------------------
// GlobalGameTaskManager (Refactored)
//-----------------------------------
using System;
using System.Collections.Generic;
using UnityEngine;

public class GlobalGameTaskManager
{
    //-----------------------------------
    // Const
    //-----------------------------------
    private const int CONTRACT_AVAILABLE = 6;
    private const int CONTRACT_ACTIVE_MAX = 3;
    private const int INTEL_ACTIVE_MAX = 2;
    private const int EXPLORE_AVAILABLE_MIN = 3;
    private const int EXPLORE_AVAILABLE_MAX = 5;

    //-----------------------------------
    // Refs
    //-----------------------------------
    private PlayerProfileRuntime m_Profile;
    private TaskProgressState m_State;

    private MainlineTaskSequence m_Mainline;
    private GlobalTaskDatabase m_ContractDb;
    private GlobalTaskDatabase m_IntelDb;
    private GlobalTaskDatabase m_ExploreDb;
    private GlobalRewardGroupDatabase m_RewardGroupDb;
    private GlobalRewardDatabase m_RewardDb;
    private GlobalGameEconomyManager m_Econ;
    //-----------------------------------
    // Lifecycle
    //-----------------------------------
    public void PostLoadProfile()
    {
        m_Profile = GlobalProfileManager.Instance.ActiveProfile;
        m_State = m_Profile.m_TaskProgress;
        m_Econ = GlobalGameManager.Instance.m_GlobalGameEconomyManager;
        GlobalStaticDataManager sm = GlobalStaticDataManager.Instance;
        m_Mainline = sm.m_MainlineTaskSequence;
        m_ContractDb = sm.m_GlobalContractTaskDatabase;
        m_IntelDb = sm.m_GlobalIntelTaskDatabase;
        m_ExploreDb = sm.m_GlobalExploreTaskDatabase;
        m_RewardGroupDb = sm.m_GlobalRewardGroupDatabase;
        m_RewardDb = sm.m_GlobalRewardDatabase;
        EnsureSupplyForToday();
    }

    //-----------------------------------
    // Public - Mainline
    //-----------------------------------
    public DataAssetTask GetCurrentMainlineTask()
    {
        int idx = m_State.m_MainlineIndex;
        if (idx < 0) idx = 0;

        List<DataAssetTask> list = (m_Mainline == null) ? null : m_Mainline.m_Mainline;
        if (list == null) return null;
        if (idx >= list.Count) return null;

        return list[idx];
    }

    private void MarkCurrentMainlineCompleted()
    {
        DataAssetTask cur = GetCurrentMainlineTask();
        if (cur == null) return;

        string guid = cur.AssetGuid;
        if (!m_State.m_CompletedMainTaskGuids.Contains(guid))
        {
            m_State.m_CompletedMainTaskGuids.Add(guid);
        }

        m_State.m_MainlineIndex += 1;
    }

    //-----------------------------------
    // Day / Expire / Supply
    //-----------------------------------
    public void AdvanceDayAfterRaid()
    {
        m_State.m_Day += 1;

        ExpireActiveOffers(m_State.m_ContractActive);
        ExpireActiveOffers(m_State.m_IntelActive);

        m_State.ClearAllSupply();
        EnsureSupplyForToday();
    }

    public void EnsureSupplyForToday()
    {
        int day = m_State.m_Day;
        if (m_State.m_SupplyGeneratedDay == day)
            return;

        int supplySeed = BuildStableSeed(m_Profile.m_ProfileName, day);
        m_State.m_SupplySeed = supplySeed;
        m_State.m_SupplyGeneratedDay = day;

        int progressTier = GetProgressTier();

        GenerateContractAvailable(day, progressTier, supplySeed);
        GenerateExploreAvailable(day, progressTier, supplySeed);
    }

    private void ExpireActiveOffers(List<TaskOfferRecord> list)
    {
        int day = m_State.m_Day;

        for (int i = list.Count - 1; i >= 0; i--)
        {
            TaskOfferRecord o = list[i];
            if (o == null)
            {
                list.RemoveAt(i);
                continue;
            }

            if (o.m_ExpireDay >= 0 && day >= o.m_ExpireDay)
            {
                list.RemoveAt(i);
            }
        }
    }

    //-----------------------------------
    // UI查询合同
    //-----------------------------------
    public List<TaskOfferRecord> GetContractAvailable()
    {
        EnsureSupplyForToday();
        return m_State.m_ContractAvailable;
    }

    public List<TaskOfferRecord> GetContractActive()
    {
        return m_State.m_ContractActive;
    }

    public List<TaskOfferRecord> GetIntelActive()
    {
        return m_State.m_IntelActive;
    }

    public List<TaskOfferRecord> GetExploreAvailables()
    {
        EnsureSupplyForToday();
        return m_State.m_ExploreAvailables;
    }

    public DataAssetTask GetTaskData(TaskOfferRecord offer)
    {
        if (offer == null) return null;

        GlobalTaskDatabase db = GetDb(offer.m_TaskType);
        if (db == null) return null;

        return db.GetByGuid(offer.m_TaskGuid);
    }

    //-----------------------------------
    // 承接合同
    //-----------------------------------
    public bool TryAcceptContract(string offerId, out string reason)
    {
        reason = string.Empty;
        EnsureSupplyForToday();

        if (m_State.m_ContractActive.Count >= CONTRACT_ACTIVE_MAX)
        {
            reason = "Contract active slots full.";
            return false;
        }

        TaskOfferRecord offer = FindOffer(m_State.m_ContractAvailable, offerId);
        if (offer == null)
        {
            reason = "Offer not found.";
            return false;
        }

        DataAssetTask task = m_ContractDb.GetByGuid(offer.m_TaskGuid);
        if (task == null)
        {
            reason = "Task not found.";
            return false;
        }

        if (!IsGateMet(task.m_Gate))
        {
            reason = "Gate not met.";
            return false;
        }

        if (!TryPayAcquireCost(task, out reason))
            return false;

        // 接取时才生成 expire day（符合你的设计：接取时生成 3~7 Day）
        if (offer.m_ExpireDay < 0)
        {
            int add = RollIntRangeInclusive(task.m_ExpireDays, offer.m_Seed ^ 0x51EDC0DE);
            offer.m_ExpireDay = m_State.m_Day + Mathf.Max(0, add);
        }

        RemoveOfferOnce(m_State.m_ContractAvailable, offerId);
        m_State.m_ContractActive.Add(offer);
        return true;
    }
    //-----------------------------------
    // 放弃合同
    //-----------------------------------
    public bool TryAbandonContract(string offerId, out string reason)
    {
        reason = string.Empty;

        bool removed = RemoveOfferOnce(m_State.m_ContractActive, offerId);
        if (!removed)
        {
            reason = "Active contract not found.";
            return false;
        }

        // 这里可以挂你的“定金扣除/信誉惩罚”等逻辑（现在先不做）
        return true;
    }

    //-----------------------------------
    // 激活情报
    // 随机抽：TryCreateIntelLeadBySeed(seed, out offerId, out reason)
    // 指定某条：TryCreateIntelLeadByTaskGuid(taskGuid, out offerId, out reason)
    //-----------------------------------
    public bool TryCreateIntelLeadBySeed(int seed, out string offerId, out string reason)
    {
        offerId = string.Empty;
        reason = string.Empty;

        if (m_State.m_IntelActive.Count >= INTEL_ACTIVE_MAX)
        {
            reason = "Intel active slots full.";
            return false;
        }

        int progressTier = GetProgressTier();
        DataAssetTask picked = m_IntelDb.PickByWeightAndProgressTier(TaskType.Intel, progressTier, seed);
        if (picked == null)
        {
            reason = "No intel task for current ProgressTier.";
            return false;
        }

        if (!IsGateMet(picked.m_Gate))
        {
            reason = "Gate not met.";
            return false;
        }

        if (!TryPayAcquireCost(picked, out reason))
            return false;

        TaskOfferRecord o = BuildOfferRecord(TaskType.Intel, picked.AssetGuid, m_State.m_Day, m_State.m_IntelActive.Count, seed);
        int add = RollIntRangeInclusive(picked.m_ExpireDays, o.m_Seed ^ 0x13579BDF);
        o.m_ExpireDay = (add < 0) ? -1 : (m_State.m_Day + Mathf.Max(0, add));

        m_State.m_IntelActive.Add(o);
        offerId = o.m_OfferId;
        return true;
    }
    //-----------------------------------
    // 激活情报
    //-----------------------------------
    public bool TryCreateIntelLeadByTaskGuid(string taskGuid, out string offerId, out string reason)
    {
        offerId = string.Empty;
        reason = string.Empty;

        if (m_State.m_IntelActive.Count >= INTEL_ACTIVE_MAX)
        {
            reason = "Intel active slots full.";
            return false;
        }

        DataAssetTask task = m_IntelDb.GetByGuid(taskGuid);
        if (task == null)
        {
            reason = "Task not found.";
            return false;
        }

        if (!IsGateMet(task.m_Gate))
        {
            reason = "Gate not met.";
            return false;
        }

        if (!TryPayAcquireCost(task, out reason))
            return false;

        int seed = BuildStableSeed(taskGuid, m_State.m_Day ^ 0x2468ACE);
        TaskOfferRecord o = BuildOfferRecord(TaskType.Intel, taskGuid, m_State.m_Day, m_State.m_IntelActive.Count, seed);

        int add = RollIntRangeInclusive(task.m_ExpireDays, o.m_Seed ^ 0x13579BDF);
        o.m_ExpireDay = (add < 0) ? -1 : (m_State.m_Day + Mathf.Max(0, add));

        m_State.m_IntelActive.Add(o);
        offerId = o.m_OfferId;
        return true;
    }

    //-----------------------------------
    // 执行探索任务
    //-----------------------------------
    public bool TryConsumeExplore(string offerId, out TaskOfferRecord offer, out string reason)
    {
        offer = null;
        reason = string.Empty;

        EnsureSupplyForToday();

        TaskOfferRecord found = FindOffer(m_State.m_ExploreAvailables, offerId);
        if (found == null)
        {
            reason = "Explore offer not found.";
            return false;
        }

        DataAssetTask task = m_ExploreDb.GetByGuid(found.m_TaskGuid);
        if (task == null)
        {
            reason = "Task not found.";
            return false;
        }

        if (!IsGateMet(task.m_Gate))
        {
            reason = "Gate not met.";
            return false;
        }

        if (!TryPayAcquireCost(task, out reason))
            return false;

        // 只有 Gate+扣费成功，才真正消耗该 Explore offer
        RemoveOfferOnce(m_State.m_ExploreAvailables, offerId);
        offer = found;
        return true;
    }

    //-----------------------------------
    // Supply Generation
    //-----------------------------------
    private void GenerateContractAvailable(int day, int progressTier, int supplySeed)
    {
        m_State.m_ContractAvailable.Clear();

        HashSet<string> used = new HashSet<string>();
        for (int i = 0; i < CONTRACT_AVAILABLE; i++)
        {
            int slotSeed = MixSeed(supplySeed, (int)TaskType.Contract, i);
            DataAssetTask picked = PickUnique(m_ContractDb, TaskType.Contract, progressTier, slotSeed, used);
            if (picked == null) continue;

            TaskOfferRecord o = BuildOfferRecord(TaskType.Contract, picked.AssetGuid, day, i, slotSeed);
            int add = RollIntRangeInclusive(picked.m_ExpireDays, o.m_Seed ^ 0x51EDC0DE);
            o.m_ExpireDay = day + Mathf.Max(0, add);
            m_State.m_ContractAvailable.Add(o);
        }
    }

    private void GenerateExploreAvailable(int day, int progressTier, int supplySeed)
    {
        m_State.m_ExploreAvailables.Clear();

        System.Random rng = new System.Random(MixSeed(supplySeed, 0x7F4A7C15));
        int count = rng.Next(EXPLORE_AVAILABLE_MIN, EXPLORE_AVAILABLE_MAX + 1);

        HashSet<string> used = new HashSet<string>();
        for (int i = 0; i < count; i++)
        {
            int slotSeed = MixSeed(supplySeed, (int)TaskType.Explore, i);
            DataAssetTask picked = PickUnique(m_ExploreDb, TaskType.Explore, progressTier, slotSeed, used);
            if (picked == null) continue;

            TaskOfferRecord o = BuildOfferRecord(TaskType.Explore, picked.AssetGuid, day, i, slotSeed);
            o.m_ExpireDay = day; // Explore 供给只承诺当天
            m_State.m_ExploreAvailables.Add(o);
        }
    }

    private DataAssetTask PickUnique(GlobalTaskDatabase db, TaskType type, int progressTier, int seed, HashSet<string> used)
    {
        for (int t = 0; t < 4; t++)
        {
            DataAssetTask picked = db.PickByWeightAndProgressTier(type, progressTier, seed + t * 17);
            if (picked == null) return null;

            if (used.Add(picked.AssetGuid))
                return picked;
        }
        return null;
    }

    private TaskOfferRecord BuildOfferRecord(TaskType type, string taskGuid, int day, int slotIndex, int seed)
    {
        TaskOfferRecord o = new TaskOfferRecord();
        o.m_TaskType = type;
        o.m_TaskGuid = taskGuid;
        o.m_CreatedDay = day;

        o.m_OfferId = "D" + day + "_" + type.ToString() + "_" + slotIndex + "_" + ShortGuid(taskGuid);
        o.m_Seed = MixSeed(seed, StableHash32(o.m_OfferId));

        o.m_ExpireDay = -1;
        return o;
    }

    //-----------------------------------
    // Cost / Gate / Tier
    //-----------------------------------
    private int GetProgressTier()
    {
        // 你的设计：ProgressTier 只由主线章节决定。
        // 如果你已经把 m_StoryChapter 当作 ProgressTier 在用，这里直接返回即可。
        return m_Profile.m_StoryChapter;
    }

    private bool IsGateMet(UnlockGate gate)
    {
        if (gate == null) return true;

        if (gate.m_RequireStoryChapter > 0 && m_Profile.m_StoryChapter < gate.m_RequireStoryChapter)
            return false;

        List<string> prereq = gate.m_PrerequisiteMainTasks;
        int count = (prereq == null) ? 0 : prereq.Count;
        for (int i = 0; i < count; i++)
        {
            string need = prereq[i];
            if (string.IsNullOrEmpty(need)) continue;

            if (!m_State.m_CompletedMainTaskGuids.Contains(need))
                return false;
        }

        return true;
    }

    private bool TryPayAcquireCost(DataAssetTask task, out string reason)
    {
        reason = string.Empty;

        TransferBundle cost = task.m_AcquireCost;
        if (!HasAnyCost(cost))
            return true;

        Dictionary<string, NeedSatisfyInfo> need;
        if (!m_Econ.HasCost(cost, out need))
        {
            // 如果你之后想把 need 展示到 UI，这里就把 need 往上抛或缓存起来
            reason = "Not enough cost.";
            return false;
        }

        bool paid = m_Econ.TryPayCost(cost, out reason);
        if (!paid)
        {
            if (string.IsNullOrEmpty(reason)) reason = "Pay cost failed.";
            return false;
        }

        return true;
    }

    private static bool HasAnyCost(TransferBundle b)
    {
        if (b.m_Currency.m_Credits > 0) return true;
        if (b.m_Currency.m_RareCredits > 0) return true;
        return (b.m_Items != null && b.m_Items.Count > 0);
    }

    //-----------------------------------
    // Offer List Utils
    //-----------------------------------
    private static TaskOfferRecord FindOffer(List<TaskOfferRecord> list, string offerId)
    {
        for (int i = 0; i < list.Count; i++)
        {
            TaskOfferRecord o = list[i];
            if (o != null && string.Equals(o.m_OfferId, offerId, StringComparison.Ordinal))
                return o;
        }
        return null;
    }

    private static bool RemoveOfferOnce(List<TaskOfferRecord> list, string offerId)
    {
        for (int i = 0; i < list.Count; i++)
        {
            TaskOfferRecord o = list[i];
            if (o != null && string.Equals(o.m_OfferId, offerId, StringComparison.Ordinal))
            {
                list.RemoveAt(i);
                return true;
            }
        }
        return false;
    }

    private GlobalTaskDatabase GetDb(TaskType type)
    {
        if (type == TaskType.Contract) return m_ContractDb;
        if (type == TaskType.Intel) return m_IntelDb;
        if (type == TaskType.Explore) return m_ExploreDb;
        return null;
    }

    //-----------------------------------
    // IntRange Roll (inclusive)
    //-----------------------------------
    private static int RollIntRangeInclusive(IntRange r, int seed)
    {
        int min = r.m_Min;
        int max = r.m_Max;
        if (max < min) max = min;

        System.Random rng = new System.Random(seed);
        return rng.Next(min, max + 1);
    }

    //-----------------------------------
    // Seed helpers
    //-----------------------------------
    private static int MixSeed(int a, int b, int c)
    {
        unchecked
        {
            int h = a;
            h = (h * 397) ^ b;
            h = (h * 397) ^ c;
            return h;
        }
    }

    private static int MixSeed(int a, int b)
    {
        unchecked { return (a * 397) ^ b; }
    }

    private static int BuildStableSeed(string s, int day)
    {
        unchecked
        {
            int h = StableHash32(s);
            h = (h * 397) ^ day;
            return h;
        }
    }

    private static int StableHash32(string s)
    {
        if (string.IsNullOrEmpty(s)) return 0;

        unchecked
        {
            const int p = 16777619;
            int hash = (int)2166136261;

            for (int i = 0; i < s.Length; i++)
            {
                hash ^= s[i];
                hash *= p;
            }
            return hash;
        }
    }

    private static string ShortGuid(string guid)
    {
        if (string.IsNullOrEmpty(guid)) return "0";
        if (guid.Length <= 6) return guid;
        return guid.Substring(0, 6);
    }

    private static bool TryPopOffer(List<TaskOfferRecord> list, string offerId, out TaskOfferRecord offer)
    {
        offer = null;

        for (int i = 0; i < list.Count; i++)
        {
            TaskOfferRecord o = list[i];
            if (o != null && string.Equals(o.m_OfferId, offerId, StringComparison.Ordinal))
            {
                offer = o;
                list.RemoveAt(i); // O(n) but lists are tiny :contentReference[oaicite:0]{index=0}
                return true;
            }
        }

        return false;
    }

    public bool TryCompleteCurrentMainlineTask(out string reason, float completeLevel)
    {
        reason = string.Empty;

        DataAssetTask task = GetCurrentMainlineTask();
        if (task == null)
        {
            reason = "No current mainline task.";
            return false;
        }

        if (!IsGateMet(task.m_Gate))
        {
            reason = "Gate not met.";
            return false;
        }

        int seed = MixSeed(m_State.m_SupplySeed, StableHash32(task.AssetGuid), m_State.m_Day);
        CompleteTaskInternal(task, seed, completeLevel);

        // 维持你原有主线推进逻辑（CompletedMainTaskGuids + MainlineIndex++）
        MarkCurrentMainlineCompleted();

        return true;
    }

    //-----------------------------------
    // Complete Pipeline (RewardGradeID + Effects)
    //-----------------------------------
    private void CompleteTaskInternal(DataAssetTask task, int seed, float completeLevel)
    {
        if (task == null) return;

        GiveCompleteReward(task, seed, completeLevel);
        ApplyTaskEffects(task);
    }

    private void ApplyTaskEffects(DataAssetTask task)
    {
        TaskContext ctx = new TaskContext();
        ctx.m_Profile = m_Profile;

        List<TaskEffectBase> effects = task.m_Effects;
        int count = (effects == null) ? 0 : effects.Count;

        for (int i = 0; i < count; i++)
        {
            TaskEffectBase e = effects[i];
            if (e != null) e.Apply(ctx);
        }
    }

    private void GiveCompleteReward(DataAssetTask task, int seed, float completeLevel)
    {
        if(completeLevel > 0)
        {
            DataAssetRewardGroup group = m_RewardGroupDb.GetByGuid(task.m_BonusRewardGroupID);
            if (group == null)
            {
                Debug.LogWarning("[Task] Bonus reward not found. guid=" + task.m_BonusRewardGroupID);
                return;
            }

            System.Random rng = new System.Random(seed);

            // NextDouble 的上界是 exclusive，用它做确定性 t01 很合适:contentReference[oaicite:1]{index=1}
            float tGroup = Mathf.Clamp01(((float)rng.NextDouble() - 0.5f) * 0.2f + completeLevel);
            DataAssetReward reward = group.GetByNormalized01(tGroup);
            if (reward == null)
            {
                Debug.LogWarning("[Task] Bonus reward is null. grade =" + tGroup);
                return;
            }

            ApplyTransferBundleToProfile(reward.m_RewardOverride);
        }

        {
            DataAssetReward reward = m_RewardDb.GetByGuid(task.m_BaseRewardID);
            if (reward == null)
            {
                Debug.LogWarning("[Task] Base reward is null. id =" + task.m_BaseRewardID);
                return;
            }
            ApplyTransferBundleToProfile(reward.m_RewardOverride);
        }

    }

    private void ApplyTransferBundleToProfile(TransferBundle reward)
    {
        if (m_Econ == null)
        {
            Debug.LogWarning("[Task] Economy not ready.");
            return;
        }

        int mailId;
        bool ok = m_Econ.TryGrantReward(reward, true, out mailId); // allowOverflowToMail = true
        if (!ok)
        {
            Debug.LogWarning("[Task] Grant reward failed.");
            return;
        }

        if (mailId >= 0)
        {
            Debug.LogWarning("[Task] Reward overflow -> mailbox. mailId=" + mailId);
        }
    }
    public bool ResolveMainlineRaidResult(bool success, out string reason, float completeLevel)
    {
        reason = string.Empty;

        DataAssetTask task = GetCurrentMainlineTask();
        if (task == null)
        {
            reason = "No current mainline task.";
            return false;
        }

        if (success)
        {
            if (!IsGateMet(task.m_Gate))
            {
                reason = "Gate not met.";
            }
            else
            {
                int seed = MixSeed(m_State.m_SupplySeed, StableHash32(task.AssetGuid), m_State.m_Day);
                CompleteTaskInternal(task, seed, completeLevel);   // reward + effects
                MarkCurrentMainlineCompleted();     // push mainline
            }
        }

        AdvanceDayAfterRaid(); // success/fail 都推进天数
        return true;
    }
    //-----------------------------------
    // 出击结算（合同/情报/探索）
    //-----------------------------------
    public bool ResolveActiveOfferRaidResult(string offerId, bool success, out string reason, float completeLevel)
    {
        reason = string.Empty;
        if (string.IsNullOrEmpty(offerId))
        {
            reason = "offerId is empty.";
            return false;
        }

        // 失败：保留 Active（允许下次再打，直到过期）
        // 成功：从 Active 移除并发奖励
        TaskOfferRecord offer = FindOffer(m_State.m_ContractActive, offerId);
        List<TaskOfferRecord> owner = (offer != null) ? m_State.m_ContractActive : null;

        if (offer == null)
        {
            offer = FindOffer(m_State.m_IntelActive, offerId);
            owner = (offer != null) ? m_State.m_IntelActive : null;
        }

        if (offer == null)
        {
            reason = "Active offer not found.";
            return false;
        }

        if (success)
        {
            // 先拿 task，再 pop（避免 task 不存在但 offer 被删）
            DataAssetTask task = GetTaskData(offer);
            if (task == null)
            {
                reason = "Task not found.";
                AdvanceDayAfterRaid();
                return true;
            }

            TaskOfferRecord popped;
            TryPopOffer(owner, offerId, out popped);

            CompleteTaskInternal(task, offer.m_Seed, completeLevel); // reward + effects
        }

        AdvanceDayAfterRaid();
        return true;
    }
    //-----------------------------------
    // 出击结算探索
    //-----------------------------------
    // Explore：点击时已经从供给列表移除了，所以结算用 offer 参数
    public bool ResolveExploreRaidResult(TaskOfferRecord offer, bool success, out string reason, float completeLevel)
    {
        reason = string.Empty;
        if (offer == null)
        {
            reason = "offer is null.";
            return false;
        }

        if (success)
        {
            DataAssetTask task = GetTaskData(offer);
            if (task == null)
            {
                reason = "Task not found.";
                AdvanceDayAfterRaid();
                return true;
            }

            CompleteTaskInternal(task, offer.m_Seed, completeLevel); // reward + effects
        }

        AdvanceDayAfterRaid();
        return true;
    }
}