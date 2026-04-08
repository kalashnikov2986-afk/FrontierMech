using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class InventoryDataInstance
{
    // 标识 & 静态引用
    private string m_InstanceGuid;                   // 容器实例ID（存档/识别用）
    private DataAssetInventory m_StaticData;
    // 槽位表（稀疏：长度=容量，空= null）
    private List<LootDataInstance> m_Slots = new List<LootDataInstance>();
    // 世界属性
    
    private bool m_HasWorldPlacement = false;
    private Vector3 m_WorldPosition;
    private Vector3 m_WorldEulerAngles;
    // 状态：如锁定/已搜过等
    private bool m_IsLocked = false;
    private bool m_IsSearched = false;

    private int m_ExtraSlotCount = 0;       // 从升级/扩展获得
    private float m_ExtraWeightLimit = 0f;  // 从升级／增益获得
    
    public InventoryDataInstance() { EnsureGuid(); }
    public InventoryDataInstance(string guid) { m_InstanceGuid = guid; }
    public string GetInstanceGuid() { return m_InstanceGuid; }
    public void EnsureGuid() { if (string.IsNullOrEmpty(m_InstanceGuid)) m_InstanceGuid = Guid.NewGuid().ToString("N"); }
    public DataAssetInventory GetStaticData() { return m_StaticData; }
    public void SetStaticData(DataAssetInventory staticData) 
    { 
        m_StaticData = staticData;
        EnsureSlotCapacity();
    }

    //-------------------------------------------
    //槽位
    //-------------------------------------------
    // 获取实际容量／负重上限
    public float GetWeightLimit()
    {
        return m_StaticData.GetBaseWeightLimit() + m_ExtraWeightLimit;
    }
    public void EnsureSlotCapacity()
    {
        int cap = GetSlotCount();
        if (cap < 0) cap = 0;

        while (m_Slots.Count < cap)
            m_Slots.Add(null);
    }
    public int GetSlotCount() 
    { 
        return m_StaticData.GetBaseSlotCount() + m_ExtraSlotCount; 
    }
    public LootDataInstance GetItemAt(int index)
    {
        if (index < 0 || index >= GetSlotCount()) return null;
        return m_Slots[index];
    }
    public int GetExtraSlotCount() { return m_ExtraSlotCount; }
    public float GetExtraWeightLimit() { return m_ExtraWeightLimit; }

    public void SetExtraSlotCount(int extra) 
    {
        m_ExtraSlotCount = extra;
        EnsureSlotCapacity(); // 只扩不缩
    }
    public void SetExtraWeightLimit(float extra) { m_ExtraWeightLimit = extra; }

    //--------------------------------------------------------
    // Placement
    //--------------------------------------------------------
    public void SetWorldPlacement(Vector3 pos, Vector3 euler)
    {
        m_HasWorldPlacement = true;
        m_WorldPosition = pos;
        m_WorldEulerAngles = euler;
    }

    public bool HasWorldPlacement() { return m_HasWorldPlacement; }
    public Vector3 GetWorldPosition() { return m_WorldPosition; }
    public Vector3 GetWorldEulerAngles() { return m_WorldEulerAngles; }

    // State
    public bool IsLocked() { return m_IsLocked; }
    public void SetLocked(bool locked) { m_IsLocked = locked; }
    public bool IsSearched() { return m_IsSearched; }
    public void SetSearched(bool searched) { m_IsSearched = searched; }

    //-----------------------------------
    // 外部：玩家手动放入到指定格，返回值为实际放入数量
    // 规则：
    // 1) 目标空：
    // 2) 可堆叠（相同类型物品）尽量填满目标堆，剩余继续放入源格；
    // 3) 不可堆叠/不同物品：交换。
    //-----------------------------------
    public int MannualPlace(LootDataInstance srcItem, int dstIndex)
    {
        if (srcItem == null) return 0;
        InventoryDataInstance srcInv = srcItem.GetInventoryDataInstance();
        int srcIndex = srcItem.GetSlotIndex();
        if (dstIndex < 0 || dstIndex >= GetSlotCount()) return 0;
        if (srcInv == this && srcIndex == dstIndex) return 0;

        if (!IsAllowedInSlot(srcItem, dstIndex)) return 0;

        LootDataInstance dstItem = m_Slots[dstIndex];
        // ============ 1) 目标空：直接移动 ============
        if (dstItem == null)
        {

            // 整堆移动
            int moveCount = srcItem.GetCount();
            SetSlot(dstIndex, srcItem);
            srcInv?.SetSlot(srcIndex, null);
            return moveCount;
        }
        // ============ 2) 不可堆叠/不同物品：交换 ============
        if (!dstItem.CanBeStackedInWith(srcItem))
        {
            // 源背包也要允许接收 dstItem
            if (srcInv != null)
            {
                int srcSlotForDstItem = srcIndex;
                if (!srcInv.IsAllowedInSlot(dstItem, srcSlotForDstItem))
                    return 0;
            }
            SetSlot(dstIndex, srcItem);
            srcInv?.SetSlot(srcIndex, dstItem);
            return srcItem.GetCount();
        }
        // ============ 3) 可堆叠：先尽量堆 ============
        else
        {
            int moved = srcItem.StackInto(dstItem, srcItem.GetCount());
            if (moved > 0 && srcItem.GetCount() <= 0)
                srcInv?.SetSlot(srcIndex, null);
            return moved;
        }
    }

    //-----------------------------------
    // 外部：自动放入 返回值为实际放入数量
    // 规则：先可堆叠，再占空格开新堆；若最终无法全部放入 → 整体失败且不改动
    //-----------------------------------
    public int AutoPlace(LootDataInstance srcItem)
    {
        if (srcItem == null)
            return 0;

        InventoryDataInstance srcInv = srcItem.GetInventoryDataInstance();
        int srcIndex = srcItem.GetSlotIndex();

        int total = srcItem.GetCount();
        if (total <= 0)
            return 0;

        DataAssetLoot st = srcItem.GetStaticData();
        int maxStack = (st != null) ? st.GetMaxStack() : 1;

        // 1) 先堆叠进已有堆（注意方向：srcItem -> cur）
        if (maxStack > 1)
        {
            int slotCount = GetSlotCount();
            for (int i = 0; i < slotCount; i++)
            {
                LootDataInstance cur = m_Slots[i];
                if (cur == null)
                    continue;

                if (!cur.CanBeStackedInWith(srcItem))
                    continue;

                int moved = srcItem.StackInto(cur, srcItem.GetCount());
                if (moved <= 0)
                    continue;

                if (srcItem.GetCount() <= 0)
                {
                    if (srcInv != null && srcIndex >= 0 && srcIndex < srcInv.GetSlotCount())
                    {
                        srcInv.RawSet(srcIndex, null);
                    }
                    return total;
                }
            }
        }

        // 2) 剩余：找空格开新堆
        if (srcItem.GetCount() > 0)
        {
            int dstIndex = FindFirstAllowedFreeSlot(srcItem);
            if (dstIndex != -1)
            {
                SetSlot(dstIndex, srcItem);

                if (srcInv != null && srcIndex >= 0 && srcIndex < srcInv.GetSlotCount())
                {
                    srcInv.RawSet(srcIndex, null);
                }
                return total;
            }

            // 没空格，只完成了前面的堆叠
            return total - srcItem.GetCount();
        }

        // 兜底
        if (srcInv != null && srcIndex >= 0 && srcIndex < srcInv.GetSlotCount())
        {
            srcInv.RawSet(srcIndex, null);
        }
        return total;
    }

    //-----------------------------------
    // 外部：移出（整堆）
    //-----------------------------------
    public LootDataInstance TakeOut(int index)
    {
        if (index < 0 || index >= GetSlotCount()) return null;
        LootDataInstance item = m_Slots[index];
        SetSlot(index, null);
        return item;
    }
    //-----------------------------------
    // 外部：消耗数量（到 0 自动移除）
    //-----------------------------------
    public bool ConsumeFromSlot(int index, int amount)
    {
        if (index < 0 || index >= GetSlotCount()) return false;
        LootDataInstance item = m_Slots[index];
        if (item == null) return false;

        bool ok = item.TryConsume(amount);
        if (!ok) return false;

        if (item.GetCount() <= 0)
            SetSlot(index, null);

        return true;
    }
    // 新增：按格子检查
    public bool IsAllowedInSlot(LootDataInstance item, int slotIndex)
    {
        if (item == null || item.GetStaticData() == null || m_StaticData == null)
            return false;

        DataAssetLoot itemStatic = item.GetStaticData();
        return m_StaticData.IsItemAllowedInSlot(itemStatic, slotIndex);
    }
    public bool IsAllowedInSlot(DataAssetLoot itemStatic, int slotIndex)
    {
        if (itemStatic == null || m_StaticData == null)
            return false;
        return m_StaticData.IsItemAllowedInSlot(itemStatic, slotIndex);
    }
    private void SetSlot(int index, LootDataInstance item)
    {
        m_Slots[index] = item;
        if (item != null) 
            item.PlaceInInventory(this, index);
    }
    public void RawSet(int index, LootDataInstance item)
    {
        SetSlot(index, item);
    }
    public string PrintDebugInfo()
    {
        StringBuilder sb = new StringBuilder(512);

        // 容器本体
        string guid = string.IsNullOrEmpty(m_InstanceGuid) ? "<no-guid>" : m_InstanceGuid;
        string staticId = (m_StaticData != null ? m_StaticData.name : "<null-static>");
        int slotCount = GetSlotCount();

        // 统计空位
        int free = 0;
        for (int i = 0; i < slotCount; i++)
            if (m_Slots[i] == null) free++;

        // 世界放置
        string worldInfo = m_HasWorldPlacement
            ? $"pos={m_WorldPosition}, rotEuler={m_WorldEulerAngles}"
            : "none";

        sb.Append("[InventoryDataInstance]");
        sb.Append(" guid=").Append(guid);
        sb.Append(" static=").Append(staticId);
        sb.Append(" slots=").Append(slotCount - free).Append("/").Append(slotCount);
        sb.Append(" locked=").Append(m_IsLocked ? "Y" : "N");
        sb.Append(" searched=").Append(m_IsSearched ? "Y" : "N");
        sb.Append(" world=(").Append(worldInfo).Append(')');
        // 槽位明细（简明单行）
        sb.Append(" | items=[");
        for (int i = 0; i < slotCount; i++)
        {
            if (i > 0) sb.Append(", ");

            LootDataInstance it = m_Slots[i];
            if (it == null)
            {
                sb.Append('#').Append(i).Append(":<empty>");
                continue;
            }

            // 物品信息（尽量不假设所有 getter 都存在，逐个判空）
            string itemGuid = it.GetInstanceGuid() != null ? it.GetInstanceGuid() : "<no-guid>";
            var itStat = it.GetStaticData();
            string itemName = itStat != null ? (string.IsNullOrEmpty(itStat.name) ? "<no-name>" : itStat.name) : "<null-static>";
            int count = it.GetCount();
            float dura = it.GetDurability();
            int slotIdx = it.GetSlotIndex();

            // 归属容器（若物品维护运行时容器引用）
            string ownerInv = "<unknown>";
            var inv = it.GetInventoryDataInstance();
            ownerInv = inv != null ? inv.GetInstanceGuid() : "<null>";

            sb.Append('#').Append(i).Append(":");
            sb.Append(itemName).Append('(').Append(itemGuid).Append(')');
            sb.Append(" x").Append(count);
            sb.Append(" dura=").Append(dura);
            sb.Append(" owner=").Append(ownerInv);
            sb.Append(" slot=").Append(slotIdx);
        }
        sb.Append(']');

        return sb.ToString();
    }
    // 找第一个允许放 item 的空 slot
    private int FindFirstAllowedFreeSlot(LootDataInstance item)
    {
        if (item == null || item.GetStaticData() == null || m_StaticData == null)
            return -1;

        for (int i = 0; i < GetSlotCount(); i++)
        {
            // 必须是空格
            if (m_Slots[i] != null)
                continue;

            // 类型规则
            if (!IsAllowedInSlot(item, i))
                continue;

            return i;
        }
        return -1;
    }

    //-----------------------------------
    // 拆分指定格子的堆叠，并尝试放入本容器其他空格
    // 返回新堆的 LootDataInstance，失败则返回 null
    //-----------------------------------
    public LootDataInstance SplitStackAt(int index)
    {
        if (index < 0 || index >= GetSlotCount())
        {
            return null;
        }

        LootDataInstance src = m_Slots[index];
        if (src == null)
        {
            return null;
        }

        DataAssetLoot stat = src.GetStaticData();
        if (stat == null)
        {
            return null;
        }

        if (stat.GetMaxStack() <= 1)
        {
            return null;
        }

        if (src.GetCount() <= 1)
        {
            return null;
        }

        int splitCount = src.GetCount() / 2;
        if (splitCount <= 0)
        {
            return null;
        }

        // 生成新堆
        LootDataInstance newStack = src.Split(splitCount, true);
        if (newStack == null)
        {
            return null;
        }

        // 寻找第一个允许的空格
        int freeIndex = FindFirstAllowedFreeSlot(newStack);
        if (freeIndex >= 0)
        {
            SetSlot(freeIndex, newStack);
            return newStack;
        }

        // 没有可用空格，回滚
        src.SetCount(src.GetCount() + splitCount);
        return null;
    }


    //-----------------------------------
    // 战利品生成：根据 LootBoxTemplate 填充本容器
    //-----------------------------------
    public int GenerateLootFromTemplate(
        DataAssetLootBoxTemplate lootBoxTemplate,
        System.Random random)
    {
        if (lootBoxTemplate == null)
        {
            Debug.LogWarning("[InventoryDataInstance] GenerateLootFromTemplate lootBoxTemplate 为 null。");
            return 0;
        }

        if (random == null)
        {
            Debug.LogWarning("[InventoryDataInstance] GenerateLootFromTemplate random 为 null。");
            return 0;
        }

        LootBoxGenerateResult result = LootBoxGenerator.GenerateAndFill(
            lootBoxTemplate,
            this,
            random);

        if (!result.m_Success)
        {
            Debug.LogWarning("[InventoryDataInstance] GenerateLootFromTemplate 失败: " + result.m_ErrorMessage);
            return 0;
        }

        return result.m_TotalGeneratedEntryCount;
    }

    //-----------------------------------
    // 使用 seed 生成
    //-----------------------------------
    public int GenerateLootFromTemplateWithSeed(
        DataAssetLootBoxTemplate lootBoxTemplate,
        int seed)
    {
        System.Random random = new System.Random(seed);
        return GenerateLootFromTemplate(lootBoxTemplate, random);
    }

    //-----------------------------------
    // 通过 Template Guid 查模板并生成
    //-----------------------------------
    public int GenerateLootUsingTemplateGuid(
        string lootBoxTemplateGuid,
        System.Random random)
    {
        DataAssetLootBoxTemplate template =
            GlobalStaticDataManager.Instance.m_GlobalLootBoxTemplateDatabase.GetByGuid(lootBoxTemplateGuid);

        if (template == null)
        {
            Debug.LogWarning("[InventoryDataInstance] LootBoxTemplate 未找到，Guid=" + lootBoxTemplateGuid);
            return 0;
        }

        return GenerateLootFromTemplate(template, random);
    }

    //-----------------------------------
    // 通过 Template Guid + seed 查模板并生成
    //-----------------------------------
    public int GenerateLootUsingTemplateGuidWithSeed(
        string lootBoxTemplateGuid,
        int seed)
    {
        System.Random random = new System.Random(seed);
        return GenerateLootUsingTemplateGuid(lootBoxTemplateGuid, random);
    }
  
    //-----------------------------------
    // 内部：按权重 roll 一条 LootEntry
    //-----------------------------------
    private DataAssetLootGroup.LootEntry RollOneLootEntry(
        DataAssetLootGroup lootTable,
        System.Random random)
    {
        if (lootTable == null || random == null)
        {
            return null;
        }

        List<DataAssetLootGroup.LootEntry> entries = lootTable.GetEntries();
        if (entries == null || entries.Count == 0)
        {
            return null;
        }

        float totalWeight = 0.0f;

        for (int i = 0; i < entries.Count; i++)
        {
            DataAssetLootGroup.LootEntry entry = entries[i];
            if (entry == null)
            {
                continue;
            }

            if (entry.m_ItemStatic == null)
            {
                continue;
            }

            if (entry.m_Weight <= 0.0f)
            {
                continue;
            }

            totalWeight += entry.m_Weight;
        }

        if (totalWeight <= 0.0f)
        {
            return null;
        }

        float roll = (float)(random.NextDouble() * totalWeight);
        float accum = 0.0f;

        for (int i = 0; i < entries.Count; i++)
        {
            DataAssetLootGroup.LootEntry entry = entries[i];
            if (entry == null)
            {
                continue;
            }

            if (entry.m_ItemStatic == null)
            {
                continue;
            }

            if (entry.m_Weight <= 0.0f)
            {
                continue;
            }

            accum += entry.m_Weight;
            if (roll <= accum)
            {
                return entry;
            }
        }

        return null;
    }



    //-----------------------------------
    // Add Plan: put into existing stacks or create new stacks at empty slots
    //-----------------------------------
    public struct InvSlotPut
    {
        public int m_SlotIndex;

        // If >0 => add to existing stack in this slot
        public int m_AddToExistingCount;
        public LootDataInstance m_ExistingRef; // strict check

        // If >0 => create new stack in this slot
        public int m_CreateCount;
        public DataAssetLoot m_Static;
        public float m_CreateDurability;
    }

    public bool TryBuildPutsForItemGuids(
        Dictionary<string, int> addByGuid,
        List<InvSlotPut> outPuts)
    {
        outPuts.Clear();

        if (addByGuid == null || addByGuid.Count <= 0)
            return true;

        // 确保 m_Slots 数组长度够（否则 GetItemAt 可能越界）
        EnsureSlotCapacity();

        int slotCount = GetSlotCount();
        bool[] reservedEmpty = new bool[slotCount]; // 标记某个空格已被“计划占用”

        foreach (KeyValuePair<string, int> kv in addByGuid)
        {
            string guid = kv.Key;
            int remain = kv.Value;

            if (string.IsNullOrEmpty(guid) || remain <= 0)
                continue;

            DataAssetLoot st = GlobalStaticDataManager.Instance.m_GlobalLootDatabase.GetByGuid(guid);
            if (st == null)
            {
                return false; // 也可以选择：忽略/当失败；这里按“邮件必须全部成功” => 失败
            }

            int maxStack = Mathf.Max(1, st.GetMaxStack());
            bool canStack = (maxStack > 1) && (st.GetMaxDurability() <= 0.0f);

            // 1) 先填已有堆
            if (canStack)
            {
                for (int i = 0; i < slotCount && remain > 0; i++)
                {
                    LootDataInstance cur = GetItemAt(i);
                    if (cur == null) continue;

                    DataAssetLoot curSt = cur.GetStaticData();
                    if (curSt == null) continue;
                    if (curSt.AssetGuid != guid) continue;

                    int curCount = cur.GetCount();
                    if (curCount <= 0) continue;

                    int space = maxStack - curCount;
                    if (space <= 0) continue;

                    int add = (remain < space) ? remain : space;

                    InvSlotPut p = new InvSlotPut();
                    p.m_SlotIndex = i;
                    p.m_AddToExistingCount = add;
                    p.m_ExistingRef = cur;
                    outPuts.Add(p);

                    remain -= add;
                }
            }

            // 2) 剩余：占空格开新堆（考虑 per-slot filter）
            float createDura = (st.GetMaxDurability() > 0.0f) ? st.GetMaxDurability() : 0.0f;

            while (remain > 0)
            {
                int emptyIdx = -1;
                for (int i = 0; i < slotCount; i++)
                {
                    if (reservedEmpty[i]) continue;

                    LootDataInstance cur = GetItemAt(i);
                    if (cur != null) continue;

                    if (!IsAllowedInSlot(st, i)) continue;

                    emptyIdx = i;
                    break;
                }

                if (emptyIdx < 0)
                {
                    return false; // 没地方开新堆 => 整体失败
                }

                reservedEmpty[emptyIdx] = true;

                int make = canStack ? Mathf.Min(remain, maxStack) : 1;

                InvSlotPut p = new InvSlotPut();
                p.m_SlotIndex = emptyIdx;
                p.m_CreateCount = make;
                p.m_Static = st;
                p.m_CreateDurability = createDura;
                outPuts.Add(p);

                remain -= make;
            }
        }

        return true;
    }

    public bool ApplyPuts(List<InvSlotPut> puts, bool strictCheck)
    {
        if (puts == null || puts.Count <= 0)
            return true;

        // 执行前再确保容量
        EnsureSlotCapacity();

        for (int i = 0; i < puts.Count; i++)
        {
            InvSlotPut p = puts[i];

            if (p.m_AddToExistingCount > 0)
            {
                LootDataInstance cur = GetItemAt(p.m_SlotIndex);
                if (cur == null) return false;

                if (strictCheck && p.m_ExistingRef != cur) return false;

                DataAssetLoot st = cur.GetStaticData();
                if (st == null) return false;

                int maxStack = Mathf.Max(1, st.GetMaxStack());
                if (st.GetMaxDurability() > 0.0f) return false; // 有耐久不允许堆叠
                if (cur.GetCount() + p.m_AddToExistingCount > maxStack) return false;

                cur.SetCount(cur.GetCount() + p.m_AddToExistingCount);
                continue;
            }

            if (p.m_CreateCount > 0)
            {
                // 必须仍为空
                if (GetItemAt(p.m_SlotIndex) != null) return false;

                if (p.m_Static == null) return false;
                if (!IsAllowedInSlot(p.m_Static, p.m_SlotIndex)) return false;

                LootDataInstance inst = new LootDataInstance(p.m_Static, p.m_CreateCount, p.m_CreateDurability, true);
                RawSet(p.m_SlotIndex, inst);
                continue;
            }
        }

        return true;
    }

    //-------------------------------------------------
    // 邮箱不自动放入堆叠算法
    //-------------------------------------------------
    //-----------------------------------
    // Mailbox Helpers
    //-----------------------------------
    public int FindFirstAllowedFreeSlot(DataAssetLoot itemStatic)
    {
        if (itemStatic == null || m_StaticData == null)
            return -1;

        int slotCount = GetSlotCount();

        for (int i = 0; i < slotCount; i++)
        {
            if (m_Slots[i] != null)
                continue;

            if (!IsAllowedInSlot(itemStatic, i))
                continue;

            return i;
        }

        return -1;
    }

    public int PlaceAtFirstFreeSlotNoStack(LootDataInstance item)
    {
        if (item == null || item.GetStaticData() == null)
            return -1;

        InventoryDataInstance srcInv = item.GetInventoryDataInstance();
        int srcIndex = item.GetSlotIndex();

        int freeIndex = FindFirstAllowedFreeSlot(item.GetStaticData());
        if (freeIndex < 0)
            return -1;

        RawSet(freeIndex, item);

        if (srcInv != null && srcIndex >= 0 && srcIndex < srcInv.GetSlotCount())
        {
            if (srcInv != this || srcIndex != freeIndex)
            {
                srcInv.RawSet(srcIndex, null);
            }
        }

        return freeIndex;
    }

    public bool CanFullyAutoPlaceItem(LootDataInstance item)
    {
        if (item == null)
            return false;

        DataAssetLoot st = item.GetStaticData();
        if (st == null)
            return false;

        int remain = item.GetCount();
        if (remain <= 0)
            return false;

        int maxStack = Mathf.Max(1, st.GetMaxStack());
        bool canStack = (maxStack > 1) && (st.GetMaxDurability() <= 0.0f);
        int slotCount = GetSlotCount();

        if (canStack)
        {
            string guid = st.AssetGuid;

            for (int i = 0; i < slotCount && remain > 0; i++)
            {
                LootDataInstance cur = m_Slots[i];
                if (cur == null)
                    continue;

                DataAssetLoot curSt = cur.GetStaticData();
                if (curSt == null)
                    continue;

                if (curSt.AssetGuid != guid)
                    continue;

                if (!cur.CanBeStackedInWith(item))
                    continue;

                int space = maxStack - cur.GetCount();
                if (space <= 0)
                    continue;

                int add = remain < space ? remain : space;
                remain -= add;
            }

            if (remain <= 0)
                return true;
        }

        int emptyAllowedCount = 0;

        for (int i = 0; i < slotCount; i++)
        {
            if (m_Slots[i] != null)
                continue;

            if (!IsAllowedInSlot(st, i))
                continue;

            emptyAllowedCount++;
        }

        int needSlotCount;
        if (canStack)
            needSlotCount = Mathf.CeilToInt(remain / (float)maxStack);
        else
            needSlotCount = remain;

        return emptyAllowedCount >= needSlotCount;
    }

    //-----------------------------------
    // 统计：某种 AmmoType 的总数量
    //-----------------------------------
    public int GetTotalAmmoCount(LootAmmoType ammoType, bool includeInnerInventory = false)
    {
        EnsureSlotCapacity();

        int total = 0;
        int slotCount = GetSlotCount();

        for (int i = 0; i < slotCount; i++)
        {
            LootDataInstance item = m_Slots[i];
            if (item == null)
                continue;

            DataAssetLoot itemStatic = item.GetStaticData();
            if (itemStatic == null)
                continue;

            LootItemTypeKey itemType = itemStatic.GetItemType();
            if (itemType == null)
                continue;

            // 先判断是不是 Ammo 大类
            LootItemCategory category = itemType.GetCategoryType();
            if ((category & LootItemCategory.Ammo) == 0)
                continue;

            // 再判断是不是目标 AmmoType
            if (itemType.GetAmmoType() != ammoType)
                continue;

            total += item.GetCount();

            // 可选：统计内置容器里的弹药
            if (includeInnerInventory && item.HasInnerInventory())
            {
                InventoryDataInstance innerInv = item.GetInnerInventory();
                if (innerInv != null)
                {
                    total += innerInv.GetTotalAmmoCount(ammoType, true);
                }
            }
        }

        return total;
    }

    //-----------------------------------
    // 统计：某个武器类型可用的总弹药数
    // 例如 AutoCannon -> 统计所有 AutoCannonAmmo
    //-----------------------------------
    public int GetTotalCompatibleAmmoCount(LootWeaponType weaponType, bool includeInnerInventory = false)
    {
        EnsureSlotCapacity();

        int total = 0;
        int slotCount = GetSlotCount();

        for (int i = 0; i < slotCount; i++)
        {
            LootDataInstance item = m_Slots[i];
            if (item == null)
                continue;

            DataAssetLoot itemStatic = item.GetStaticData();
            if (itemStatic == null)
                continue;

            LootItemTypeKey itemType = itemStatic.GetItemType();
            if (itemType == null)
                continue;

            LootItemCategory category = itemType.GetCategoryType();
            if ((category & LootItemCategory.Ammo) == 0)
                continue;

            LootAmmoType ammoType = itemType.GetAmmoType();
            if (!LootAcceptFilterUtility.IsAmmoCompatibleWithWeapon(ammoType, weaponType))
                continue;

            total += item.GetCount();

            if (includeInnerInventory && item.HasInnerInventory())
            {
                InventoryDataInstance innerInv = item.GetInnerInventory();
                if (innerInv != null)
                {
                    total += innerInv.GetTotalCompatibleAmmoCount(weaponType, true);
                }
            }
        }

        return total;
    }
}
