/*
using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

//-----------------------------------
// InventoryBarPanelTester
// - 用于在场景中测试 InventoryBarPanel（支持稀疏结构 null 空位）
// - 功能：按容量随机生成部分空位、部分物品；可反复生成；可周期性损耗耐久；可按键手动触发
//-----------------------------------
public class InventoryBarPanelTester : MonoBehaviour
{
    [Header("Target Panels")]
    [SerializeField] private InventoryControl m_InventoryPanel1;  // 第一个面板
    [SerializeField] private InventoryControl m_InventoryPanel2;  // 第二个面板

    [Header("Capacity & Fill")]
    [SerializeField] private int m_TotalSlots = 16;          // 显示的槽位总数
    [Range(0f, 1f)]
    [SerializeField] private float m_FillRatio = 0.6f;       // 填充比例（其余为 null 空位）

    [Header("Static Data Pool")]
    [Tooltip("用于生成测试物品的静态数据池（请在 Inspector 拖入若干 ItemStaticData）")]
    [SerializeField] private LootDataStatic[] m_ItemPool;

    [Header("Count & Durability")]
    [SerializeField] private Vector2Int m_CountRange = new Vector2Int(1, 6);
    [SerializeField] private Vector2 m_DurabilityPercentRange = new Vector2(0.2f, 1.0f); // 按 MaxDurability 的比例

    [Header("Random")]
    [SerializeField] private int m_RandomSeed = 0;           // 0 表示不固定种子
    [SerializeField] private bool m_GenerateOnStart = true;

    [Header("Auto Damage Tick")]
    [SerializeField] private bool m_EnableAutoDamage = false;
    [SerializeField] private float m_TickIntervalSeconds = 2.0f;
    [SerializeField] private float m_DamagePerTick = 5.0f;   // 每次随机伤害值
    private float m_TickTimer = 0f;

    //-----------------------------------
    // 生命周期
    //-----------------------------------
    private void Start()
    {

        if (m_InventoryPanel1 == null || m_InventoryPanel2 == null)
        {
            Debug.LogError("[InventoryBarPanelTester] 请确保两个面板已经赋值。");
            return;
        }

        if (m_GenerateOnStart)
        {
            GenerateAndBind();
        }
    }

    private void Update()
    {
        // 快捷键：R 重新生成；D 随机伤害一个物品
        //if (Input.GetKeyDown(KeyCode.R)) GenerateAndBind();
        //if (Input.GetKeyDown(KeyCode.D)) RandomDamageOne();

        if (m_EnableAutoDamage)
        {
            m_TickTimer += Time.deltaTime;
            if (m_TickTimer >= m_TickIntervalSeconds)
            {
                m_TickTimer = 0f;
                RandomDamageOne();
            }
        }
    }

    //-----------------------------------
    // 生成 & 绑定
    //-----------------------------------
    [ContextMenu("Generate & Bind")]
    public void GenerateAndBind()
    {
        if (m_RandomSeed != 0) Random.InitState(m_RandomSeed);

        // 生成并绑定数据
        List<LootDataInstance> list1 = BuildSparseItemList(m_TotalSlots, m_FillRatio);
        List<LootDataInstance> list2 = BuildSparseItemList(m_TotalSlots, m_FillRatio);

        // 绑定到两个面板
        m_InventoryPanel1.BindData(list1);
        m_InventoryPanel2.BindData(list2);

        Debug.Log($"[InventoryBarPanelTester] 已生成并绑定：总槽位 {m_TotalSlots}，填充比例 {m_FillRatio:P0}。");
    }

    private List<LootDataInstance> BuildSparseItemList(int totalSlots, float fillRatio)
    {
        var list = new List<LootDataInstance>(totalSlots);
        int filledCountTarget = Mathf.RoundToInt(totalSlots * Mathf.Clamp01(fillRatio));
        int filled = 0;

        for (int i = 0; i < totalSlots; i++)
        {
            bool createItem = (filled < filledCountTarget) && (Random.value <= fillRatio);

            if (createItem && m_ItemPool != null && m_ItemPool.Length > 0)
            {
                var stat = m_ItemPool[Random.Range(0, m_ItemPool.Length)];
                if (stat != null)
                {
                    LootDataInstance storage = CreateDynamic(stat);
                    list.Add(storage);
                    filled++;
                    continue;
                }
            }

            // 空位
            list.Add(null);
        }

        int idx = 0;
        while (filled < filledCountTarget && idx < list.Count && m_ItemPool != null && m_ItemPool.Length > 0)
        {
            if (list[idx] == null)
            {
                var stat = m_ItemPool[Random.Range(0, m_ItemPool.Length)];
                if (stat != null)
                {
                    LootDataInstance dyn = CreateDynamic(stat);
                    list[idx] = dyn;
                    filled++;
                }
            }
            idx++;
        }

        return list;
    }

    //-----------------------------------
    // 构造动态数据
    //-----------------------------------
    private LootDataInstance CreateDynamic(LootDataStatic staticData)
    {
        int count = Mathf.Clamp(Random.Range(m_CountRange.x, m_CountRange.y + 1), 1, Mathf.Max(1, staticData.GetMaxStack()));
        float maxD = Mathf.Max(0f, staticData.GetMaxDurability());
        float dura = 0f;

        if (maxD > 0f)
        {
            float pct = Mathf.Lerp(m_DurabilityPercentRange.x, m_DurabilityPercentRange.y, Random.value);
            dura = Mathf.Clamp(pct * maxD, 0f, maxD);
        }

        var dyn = new LootDataInstance(staticData, count, dura, assignGuid: true);
        return dyn;
    }

    //-----------------------------------
    // 测试：随机伤害一个非空物品
    //-----------------------------------
    [ContextMenu("Random Damage One")]
    public void RandomDamageOne()
    {
        var data1 = GetPanelDataUnsafe(m_InventoryPanel1);
        var data2 = GetPanelDataUnsafe(m_InventoryPanel2);
        if (data1 == null || data2 == null || data1.Count == 0 && data2.Count == 0) return;

        // 随机选择物品并施加伤害
        var data = Random.value > 0.5f ? data1 : data2;

        List<int> nonEmptyIdx = new List<int>();
        for (int i = 0; i < data.Count; i++)
        {
            if (data[i] != null && data[i] != null && data[i].GetStaticData() != null)
                nonEmptyIdx.Add(i);
        }
        if (nonEmptyIdx.Count == 0) return;

        int pick = nonEmptyIdx[Random.Range(0, nonEmptyIdx.Count)];
        var dyn = data[pick];

        float maxD = Mathf.Max(0f, dyn.GetStaticData().GetMaxDurability());
        if (maxD <= 0f) return; // 无耐久

        float oldD = dyn.GetDurability();
        float newD = Mathf.Max(0f, oldD - m_DamagePerTick);
        dyn.SetDurability(newD);

        m_InventoryPanel1.BindData(data1);
        m_InventoryPanel2.BindData(data2);

        Debug.Log($"[InventoryBarPanelTester] 伤害槽位 {pick}：{oldD:F1} -> {newD:F1}");
    }

    //-----------------------------------
    // 获取面板数据
    //-----------------------------------
    private List<LootDataInstance> GetPanelDataUnsafe(InventoryControl panel)
    {
        try
        {
            var fi = typeof(InventoryControl).GetField("m_Data", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
            return fi?.GetValue(panel) as List<LootDataInstance>;
        }
        catch { return null; }
    }
}
*/