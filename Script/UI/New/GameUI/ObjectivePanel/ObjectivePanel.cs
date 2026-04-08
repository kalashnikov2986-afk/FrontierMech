//-----------------------------------
// ObjectivePanel（无弹窗版, Runtime 为键）
// - 主/阶段 两个垂直列表
// - 统一事件订阅（Start/Complete/Fail）
// - 仅管理列表项（不触发弹窗）
//-----------------------------------
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ObjectivePanel : GenericPanelBase
{
    [SerializeField] private bool m_ShowUnstartedObjectives = true;
    [Header("Panel & Titles")]
    [SerializeField] private GenericPanelBase m_Panel;
    [SerializeField] private TextMeshProUGUI m_MainTitle;
    [SerializeField] private TextMeshProUGUI m_ProgressTitle;
    [SerializeField] private TextMeshProUGUI m_SideTitle;

    [Header("Roots (Vertical Lists)")]
    [SerializeField] private RectTransform m_MainRoot;        // 主任务
    [SerializeField] private RectTransform m_ProgressRoot; // 阶段任务
    [SerializeField] private RectTransform m_SideRoot; // 阶段任务
    [SerializeField] private RectTransform m_Content;

    [Header("Prefabs")]
    [SerializeField] private ObjectiveUIItem m_ItemPrefab;

    // 运行态：以 ObjectiveRuntime 作为键
    private readonly Dictionary<ObjectiveRuntime, ObjectiveUIItem> m_MainItems = new();
    private readonly Dictionary<ObjectiveRuntime, ObjectiveUIItem> m_ProgItems = new();
    private readonly Dictionary<ObjectiveRuntime, ObjectiveUIItem> m_SideItems = new();

    private void OnEnable()
    {
        MissionEventBus.OnObjectiveCreated += HandleCreated;
        MissionEventBus.OnObjectiveStarted += HandleStarted;
        MissionEventBus.OnObjectiveCompleted += HandleCompleted;
        MissionEventBus.OnObjectiveFailed += HandleFailed;
        MissionEventBus.OnObjectiveUpdate += HandleUpdate;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        MissionEventBus.OnObjectiveCreated -= HandleCreated;
        MissionEventBus.OnObjectiveStarted -= HandleStarted;
        MissionEventBus.OnObjectiveCompleted -= HandleCompleted;
        MissionEventBus.OnObjectiveFailed -= HandleFailed;
        MissionEventBus.OnObjectiveUpdate -= HandleUpdate;
    }

    public void Show(bool show)
    {
        if (m_Panel == null) { gameObject.SetActive(show); return; }
        m_Panel.Toggle(show);
    }

    public void ClearAll()
    {
        ClearDict(m_MainItems);
        ClearDict(m_ProgItems);
    }

    private void ClearDict(Dictionary<ObjectiveRuntime, ObjectiveUIItem> dict)
    {
        foreach (var kv in dict)
            if (kv.Value) Destroy(kv.Value.gameObject);
        dict.Clear();
    }
    private void HandleCreated(ObjectiveRuntime obj)
    {
        if (obj == null || obj.GetObjectiveContext() == null)
            return;
        if (!m_ShowUnstartedObjectives)
            return;
        // 是否允许显示（你 ObjectiveData 里已经有这个开关）
        //if (!obj.GetObjectiveData().m_bShowOnUI)
        //    return;

        ObjectiveMainSide side = obj.GetObjectiveContext().m_ObjectiveMainSide;

        Transform root = GetRootByType(side);
        Dictionary<ObjectiveRuntime, ObjectiveUIItem> dict = GetDictByType(side);

        if (root == null || dict == null)
            return;

        // 防重复
        if (dict.ContainsKey(obj))
            return;

        ObjectiveUIItem item = Instantiate(m_ItemPrefab, root);

        //Created 态：初始化但不高亮
        //obj.SetupObjectiveUI(item);

        item.SetTitle(obj.GetObjectiveData().m_DescriptionShortKey);
        item.SetSelected(false);       // 不高亮
        item.ShowHint(false);          // 可选：调试时你也可以打开

        dict.Add(obj, item);

        item.ApplySnapshot(obj.BuildUISnapshot());
        ForceRefresh();

    }
    private void ForceRefresh()
    {
        LayoutRebuilder.ForceRebuildLayoutImmediate(m_MainRoot);
        LayoutRebuilder.ForceRebuildLayoutImmediate(m_ProgressRoot);
        LayoutRebuilder.ForceRebuildLayoutImmediate(m_SideRoot);
        LayoutRebuilder.ForceRebuildLayoutImmediate(m_Content);
        
    }

    // ---------------- 事件回调 ----------------
    private void HandleStarted(ObjectiveRuntime obj)
    {
        if (!TryGetItem(obj, out var item))
            return;
        item.ApplySnapshot(obj.BuildUISnapshot());
        //item.StartObjective(); // 高亮
    }
    private void HandleCompleted(ObjectiveRuntime obj)
    {
        if (!TryGetItem(obj, out var item))
            return;
        item.ApplySnapshot(obj.BuildUISnapshot());
        //item.CompleteObjective();
    }
    private void HandleFailed(ObjectiveRuntime obj)
    {
        if (!TryGetItem(obj, out var item))
            return;
        item.ApplySnapshot(obj.BuildUISnapshot());
        //item.FailObjective();
    }
    private void HandleUpdate(ObjectiveRuntime obj)
    {
        if (!TryGetItem(obj, out ObjectiveUIItem item))
            return;
        item.ApplySnapshot(obj.BuildUISnapshot());
        //ObjectiveData data = obj.GetObjectiveData();
        //item.UpdateProgress(obj.GetRemainTime(), data.m_TimeLimit);
    }
    // ---------------- 工具方法 ----------------
    private bool TryGetItem(ObjectiveRuntime obj, out ObjectiveUIItem item)
    {
        item = null;
        if (obj == null || obj.GetObjectiveContext() == null) return false;

        Dictionary<ObjectiveRuntime, ObjectiveUIItem> dict = GetDictByType(obj.GetObjectiveContext().m_ObjectiveMainSide);
        if (dict == null) return false;

        return dict.TryGetValue(obj, out item) && item != null;
    }

    private void Remove(ObjectiveRuntime obj)
    {
        if (obj == null || obj.GetObjectiveContext() == null) return;

        Dictionary<ObjectiveRuntime, ObjectiveUIItem> dict = GetDictByType(obj.GetObjectiveContext().m_ObjectiveMainSide);
        if (dict == null) return;

        if (dict.TryGetValue(obj, out var ui) && ui != null)
        {
            dict.Remove(obj);
            Destroy(ui.gameObject);
        }
    }

    private Transform GetRootByType(ObjectiveMainSide type)
    {
        switch(type)
        {   
            case ObjectiveMainSide.Main:
                return m_MainRoot;
            case ObjectiveMainSide.Progress:
                return m_ProgressRoot;
            case ObjectiveMainSide.Side:
                return m_SideRoot;
        }
        return null;
    }
    private Dictionary<ObjectiveRuntime, ObjectiveUIItem> GetDictByType(ObjectiveMainSide type)
    {
        switch (type)
        {
            case ObjectiveMainSide.Main:
                return m_MainItems;
            case ObjectiveMainSide.Progress:
                return m_ProgItems;
            case ObjectiveMainSide.Side:
                return m_SideItems;
        }
        return null;
    }

}
