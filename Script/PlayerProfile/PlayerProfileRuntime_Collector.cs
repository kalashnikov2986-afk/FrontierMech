using System;
using System.Collections.Generic;

// -----------------------------
// PlayerProfileRuntime
// -----------------------------
public partial class PlayerProfileRuntime
{
    //-----------------------------------
    // Batch add policy (inventory order)
    //-----------------------------------
    [NonSerialized] private readonly List<InventoryDataInstance> m_TmpInvs = new List<InventoryDataInstance>(8);
    [NonSerialized] private readonly List<InvSlotTake> m_TmpTakes = new List<InvSlotTake>(32);

    //-----------------------------------
    // 你可以按需求调整优先级顺序
    //-----------------------------------
    private void CollectAllInventories(List<InventoryDataInstance> outList)
    {
        outList.Clear();

        if (m_Backpack != null) outList.Add(m_Backpack);
        if (m_SecureBackpack != null) outList.Add(m_SecureBackpack);
        if (m_Storage != null) outList.Add(m_Storage);
        if (m_Mech != null) outList.Add(m_Mech);
        if (m_Train != null) outList.Add(m_Train);
        if (m_Turrets != null) outList.Add(m_Turrets);

    }

    //-----------------------------------
    // 方法A：按 StaticGuid->需求数量，遍历所有背包尽量找足
    //
    // 输入：
    // needByGuid：key=LootDataStatic.Guid，value=需要数量
    // 输出：
    // outTakes：会填入“从哪些槽位拿多少”
    // 返回值：
    // true=全部找齐；false=没找齐（但 outTakes 会尽量多给）
    //-----------------------------------
    public bool TryBuildTakesForItemGuids(
        Dictionary<string, int> needByGuid,
        List<InvSlotTake> outTakes)
    {
        outTakes.Clear();

        if (needByGuid == null || needByGuid.Count <= 0)
        {
            return true;
        }

        // 拷贝一份 remain，避免修改外部字典
        Dictionary<string, int> remain = new Dictionary<string, int>(needByGuid.Count);
        foreach (KeyValuePair<string, int> kv in needByGuid)
        {
            if (string.IsNullOrEmpty(kv.Key))
                continue;
            if (kv.Value <= 0)
                continue;
            remain[kv.Key] = kv.Value;
        }

        if (remain.Count <= 0)
        {
            return true;
        }

        List<InventoryDataInstance> invs = new List<InventoryDataInstance>(8);
        CollectAllInventories(invs);

        for (int invIdx = 0; invIdx < invs.Count; invIdx++)
        {
            InventoryDataInstance inv = invs[invIdx];
            if (inv == null)
                continue;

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

                int need;
                if (!remain.TryGetValue(guid, out need))
                    continue;

                if (need <= 0)
                    continue;

                int have = item.GetCount();
                if (have <= 0)
                    continue;

                int take = have < need ? have : need;

                InvSlotTake t = new InvSlotTake();
                t.m_Inv = inv;
                t.m_SlotIndex = i;
                t.m_TakeCount = take;
                t.m_ItemRef = item; // 可选校验：不需要可删
                outTakes.Add(t);

                remain[guid] = need - take;

                if (IsAllSatisfied(remain))
                {
                    return true;
                }
            }
        }

        return false;
    }

    //-----------------------------------
    // 方法B：按 takes 在对应槽位消耗数量（到0自动移除）
    // strictCheck=true 时：槽位里必须仍是同一个 item 引用
    //-----------------------------------
    public bool ConsumeByTakes(
        List<InvSlotTake> takes,
        bool strictCheck)
    {
        if (takes == null || takes.Count <= 0)
        {
            return true;
        }

        for (int i = 0; i < takes.Count; i++)
        {
            InvSlotTake t = takes[i];

            if (t.m_Inv == null)
                return false;
            if (t.m_TakeCount <= 0)
                continue;

            LootDataInstance cur = t.m_Inv.GetItemAt(t.m_SlotIndex);
            if (cur == null)
                return false;

            if (strictCheck)
            {
                if (t.m_ItemRef != cur)
                    return false;
            }

            bool ok = t.m_Inv.ConsumeFromSlot(t.m_SlotIndex, t.m_TakeCount);
            if (!ok)
                return false;
        }

        return true;
    }
    private bool IsAllSatisfied(Dictionary<string, int> remain)
    {
        foreach (KeyValuePair<string, int> kv in remain)
        {
            if (kv.Value > 0)
                return false;
        }
        return true;
    }

    //-----------------------------------
    // 比较 needByGuid 和 outTakes
    // 返回：每个 Guid 的满足情况（have / need）
    //-----------------------------------
    public static Dictionary<string, NeedSatisfyInfo> CalcNeedSatisfy(
        Dictionary<string, int> needByGuid,
        List<InvSlotTake> outTakes)
    {
        Dictionary<string, NeedSatisfyInfo> result =
            new Dictionary<string, NeedSatisfyInfo>();

        if (needByGuid == null || needByGuid.Count <= 0)
        {
            return result;
        }

        // 1) 汇总 outTakes -> foundByGuid
        Dictionary<string, int> foundByGuid = new Dictionary<string, int>();

        if (outTakes != null)
        {
            for (int i = 0; i < outTakes.Count; i++)
            {
                InvSlotTake t = outTakes[i];
                if (t.m_ItemRef == null)
                    continue;

                DataAssetLoot st = t.m_ItemRef.GetStaticData();
                if (st == null)
                    continue;

                string guid = st.AssetGuid;
                if (string.IsNullOrEmpty(guid))
                    continue;

                int cur;
                foundByGuid.TryGetValue(guid, out cur);
                foundByGuid[guid] = cur + t.m_TakeCount;
            }
        }

        // 2) 对照 needByGuid
        foreach (KeyValuePair<string, int> kv in needByGuid)
        {
            string guid = kv.Key;
            int need = kv.Value;

            if (string.IsNullOrEmpty(guid) || need <= 0)
                continue;

            int found;
            foundByGuid.TryGetValue(guid, out found);

            NeedSatisfyInfo info;
            info.m_Need = need;
            info.m_Have = found < need ? found : need; // clamp

            result[guid] = info;
        }

        return result;
    }
    //-----------------------------------
    // 2) Consume batch (扣除一批道具)
    // - 原子语义：找不齐不扣；找齐才 ConsumeByTakes
    //-----------------------------------
    public bool TryConsumeItemBatch(Dictionary<string, int> needByGuid, bool strictCheck)
    {
        bool allFound = TryBuildTakesForItemGuids(needByGuid, m_TmpTakes);
        if (!allFound)
            return false;

        // strictCheck=true 时：槽位仍需是当时那一件（你原来设计就很靠谱）
        return ConsumeByTakes(m_TmpTakes, strictCheck);
    }

    public bool TryConsumeItemBatch(Dictionary<string, int> needByGuid)
    {
        return TryConsumeItemBatch(needByGuid, true);
    }

    //-----------------------------------
    // 3) Add batch (加入一批道具)
    // - 返回实际加入总数量（按“Count”计）
    // - outRemain：没放进去的数量（调用方可选择：发邮箱/丢地上/改放另一个容器）
    //-----------------------------------
    public int AddItemBatch(
        Dictionary<string, int> addByGuid,
        Dictionary<string, int> outRemain)
    {
        if (outRemain != null)
            outRemain.Clear();

        if (addByGuid == null || addByGuid.Count <= 0)
            return 0;

        CollectAllInventoriesForAdd(m_TmpInvs);

        int totalAdded = 0;

        foreach (KeyValuePair<string, int> kv in addByGuid)
        {
            string guid = kv.Key;
            int want = kv.Value;

            if (string.IsNullOrEmpty(guid) || want <= 0)
                continue;

            DataAssetLoot st = GlobalStaticDataManager.Instance.m_GlobalLootDatabase.GetByGuid(guid);
            if (st == null)
            {
                // 未找到静态表：全部算剩余
                if (outRemain != null)
                {
                    outRemain[guid] = want;
                }
                continue;
            }

            int maxStack = st.GetMaxStack();
            if (maxStack <= 0) maxStack = 1;

            // 你的规则：有耐久的物品不可堆叠（CanBeStackedInWith 里也这么写）
            bool canStack = (maxStack > 1) && (st.GetMaxDurability() <= 0.0f);

            float fullDurability = (st.GetMaxDurability() > 0.0f) ? st.GetMaxDurability() : 0.0f;

            while (want > 0)
            {
                int make = canStack ? (want < maxStack ? want : maxStack) : 1;

                LootDataInstance inst = new LootDataInstance(st, make, fullDurability, true);

                int moved = AutoPlaceAcrossInventories(inst, m_TmpInvs);
                totalAdded += moved;
                want -= moved;

                // 这次连 1 个都放不进去，说明没空间/过滤不允许了：直接停止该 guid
                if (moved <= 0)
                    break;

                // moved < make：可能只堆进了一部分但没空位开新堆，也可以停止
                if (moved < make)
                    break;
            }

            if (want > 0 && outRemain != null)
            {
                int cur;
                outRemain.TryGetValue(guid, out cur); // TryGetValue 是更推荐的访问方式:contentReference[oaicite:2]{index=2}
                outRemain[guid] = cur + want;
            }
        }

        return totalAdded;
    }

    //-----------------------------------
    // helper: add order
    //-----------------------------------
    private void CollectAllInventoriesForAdd(List<InventoryDataInstance> outList)
    {
        outList.Clear();

        if (m_Backpack != null) outList.Add(m_Backpack);
        if (m_Storage != null) outList.Add(m_Storage);
    }

    //-----------------------------------
    // helper: try place across inventories
    // - 允许“先在 A 堆叠一部分，剩余再去 B 找空位”
    //-----------------------------------
    private int AutoPlaceAcrossInventories(LootDataInstance item, List<InventoryDataInstance> invs)
    {
        if (item == null || invs == null || invs.Count <= 0)
            return 0;

        int movedTotal = 0;

        // 注意：一旦 item 被某个 inv 开新堆放入（PlaceInInventory），就不要再继续移动它了
        for (int i = 0; i < invs.Count; i++)
        {
            if (item.GetCount() <= 0)
                break;

            if (item.GetInventoryDataInstance() != null)
                break;

            InventoryDataInstance inv = invs[i];
            if (inv == null)
                continue;

            int moved = inv.AutoPlace(item);
            if (moved > 0)
            {
                movedTotal += moved;
            }
        }

        return movedTotal;
    }


    //-----------------------------------
    // 指定实例批量扣除
    //-----------------------------------
    public bool TryBuildTakesForItemInstances(
        List<LootDataInstance> items,
        List<InvSlotTake> outTakes)
    {
        outTakes.Clear();

        if (items == null || items.Count <= 0)
        {
            return true;
        }

        HashSet<LootDataInstance> visited = new HashSet<LootDataInstance>();

        for (int i = 0; i < items.Count; i++)
        {
            LootDataInstance item = items[i];
            if (item == null)
            {
                return false;
            }

            // 同一个实例重复传入时，只处理一次
            if (!visited.Add(item))
            {
                continue;
            }

            InventoryDataInstance inv = item.GetInventoryDataInstance();
            if (inv == null)
            {
                return false;
            }

            int slotIndex = item.GetSlotIndex();
            if (slotIndex < 0 || slotIndex >= inv.GetSlotCount())
            {
                return false;
            }

            LootDataInstance cur = inv.GetItemAt(slotIndex);
            if (cur != item)
            {
                return false;
            }

            int count = item.GetCount();
            if (count <= 0)
            {
                return false;
            }

            InvSlotTake take = new InvSlotTake();
            take.m_Inv = inv;
            take.m_SlotIndex = slotIndex;
            take.m_TakeCount = count;
            take.m_ItemRef = item;
            outTakes.Add(take);
        }

        return true;
    }

    public bool TryConsumeItemInstances(List<LootDataInstance> items, bool strictCheck)
    {
        bool ok = TryBuildTakesForItemInstances(items, m_TmpTakes);
        if (!ok)
        {
            return false;
        }

        return ConsumeByTakes(m_TmpTakes, strictCheck);
    }

    public bool TryConsumeItemInstances(List<LootDataInstance> items)
    {
        return TryConsumeItemInstances(items, true);
    }
}
//-----------------------------------
// 过程数据：一次“从某个容器的某个槽位取多少”
//-----------------------------------
public struct InvSlotTake
{
    public InventoryDataInstance m_Inv;
    public int m_SlotIndex;
    public int m_TakeCount;

    // 可选：用于严格校验“槽位里还是不是当时那件物品”
    public LootDataInstance m_ItemRef;
}
//-----------------------------------
// 统计结果：某个物品已满足 / 需求
//-----------------------------------
public struct NeedSatisfyInfo
{
    public int m_Have;
    public int m_Need;
}