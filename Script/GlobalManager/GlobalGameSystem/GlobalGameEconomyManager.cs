//-----------------------------------
// GlobalGameEconomyManager
//-----------------------------------
using System;
using System.Collections.Generic;
using UnityEngine;

public class GlobalGameEconomyManager
{
    public enum FailReason
    {
        None = 0,
        ProfileNotReady,
        NotEnoughCost,
        NoSpaceForItems,
        ApplyFailed
    }
   
    public struct Report
    {
        public bool m_Success;
        public FailReason m_Reason;
        public string m_Message;

        // 溢出邮件 id（没有则 -1）
        public int m_MailId;

        // 可选诊断：缺少哪些（用于 UI 提示）
        public Dictionary<string, NeedSatisfyInfo> m_NeedSatisfy;

        // 可选诊断：溢出到邮箱的物品
        public Dictionary<string, int> m_OverflowItems;
    }

    private PlayerProfileRuntime m_Profile;

    [NonSerialized] private readonly Dictionary<string, int> m_TmpItemDelta = new Dictionary<string, int>(64);
    [NonSerialized] private readonly Dictionary<string, int> m_TmpAddItems = new Dictionary<string, int>(64);
    [NonSerialized] private readonly Dictionary<string, int> m_TmpRemoveAbs = new Dictionary<string, int>(64);
    [NonSerialized] private readonly Dictionary<string, int> m_TmpRemain = new Dictionary<string, int>(64);

    [NonSerialized] private readonly Dictionary<string, NeedSatisfyInfo> m_TmpNeed = new Dictionary<string, NeedSatisfyInfo>(32);
    [NonSerialized] private readonly List<InvSlotTake> m_TmpTakes = new List<InvSlotTake>(32);

    public event Action m_OnCurrencyChanged;

    //-----------------------------------
    // Initialize
    //-----------------------------------
    public void PostLoadProfile()
    {
        m_Profile = GlobalProfileManager.Instance.ActiveProfile;
    }

    //=========================================================
    // Public API (统一入口)
    //=========================================================

    // cost 语义（资产里通常是正数：表示要支付）
    public bool HasCost(TransferBundle cost, out Dictionary<string, NeedSatisfyInfo> need)
    {
        Report rep;
        bool ok = CanApplyDeltaInternal(Negate(cost), true, out rep);
        need = rep.m_NeedSatisfy;
        return ok;
    }

    public bool TryPayCost(TransferBundle cost, out string reason)
    {
        Report rep;
        bool ok = TryApplyDeltaInternal(Negate(cost), true, out rep);
        reason = rep.m_Message;
        return ok;
    }

    // reward 语义（正数：发放）
    public bool TryGrantReward(TransferBundle reward, bool allowOverflowToMail, out int mailId)
    {
        Report rep;
        bool ok = TryApplyDeltaInternal(reward, allowOverflowToMail, out rep);
        mailId = rep.m_MailId;
        return ok;
    }

    // delta 语义（支持负数：+获得 / -扣除）
    public bool TryApplyDelta(TransferBundle delta, bool allowOverflowToMail, out Report report)
    {
        return TryApplyDeltaInternal(delta, allowOverflowToMail, out report);
    }

    // 交易语义：cost/reward 都是“正数语义”，内部会 reward + (-cost)
    public bool TryTransaction(TransferBundle cost, TransferBundle reward, bool allowOverflowToMail, out Report report)
    {
        m_TmpItemDelta.Clear();
        int creditsDelta = 0;
        int rareDelta = 0;

        AccumulateBundle(reward, 1, ref creditsDelta, ref rareDelta, m_TmpItemDelta);
        AccumulateBundle(cost, -1, ref creditsDelta, ref rareDelta, m_TmpItemDelta);

        TransferBundle delta = BuildBundleFromDelta(creditsDelta, rareDelta, m_TmpItemDelta);
        return TryApplyDeltaInternal(delta, allowOverflowToMail, out report);
    }

    //=========================================================
    // Internal: CanApply + Apply
    //=========================================================
    private bool CanApplyDeltaInternal(TransferBundle delta, bool allowOverflowToMail, out Report report)
    {
        report = new Report();
        report.m_Success = false;
        report.m_Reason = FailReason.None;
        report.m_Message = string.Empty;
        report.m_MailId = -1;
        report.m_NeedSatisfy = null;
        report.m_OverflowItems = null;

        if (m_Profile == null)
        {
            report.m_Reason = FailReason.ProfileNotReady;
            report.m_Message = "Profile not ready.";
            return false;
        }

        int creditsDelta = 0;
        int rareDelta = 0;
        m_TmpItemDelta.Clear();

        AccumulateBundle(delta, 1, ref creditsDelta, ref rareDelta, m_TmpItemDelta);
        SplitDelta(m_TmpItemDelta, m_TmpAddItems, m_TmpRemoveAbs);

        // currency check (only when delta is negative)
        if (creditsDelta < 0 && m_Profile.m_Credits < -creditsDelta)
        {
            report.m_Reason = FailReason.NotEnoughCost;
            report.m_Message = "Not enough credits.";
            return false;
        }
        if (rareDelta < 0 && m_Profile.m_RareCredits < -rareDelta)
        {
            report.m_Reason = FailReason.NotEnoughCost;
            report.m_Message = "Not enough rare credits.";
            return false;
        }

        // item check (need removeAbs)
        if (m_TmpRemoveAbs.Count > 0)
        {
            bool okItems = m_Profile.TryBuildTakesForItemGuids(m_TmpRemoveAbs, m_TmpTakes);
            if (!okItems)
            {
                m_TmpNeed.Clear();
                Dictionary<string, NeedSatisfyInfo> need = PlayerProfileRuntime.CalcNeedSatisfy(m_TmpRemoveAbs, m_TmpTakes);
                CopyNeed(need, m_TmpNeed);

                report.m_Reason = FailReason.NotEnoughCost;
                report.m_Message = "Not enough items.";
                report.m_NeedSatisfy = m_TmpNeed;
                return false;
            }
        }

        if (!allowOverflowToMail)
        {
            bool fit = CanFitAfterDelta(m_TmpRemoveAbs, m_TmpAddItems);
            if (!fit)
            {
                report.m_Reason = FailReason.NoSpaceForItems;
                report.m_Message = "No space for items.";
                return false;
            }
        }

        report.m_Success = true;
        return true;
    }

    private bool TryApplyDeltaInternal(TransferBundle delta, bool allowOverflowToMail, out Report report)
    {
        bool can = CanApplyDeltaInternal(delta, allowOverflowToMail, out report);
        if (!can)
        {
            return false;
        }

        int creditsDelta = 0;
        int rareDelta = 0;
        m_TmpItemDelta.Clear();

        AccumulateBundle(delta, 1, ref creditsDelta, ref rareDelta, m_TmpItemDelta);
        SplitDelta(m_TmpItemDelta, m_TmpAddItems, m_TmpRemoveAbs);

        // 1) consume items
        if (m_TmpRemoveAbs.Count > 0)
        {
            bool okConsume = m_Profile.TryConsumeItemBatch(m_TmpRemoveAbs);
            if (!okConsume)
            {
                report.m_Success = false;
                report.m_Reason = FailReason.NotEnoughCost;
                report.m_Message = "Consume items failed (race or strict check).";
                return false;
            }
        }

        // 2) apply currency delta (can be +/-)
        bool currencyChanged = false;
        if (creditsDelta != 0)
        {
            m_Profile.m_Credits += creditsDelta;
            currencyChanged = true;
        }
        if (rareDelta != 0)
        {
            m_Profile.m_RareCredits += rareDelta;
            currencyChanged = true;
        }
        if (currencyChanged)
        {
            m_OnCurrencyChanged?.Invoke();
        }
        // 3) add items (Backpack/Storage only, by your current profile implementation)
        report.m_MailId = -1;

        if (m_TmpAddItems.Count > 0)
        {
            m_TmpRemain.Clear();
            m_Profile.AddItemBatch(m_TmpAddItems, m_TmpRemain);

            if (m_TmpRemain.Count > 0)
            {
                // 关键：只把物品转邮箱；货币已经直接发放
                GlobalGameMailboxManager mailMgr = GlobalGameManager.Instance.m_GlobalGameMailboxManager;
                int id = mailMgr.AddItemMailBatch(m_TmpRemain);
                report.m_MailId = id;

                report.m_OverflowItems = new Dictionary<string, int>(m_TmpRemain.Count);
                CopyDict(m_TmpRemain, report.m_OverflowItems);
            }
        }

        report.m_Success = true;
        report.m_Reason = FailReason.None;
        report.m_Message = string.Empty;
        return true;
    }

    //=========================================================
    // Bundle helpers
    //=========================================================
    private static void AccumulateBundle(
        TransferBundle bundle,
        int sign,
        ref int creditsDelta,
        ref int rareDelta,
        Dictionary<string, int> itemDelta)
    {
        creditsDelta += (bundle.m_Currency.m_Credits * sign);
        rareDelta += (bundle.m_Currency.m_RareCredits * sign);

        List<ItemAmount> items = bundle.m_Items;
        if (items == null || items.Count <= 0) return;

        for (int i = 0; i < items.Count; i++)
        {
            ItemAmount ia = items[i];
            if (string.IsNullOrEmpty(ia.m_ItemGuid)) continue;
            if (ia.m_Amount == 0) continue;

            int d = ia.m_Amount * sign;

            int cur;
            itemDelta.TryGetValue(ia.m_ItemGuid, out cur);
            itemDelta[ia.m_ItemGuid] = cur + d;
        }
    }

    private static void SplitDelta(
        Dictionary<string, int> itemDelta,
        Dictionary<string, int> outAdd,
        Dictionary<string, int> outRemoveAbs)
    {
        outAdd.Clear();
        outRemoveAbs.Clear();

        foreach (KeyValuePair<string, int> kv in itemDelta)
        {
            string guid = kv.Key;
            int v = kv.Value;
            if (string.IsNullOrEmpty(guid) || v == 0) continue;

            if (v > 0) outAdd[guid] = v;
            else outRemoveAbs[guid] = -v;
        }
    }

    private static TransferBundle Negate(TransferBundle b)
    {
        TransferBundle r = new TransferBundle();
        r.m_Currency = new Currency();
        r.m_Currency.m_Credits = -b.m_Currency.m_Credits;
        r.m_Currency.m_RareCredits = -b.m_Currency.m_RareCredits;

        List<ItemAmount> src = b.m_Items;
        if (src != null && src.Count > 0)
        {
            List<ItemAmount> items = new List<ItemAmount>(src.Count);
            for (int i = 0; i < src.Count; i++)
            {
                ItemAmount ia = src[i];
                ia.m_Amount = -ia.m_Amount;
                items.Add(ia);
            }
            r.m_Items = items;
        }
        else
        {
            r.m_Items = null;
        }

        return r;
    }

    private static TransferBundle BuildBundleFromDelta(int creditsDelta, int rareDelta, Dictionary<string, int> itemDelta)
    {
        TransferBundle r = new TransferBundle();
        r.m_Currency = new Currency();
        r.m_Currency.m_Credits = creditsDelta;
        r.m_Currency.m_RareCredits = rareDelta;

        if (itemDelta != null && itemDelta.Count > 0)
        {
            List<ItemAmount> items = new List<ItemAmount>(itemDelta.Count);
            foreach (KeyValuePair<string, int> kv in itemDelta)
            {
                if (kv.Value == 0) continue;
                ItemAmount ia = new ItemAmount();
                ia.m_ItemGuid = kv.Key;
                ia.m_Amount = kv.Value;
                items.Add(ia);
            }
            r.m_Items = items;
        }
        else
        {
            r.m_Items = null;
        }

        return r;
    }
    private static void CopyDict(Dictionary<string, int> src, Dictionary<string, int> dst)
    {
        dst.Clear();
        foreach (KeyValuePair<string, int> kv in src)
        {
            dst[kv.Key] = kv.Value;
        }
    }
    private static void CopyNeed(Dictionary<string, NeedSatisfyInfo> src, Dictionary<string, NeedSatisfyInfo> dst)
    {
        dst.Clear();
        foreach (KeyValuePair<string, NeedSatisfyInfo> kv in src)
        {
            dst[kv.Key] = kv.Value;
        }
    }

    //=========================================================
    // Space simulation (Backpack + Storage only)
    // - simulate removals first, then additions (so cost frees space is counted)
    //=========================================================
    private sealed class SimInv
    {
        public InventoryDataInstance m_Inv;
        public int m_SlotCount;
        public string[] m_Guid;
        public int[] m_Count;
        public int[] m_MaxStack;
        public bool[] m_CanStack;

        public void InitFromInventory(InventoryDataInstance inv)
        {
            m_Inv = inv;
            m_SlotCount = inv.GetSlotCount();

            m_Guid = new string[m_SlotCount];
            m_Count = new int[m_SlotCount];
            m_MaxStack = new int[m_SlotCount];
            m_CanStack = new bool[m_SlotCount];

            for (int i = 0; i < m_SlotCount; i++)
            {
                LootDataInstance it = inv.GetItemAt(i);
                if (it == null) continue;

                DataAssetLoot st = it.GetStaticData();
                if (st == null) continue;

                string guid = st.AssetGuid;
                if (string.IsNullOrEmpty(guid)) continue;

                int maxStack = Mathf.Max(1, st.GetMaxStack());
                bool canStack = (maxStack > 1) && (st.GetMaxDurability() <= 0.0f);

                m_Guid[i] = guid;
                m_Count[i] = Mathf.Max(0, it.GetCount());
                m_MaxStack[i] = maxStack;
                m_CanStack[i] = canStack;
            }
        }

        public bool IsEmpty(int idx)
        {
            return string.IsNullOrEmpty(m_Guid[idx]) || m_Count[idx] <= 0;
        }

        public void ClearSlot(int idx)
        {
            m_Guid[idx] = null;
            m_Count[idx] = 0;
            m_MaxStack[idx] = 1;
            m_CanStack[idx] = false;
        }
    }

    private bool CanFitAfterDelta(
        Dictionary<string, int> removeAbs,
        Dictionary<string, int> add)
    {
        InventoryDataInstance backpack = m_Profile.m_Backpack;
        InventoryDataInstance storage = m_Profile.m_Storage;

        if (backpack == null && storage == null) return false;

        SimInv simBackpack = new SimInv();
        SimInv simStorage = new SimInv();

        if (backpack != null) simBackpack.InitFromInventory(backpack);
        if (storage != null) simStorage.InitFromInventory(storage);

        // 1) simulate removals (consume order: Backpack -> Storage)
        Dictionary<string, int> remainRemove = new Dictionary<string, int>(removeAbs.Count);
        foreach (KeyValuePair<string, int> kv in removeAbs) remainRemove[kv.Key] = kv.Value;

        if (backpack != null) SimulateRemove(simBackpack, remainRemove);
        if (storage != null) SimulateRemove(simStorage, remainRemove);

        foreach (KeyValuePair<string, int> kv in remainRemove)
        {
            if (kv.Value > 0) return false;
        }

        // 2) simulate adds (priority by order)
        Dictionary<string, int> remainAdd = new Dictionary<string, int>(add.Count);
        foreach (KeyValuePair<string, int> kv in add) remainAdd[kv.Key] = kv.Value;

        if (backpack != null) SimulateAdd(simBackpack, remainAdd);
        if (storage != null) SimulateAdd(simStorage, remainAdd);

        foreach (KeyValuePair<string, int> kv in remainAdd)
        {
            if (kv.Value > 0) return false;
        }

        return true;
    }

    private static void SimulateRemove(SimInv sim, Dictionary<string, int> remainRemove)
    {
        int slotCount = sim.m_SlotCount;

        for (int i = 0; i < slotCount; i++)
        {
            if (sim.IsEmpty(i)) continue;

            string guid = sim.m_Guid[i];
            int need;
            if (!remainRemove.TryGetValue(guid, out need)) continue;
            if (need <= 0) continue;

            int have = sim.m_Count[i];
            int take = (have < need) ? have : need;

            sim.m_Count[i] = have - take;
            remainRemove[guid] = need - take;

            if (sim.m_Count[i] <= 0) sim.ClearSlot(i);
        }
    }

    private static void SimulateAdd(SimInv sim, Dictionary<string, int> remainAdd)
    {
        int slotCount = sim.m_SlotCount;

        // Pass 1: stack into existing stacks
        Dictionary<string, int> iter1 = new Dictionary<string, int>(remainAdd);
        foreach (KeyValuePair<string, int> kv in iter1)
        {
            string guid = kv.Key;
            int need = kv.Value;
            if (need <= 0) continue;

            DataAssetLoot st = GlobalStaticDataManager.Instance.m_GlobalLootDatabase.GetByGuid(guid);
            if (st == null) continue;

            int maxStack = Mathf.Max(1, st.GetMaxStack());
            bool canStack = (maxStack > 1) && (st.GetMaxDurability() <= 0.0f);
            if (!canStack) continue;

            for (int i = 0; i < slotCount && need > 0; i++)
            {
                if (sim.IsEmpty(i)) continue;
                if (!sim.m_CanStack[i]) continue;
                if (sim.m_Guid[i] != guid) continue;

                int space = sim.m_MaxStack[i] - sim.m_Count[i];
                if (space <= 0) continue;

                int add = (need < space) ? need : space;
                sim.m_Count[i] += add;
                need -= add;
            }

            remainAdd[guid] = need;
        }

        // Pass 2: create new stacks in empty slots (respect per-slot filter)
        Dictionary<string, int> iter2 = new Dictionary<string, int>(remainAdd);
        foreach (KeyValuePair<string, int> kv in iter2)
        {
            string guid = kv.Key;
            int need = kv.Value;
            if (need <= 0) continue;

            DataAssetLoot st = GlobalStaticDataManager.Instance.m_GlobalLootDatabase.GetByGuid(guid);
            if (st == null) continue;

            int maxStack = Mathf.Max(1, st.GetMaxStack());
            bool canStack = (maxStack > 1) && (st.GetMaxDurability() <= 0.0f);

            while (need > 0)
            {
                int emptyIdx = -1;
                for (int i = 0; i < slotCount; i++)
                {
                    if (!sim.IsEmpty(i)) continue;
                    if (!sim.m_Inv.IsAllowedInSlot(st, i)) continue;

                    emptyIdx = i;
                    break;
                }

                if (emptyIdx < 0) break;

                int put = canStack ? Mathf.Min(need, maxStack) : 1;

                sim.m_Guid[emptyIdx] = guid;
                sim.m_Count[emptyIdx] = put;
                sim.m_MaxStack[emptyIdx] = maxStack;
                sim.m_CanStack[emptyIdx] = canStack;

                need -= put;
            }

            remainAdd[guid] = need;
        }
    }
    //---------------------------------------
    // 交易语义（出售指定实例）
    //---------------------------------------
    public bool TryTransaction(
        List<LootDataInstance> costItems,
        TransferBundle reward,
        bool allowOverflowToMail,
        out Report report)
    {
        return TryTransactionByInstancesInternal(costItems, reward, allowOverflowToMail, out report);
    }
    //=========================================================
    // Internal: Transaction by specific item instances
    //=========================================================
    private bool TryTransactionByInstancesInternal(
        List<LootDataInstance> costItems,
        TransferBundle reward,
        bool allowOverflowToMail,
        out Report report)
    {
        report = new Report();
        report.m_Success = false;
        report.m_Reason = FailReason.None;
        report.m_Message = string.Empty;
        report.m_MailId = -1;
        report.m_NeedSatisfy = null;
        report.m_OverflowItems = null;

        if (m_Profile == null)
        {
            report.m_Reason = FailReason.ProfileNotReady;
            report.m_Message = "Profile not ready.";
            return false;
        }

        // 1) 先校验这些实例当前是否仍然有效，并生成 takes
        m_TmpTakes.Clear();
        bool okBuildTakes = m_Profile.TryBuildTakesForItemInstances(costItems, m_TmpTakes);
        if (!okBuildTakes)
        {
            report.m_Reason = FailReason.NotEnoughCost;
            report.m_Message = "Selected items invalid.";
            return false;
        }

        // 2) 解析 reward（正数语义）
        int creditsDelta = 0;
        int rareDelta = 0;
        m_TmpItemDelta.Clear();
        m_TmpAddItems.Clear();
        m_TmpRemoveAbs.Clear();

        AccumulateBundle(reward, 1, ref creditsDelta, ref rareDelta, m_TmpItemDelta);
        SplitDelta(m_TmpItemDelta, m_TmpAddItems, m_TmpRemain);

        // reward 语义下，不应该出现负 item；即使有，也不在这个出售重载里处理
        if (m_TmpRemain.Count > 0)
        {
            report.m_Reason = FailReason.ApplyFailed;
            report.m_Message = "Reward bundle contains negative item delta.";
            return false;
        }

        // 3) 如果不允许溢出到邮箱，则要模拟：
        //    先移除被卖掉的指定物品，再检查 reward 里的新增物品是否放得下
        if (!allowOverflowToMail)
        {
            BuildRemoveAbsFromTakes(m_TmpTakes, m_TmpRemoveAbs);

            bool fit = CanFitAfterDelta(m_TmpRemoveAbs, m_TmpAddItems);
            if (!fit)
            {
                report.m_Reason = FailReason.NoSpaceForItems;
                report.m_Message = "No space for items.";
                return false;
            }
        }

        // 4) 真正扣除指定实例
        bool okConsume = m_Profile.ConsumeByTakes(m_TmpTakes, true);
        if (!okConsume)
        {
            report.m_Reason = FailReason.NotEnoughCost;
            report.m_Message = "Consume selected items failed.";
            return false;
        }

        // 5) 发放货币奖励
        bool currencyChanged = false;
        if (creditsDelta != 0)
        {
            m_Profile.m_Credits += creditsDelta;
            currencyChanged = true;
        }
        if (rareDelta != 0)
        {
            m_Profile.m_RareCredits += rareDelta;
            currencyChanged = true;
        }
        if (currencyChanged)
        {
            m_OnCurrencyChanged?.Invoke();
        }

        // 6) 发放物品奖励（必要时走邮箱）
        report.m_MailId = -1;

        if (m_TmpAddItems.Count > 0)
        {
            m_TmpRemain.Clear();
            m_Profile.AddItemBatch(m_TmpAddItems, m_TmpRemain);

            if (m_TmpRemain.Count > 0)
            {
                GlobalGameMailboxManager mailMgr = GlobalGameManager.Instance.m_GlobalGameMailboxManager;
                int id = mailMgr.AddItemMailBatch(m_TmpRemain);
                report.m_MailId = id;

                report.m_OverflowItems = new Dictionary<string, int>(m_TmpRemain.Count);
                CopyDict(m_TmpRemain, report.m_OverflowItems);
            }
        }

        report.m_Success = true;
        report.m_Reason = FailReason.None;
        report.m_Message = string.Empty;
        return true;
    }

    private static void BuildRemoveAbsFromTakes(
        List<InvSlotTake> takes,
        Dictionary<string, int> outRemoveAbs)
    {
        outRemoveAbs.Clear();

        if (takes == null || takes.Count <= 0)
        {
            return;
        }

        for (int i = 0; i < takes.Count; i++)
        {
            InvSlotTake take = takes[i];
            if (take.m_TakeCount <= 0)
            {
                continue;
            }

            LootDataInstance item = take.m_ItemRef;
            if (item == null)
            {
                continue;
            }

            DataAssetLoot st = item.GetStaticData();
            if (st == null)
            {
                continue;
            }

            string guid = st.AssetGuid;
            if (string.IsNullOrEmpty(guid))
            {
                continue;
            }

            int cur;
            outRemoveAbs.TryGetValue(guid, out cur);
            outRemoveAbs[guid] = cur + take.m_TakeCount;
        }
    }
    public int GetCredits()
    {
        if (m_Profile == null)
            return 0;

        return m_Profile.m_Credits;
    }

    public int GetRareCredits()
    {
        if (m_Profile == null)
            return 0;

        return m_Profile.m_RareCredits;
    }

    public Currency GetCurrentCurrency()
    {
        Currency c = new Currency();

        if (m_Profile == null)
            return c;

        c.m_Credits = m_Profile.m_Credits;
        c.m_RareCredits = m_Profile.m_RareCredits;
        return c;
    }
    // 当前“可支付范围”内某种道具的总数量
    // 范围与 TryBuildTakesForItemGuids 保持一致：
    // Backpack + SecureBackpack + Storage + Mech + Train + Turrets
    public int GetOwnedItemCount(string itemGuid)
    {
        if (m_Profile == null)
            return 0;
        if (string.IsNullOrEmpty(itemGuid))
            return 0;

        int total = 0;

        CountItemInInventory(m_Profile.m_Backpack, itemGuid, ref total);
        CountItemInInventory(m_Profile.m_SecureBackpack, itemGuid, ref total);
        CountItemInInventory(m_Profile.m_Storage, itemGuid, ref total);
        CountItemInInventory(m_Profile.m_Mech, itemGuid, ref total);
        CountItemInInventory(m_Profile.m_Train, itemGuid, ref total);
        CountItemInInventory(m_Profile.m_Turrets, itemGuid, ref total);

        return total;
    }

    // 批量统计若干 guid 的当前拥有数量
    public void GetOwnedItemCounts(List<string> itemGuids, Dictionary<string, int> outCounts)
    {
        if (outCounts == null)
            return;

        outCounts.Clear();

        if (m_Profile == null || itemGuids == null || itemGuids.Count <= 0)
            return;

        for (int i = 0; i < itemGuids.Count; i++)
        {
            string guid = itemGuids[i];
            if (string.IsNullOrEmpty(guid))
                continue;

            if (!outCounts.ContainsKey(guid))
                outCounts.Add(guid, 0);
        }

        if (outCounts.Count <= 0)
            return;

        CountItemsInInventory(m_Profile.m_Backpack, outCounts);
        CountItemsInInventory(m_Profile.m_SecureBackpack, outCounts);
        CountItemsInInventory(m_Profile.m_Storage, outCounts);
        CountItemsInInventory(m_Profile.m_Mech, outCounts);
        CountItemsInInventory(m_Profile.m_Train, outCounts);
        CountItemsInInventory(m_Profile.m_Turrets, outCounts);
    }

    // 直接按 TransferBundle 里要求的物品来统计当前拥有数量
    // key = itemGuid
    // value = 当前拥有数量
    public void GetOwnedItemCounts(TransferBundle bundle, Dictionary<string, int> outCounts)
    {
        if (outCounts == null)
            return;

        outCounts.Clear();

        if (m_Profile == null)
            return;

        List<ItemAmount> items = bundle.m_Items;
        if (items == null || items.Count <= 0)
            return;

        for (int i = 0; i < items.Count; i++)
        {
            string guid = items[i].m_ItemGuid;
            if (string.IsNullOrEmpty(guid))
                continue;

            if (!outCounts.ContainsKey(guid))
                outCounts.Add(guid, 0);
        }

        if (outCounts.Count <= 0)
            return;

        CountItemsInInventory(m_Profile.m_Backpack, outCounts);
        CountItemsInInventory(m_Profile.m_SecureBackpack, outCounts);
        CountItemsInInventory(m_Profile.m_Storage, outCounts);
        CountItemsInInventory(m_Profile.m_Mech, outCounts);
        CountItemsInInventory(m_Profile.m_Train, outCounts);
        CountItemsInInventory(m_Profile.m_Turrets, outCounts);
    }
    private static void CountItemInInventory(
       InventoryDataInstance inv,
       string itemGuid,
       ref int total)
    {
        if (inv == null)
            return;
        if (string.IsNullOrEmpty(itemGuid))
            return;

        int slotCount = inv.GetSlotCount();
        for (int i = 0; i < slotCount; i++)
        {
            LootDataInstance item = inv.GetItemAt(i);
            if (item == null)
                continue;

            DataAssetLoot st = item.GetStaticData();
            if (st == null)
                continue;

            if (st.AssetGuid != itemGuid)
                continue;

            int count = item.GetCount();
            if (count > 0)
                total += count;
        }
    }

    private static void CountItemsInInventory(
        InventoryDataInstance inv,
        Dictionary<string, int> outCounts)
    {
        if (inv == null || outCounts == null || outCounts.Count <= 0)
            return;

        int slotCount = inv.GetSlotCount();
        for (int i = 0; i < slotCount; i++)
        {
            LootDataInstance item = inv.GetItemAt(i);
            if (item == null)
                continue;

            DataAssetLoot st = item.GetStaticData();
            if (st == null)
                continue;

            string guid = st.AssetGuid;
            if (string.IsNullOrEmpty(guid))
                continue;

            int cur;
            if (!outCounts.TryGetValue(guid, out cur))
                continue;

            int count = item.GetCount();
            if (count <= 0)
                continue;

            outCounts[guid] = cur + count;
        }
    }
}