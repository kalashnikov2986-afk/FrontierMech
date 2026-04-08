using System;
using System.Collections.Generic;
using UnityEngine;
public class LootDataInstance
{
    // 运行时实例标识（用于叠堆/拆分/保存）
    private string m_InstanceGuid;
    private DataAssetLoot m_StaticData;       // 指向 ItemStaticData.Id

    // 动态状态
    private int m_Count = 1;         // 堆叠数量
    private float m_Durability = 0f; // 0 表示无耐久或未启用

    private bool m_IsInWorld = true;

    // 如果在世界中：使用世界坐标（或本地坐标，由你定义）
    private Vector3 m_WorldPosition;
    private Vector3 m_WorldEulerAngles;

    // 如果在容器中：记录容器Guid + 槽位索引（或Grid坐标）
    private string m_OwnerInventoryGuid; // null/empty = 不在容器
    private InventoryDataInstance m_InventoryDataInstance;//所属容器实例（非序列化，仅运行时使用）为空表示在世界中
    private int m_SlotIndex = -1;

    //放入容器的回调
    public Action m_PlaceInInventoryCB;
    //放入世界的回调
    public Action m_PlaceInWorldCB;
    //放入世界的回调
    public Action<int> m_ConsumeWorldCB;

    private bool m_IsSearched = true;

    // 内置容器（可选，仅当 Static.HasInnerInventory 为 true 时才会用到）
    private InventoryDataInstance m_InnerInventory;
    public LootDataInstance() { }
    public LootDataInstance(DataAssetLoot staticData, int count, float durability, bool assignGuid)
    {
        m_StaticData = staticData;
        m_Count = Mathf.Max(1, count);
        m_Durability = Mathf.Max(0f, durability);
        if (assignGuid)
            EnsureGuid();
    }

    // Guid
    public string GetInstanceGuid() { return m_InstanceGuid; }
    public void EnsureGuid() { if (string.IsNullOrEmpty(m_InstanceGuid)) m_InstanceGuid = Guid.NewGuid().ToString("N"); }
    // Basic
    public DataAssetLoot GetStaticData() { return m_StaticData; }
    public void SetStaticData(DataAssetLoot staticData) { m_StaticData = staticData; }

    public int GetCount() { return m_Count; }
    public void SetCount(int value) { m_Count = Mathf.Max(0, value); }

    public float GetDurability() { return m_Durability; }
    public void SetDurability(float value) { m_Durability = Mathf.Max(0f, value); }

    // Placement API
    public bool IsInWorld() { return m_IsInWorld; }
    public void PlaceInWorld(Vector3 pos, Vector3 euler)
    {
        m_IsInWorld = true;
        m_WorldPosition = pos;
        m_WorldEulerAngles = euler;
        m_OwnerInventoryGuid = null;
        m_InventoryDataInstance = null;
        m_SlotIndex = -1;
    }
    // —— 4) 四元数放置重载（内部仍保存欧拉） —— 
    public void PlaceInWorld(Vector3 pos, Quaternion rot)
    {
        PlaceInWorld(pos, rot.eulerAngles);
    }
    public Vector3 GetWorldPosition() { return m_WorldPosition; }
    public Vector3 GetWorldEulerAngles() { return m_WorldEulerAngles; }
    public string GetOwnerInventoryGuid() { return m_OwnerInventoryGuid; }
    public int GetSlotIndex() { return m_SlotIndex; }
    public bool IsSearched() { return m_IsSearched; }
    public void SetSearched(bool searched) { m_IsSearched = searched; }
    // 工具：是否可与另一堆叠加（同静态ID + 相同关键状态）
    public bool CanBeStackedInWith(LootDataInstance incoming)
    {
        if (incoming == null) return false;
        if (incoming.m_StaticData != m_StaticData) return false;
        if (GetStaticData().GetMaxStack() <= 1) return false; // 不可堆叠物品
        if (m_Count >= GetStaticData().GetMaxStack()) return false;// 已满堆
        if (GetStaticData().GetMaxDurability() > 0) return false;// 有耐久物品不可堆叠
        return true;
    }
    // 把自己的一部分数量堆到 target 里
    public int StackInto(LootDataInstance target, int numberToStack)
    {
        if (target == null || !target.CanBeStackedInWith(this)) 
            return 0;
        int space = target.GetStaticData().GetMaxStack() - target.m_Count;
        if (space <= 0)
            return 0;
        // 实际要移动的量不能超过自己现有数量
        numberToStack = Mathf.Min(m_Count, numberToStack);
        int move = Mathf.Min(space, numberToStack);
        if (move <= 0)
            return 0;
        target.m_Count += move;
        m_Count -= move;
        return move;
    }

    public void PlaceInInventory(InventoryDataInstance inventoryDataInstance, int slotIndex)
    {
        m_IsInWorld = false;
        m_OwnerInventoryGuid = inventoryDataInstance.GetInstanceGuid();
        m_InventoryDataInstance = inventoryDataInstance;
        m_SlotIndex = slotIndex;
        m_PlaceInInventoryCB?.Invoke();
    }
    public InventoryDataInstance GetInventoryDataInstance()
    {
        return m_InventoryDataInstance;
    }
    // —— 1) 拆分堆：从当前堆取走一部分，生成新实例（保留耐久/静态指针） —— 
    public LootDataInstance Split(int takeCount, bool assignGuid = true)
    {
        if (takeCount <= 0) return null;
        int cur = m_Count;
        if (takeCount > cur) return null;

        LootDataInstance clone = new LootDataInstance(m_StaticData, takeCount, m_Durability, assignGuid);
        m_Count = cur - takeCount;
        return clone;
    }
    // —— 3) 消耗数量：到 0 为止（删除由容器处理） —— 
    public bool TryConsume(int amount)
    {
        if (amount <= 0) return true;
        if (amount > m_Count) return false;
        m_Count -= amount;
        if (m_Count < 0) m_Count = 0;
        return true;
    }

    //-----------------------------------------
    //右键菜单
    //-----------------------------------------
    public bool CanUse()
    {
        if (m_StaticData == null)
        {
            return false;
        }
        // 未标记为 Usable
        if (!m_StaticData.GetItemType().Useable())
        {
            return false;
        }

        // 没有配置实际效果
        if (m_StaticData.GetItemType().GetLootUseEffectType() == LootUseEffectType.None)
        {
            return false;
        }

        // 当前简单限制：必须在某个容器里（背包/仓库等）
        if (m_InventoryDataInstance == null && !m_IsInWorld)
        {
            return false;
        }

        return true;
    }

    public bool CanDrop()
    {
        // 已经在世界中就没必要“丢弃”
        if (m_IsInWorld)
        {
            return false;
        }

        // 需要有有效的容器引用
        if (m_InventoryDataInstance == null)
        {
            return false;
        }

        if (m_StaticData == null)
        {
            return false;
        }
        return true;
    }

    public bool CanSplit()
    {
        if (m_StaticData == null)
        {
            return false;
        }

        if (m_InventoryDataInstance == null)
        {
            return false;
        }

        if (m_StaticData.GetMaxStack() <= 1)
        {
            return false;
        }

        if (m_Count <= 1)
        {
            return false;
        }

        return true;
    }

    //-----------------------------------
    // 右键菜单：具体操作
    //-----------------------------------
    public void Use(Action finishCB)
    {
        // 先做本地能力判定，避免无意义调用
        if (!CanUse())
        {
            return;
        }

        if (m_StaticData == null)
        {
            return;
        }

        // 必须在容器里（目前设计：只支持从背包等容器中使用）
        if (m_InventoryDataInstance == null)
        {
            return;
        }

        // 取得当前使用者（玩家控制的 Unit）
        UnitCore user = LevelUnitManager.Instance != null
            ? LevelUnitManager.Instance.GetCurrentControl()
            : null;
        if (user == null)
        {
            return;
        }

        // 取得关卡里的道具效果系统
        LevelCombatLevelManager levelManager = LevelCombatLevelManager.Instance;
        if (levelManager == null || levelManager.m_LevelCombatItemEffect == null)
        {
            Debug.LogWarning("LootDataInstance.Use: LevelCombatItemEffect 未初始化。");
            return;
        }

        bool ok = levelManager.m_LevelCombatItemEffect.TryUseItem(this, user, finishCB);
        if (!ok)
        {
            return;
        }


    }

    public void Drop(InventoryControl panel, int slotIndex)
    {
        if (!CanDrop())
        {
            return;
        }

        InventoryDataInstance inv = m_InventoryDataInstance;
        if (inv == null)
        {
            return;
        }

        // 从容器移出
        LootDataInstance taken = inv.TakeOut(slotIndex);
        if (taken == null)
        {
            return;
        }

        // 丢到玩家前方（与之前 HandleDropToWorld 的逻辑一致）
        UnitCore uc = LevelUnitManager.Instance.GetCurrentControl();
        if (uc != null)
        {
            Vector3 worldPos = uc.GetPosition() + uc.GetPlaneForward();
            taken.PlaceInWorld(worldPos, Quaternion.identity);

            LevelCombatLevelManager.Instance.m_LevelCombatLoot.CreateLootGameObjectByDataInstance(
                taken, worldPos, Quaternion.identity);
        }

        if (panel != null)
        {
            panel.RefreshAll();
        }
    }

    public void SplitMenu(InventoryControl panel, int slotIndex)
    {
        if (!CanSplit())
        {
            return;
        }

        if (m_InventoryDataInstance == null)
        {
            return;
        }

        // 拆堆逻辑封装在容器中
        LootDataInstance newStack = m_InventoryDataInstance.SplitStackAt(slotIndex);
        if (newStack == null)
        {
            // 没有空位或拆分失败
            return;
        }

        if (panel != null)
        {
            panel.RefreshAll();
        }
    }

    //-----------------------------------
    // 内置容器访问
    //-----------------------------------
    public bool HasInnerInventory()
    {
        return m_StaticData != null && m_StaticData.HasInnerInventory();
    }

    public InventoryDataInstance GetInnerInventory()
    {
        return m_InnerInventory;
    }

    public InventoryDataInstance GetOrCreateInnerInventory()
    {
        if (!HasInnerInventory())
            return null;

        if (m_InnerInventory == null)
        {
            m_InnerInventory = new InventoryDataInstance();
            m_InnerInventory.SetStaticData(m_StaticData.GetInnerInventoryStatic());
            m_InnerInventory.EnsureGuid();
        }

        return m_InnerInventory;
    }
    // 专门给读档用的 setter（不在外部随便调用）
    public void SetInnerInventoryForLoad(InventoryDataInstance inv)
    {
        m_InnerInventory = inv;
    }
    public void SetInstanceGuidForLoad(string guid)
    {
        m_InstanceGuid = guid;
    }



    //-----------------------------------
    // UI 协议：由 LootDataInstance 负责填充
    // - protocol 外部创建并复用，避免 GC
    //-----------------------------------
    public void BuildPromptProtocol(ItemPromptProtocol protocol)
    {
        if (protocol == null) return;

        protocol.Reset();

        DataAssetLoot st = m_StaticData;
        if (st == null) return;

        // -------- Header --------
        protocol.m_Icon = st.GetIcon();
        protocol.m_Title = st.GetDisplayName();
        protocol.m_Desc = st.GetDescription();
        protocol.m_RarityColor = st.GetRarityColor();

        // 头部常用字段（按你 UI 需求）
        protocol.m_CountText = $"x{m_Count}";
        protocol.m_WeightText = $"{st.GetLootWeight():0.##}";

        // -------- Rows --------
        int order = 0;

        // Basic
        protocol.m_Rows.Add(new ItemPropRow(ItemPropGroup.Basic, order++, "重量", $"{st.GetLootWeight():0.##}"));
        protocol.m_Rows.Add(new ItemPropRow(ItemPropGroup.Basic, order++, "数量", $"{m_Count}"));

        int maxStack = st.GetMaxStack();
        if (maxStack > 1)
            protocol.m_Rows.Add(new ItemPropRow(ItemPropGroup.Basic, order++, "堆叠上限", $"{maxStack}"));

        float maxDur = st.GetMaxDurability();
        if (maxDur > 0.0f)
            protocol.m_Rows.Add(new ItemPropRow(ItemPropGroup.Basic, order++, "耐久", $"{m_Durability:0.#}/{maxDur:0.#}"));

        float useTime = st.GetUseTime();
        if (useTime > 0.0f)
            protocol.m_Rows.Add(new ItemPropRow(ItemPropGroup.Basic, order++, "使用耗时", $"{useTime:0.##}s"));

        float searchTime = st.GetSearchDuration();
        if (searchTime > 0.0f)
            protocol.m_Rows.Add(new ItemPropRow(ItemPropGroup.Basic, order++, "搜索时间", $"{searchTime:0.##}s"));

        // Effects（如果你希望把 useable / effectRate / skill 显示出来）
        LootItemTypeKey typeKey = st.GetItemType();
        if (typeKey != null)
        {
            // 你有 LootUseEffectType 的逻辑，这里只给“是否可用”的展示例
            if (typeKey.Useable())
            {
                protocol.m_Rows.Add(new ItemPropRow(ItemPropGroup.Effects, 0, "可使用", "是"));
                if (st.GetUseTime() <= 0.0f)
                    protocol.m_Rows.Add(new ItemPropRow(ItemPropGroup.Effects, 1, "使用类型", "瞬发"));
                else
                    protocol.m_Rows.Add(new ItemPropRow(ItemPropGroup.Effects, 1, "使用类型", "读条"));
            }
        }

        // Attributes（属性加成）
        List<StatModifier> mods = st.GetStatModifiers();
        if (mods != null && mods.Count > 0)
        {
            int attrOrder = 0;
            for (int i = 0; i < mods.Count; i++)
            {
                StatModifier m = mods[i];
                string line = StatModifierToLine(m);
                if (string.IsNullOrEmpty(line)) continue;

                // 你只有 Name/Value 两列：这里用 “属性” 做 name，把内容放 value
                protocol.m_Rows.Add(new ItemPropRow(ItemPropGroup.Attributes, attrOrder++, "属性", line));
            }
        }

        protocol.SortRows();
    }

    //-----------------------------------
    // 把 StatModifier 转成可读文本
    // 你可以先用“跑通版”，等你贴 StatModifier 字段我再帮你做成更精确的展示
    //-----------------------------------
    private static string StatModifierToLine(StatModifier m)
    {
        if (m == null) return string.Empty;

        // 方案 A：如果你已有 ToDisplayString() 就直接用（最推荐）
        // return m.ToDisplayString();

        // 方案 B：兜底 ToString（跑通版）
        return m.ToString();
    }
}
