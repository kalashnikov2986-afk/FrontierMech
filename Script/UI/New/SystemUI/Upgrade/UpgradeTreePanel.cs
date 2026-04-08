using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

//-----------------------------------
// UpgradeTreePanel
//-----------------------------------
public class UpgradeTreePanel : UIPanelBase
{
    [Header("Tree")]
    [SerializeField] private ScrollRect m_ScrollRect;
    [SerializeField] private RectTransform m_Content;
    [SerializeField] private RectTransform m_NodeRoot;
    [SerializeField] private UpgradeTreeLineGraphic m_LineGraphic;
    [SerializeField] private UpgradeTreeNodeItem m_NodePrefab;

    [Header("Info")]
    [SerializeField] private TextMeshProUGUI m_SystemTitleText;
    [SerializeField] private TextMeshProUGUI m_SelectedNameText;
    [SerializeField] private TextMeshProUGUI m_SelectedStateText;
    [SerializeField] private CostWidget m_CostWidget;
    [SerializeField] private Button m_UpgradeButton;

    [Header("Layout")]
    [SerializeField] private Vector2 m_NodeSize = new Vector2(220f, 96f);
    [SerializeField] private float m_XGap = 80f;
    [SerializeField] private float m_YGap = 100f;
    [SerializeField] private float m_PaddingLeft = 80f;
    [SerializeField] private float m_PaddingRight = 80f;
    [SerializeField] private float m_PaddingTop = 80f;
    [SerializeField] private float m_PaddingBottom = 80f;

    [Header("Line Colors")]
    [SerializeField] private Color32 m_DefaultLineColor = new Color32(100, 100, 100, 255);
    [SerializeField] private Color32 m_AppliedLineColor = new Color32(80, 170, 255, 255);

    private UpgradableSystemModule m_Module;
    private readonly Dictionary<UpgradeNodeDataAsset, UpgradeTreeNodeItem> m_NodeItems =
        new Dictionary<UpgradeNodeDataAsset, UpgradeTreeNodeItem>(256);

    private UpgradeTreeNodeItem m_SelectedItem;

    protected void Awake()
    {
        if (m_UpgradeButton != null)
            m_UpgradeButton.onClick.AddListener(OnClickUpgrade);
    }

    public void ShowPanel()
    {
        m_GenericPanel.ShowInstant();
    }
    public void HidePanel()
    {
        m_GenericPanel.HideInstant();
    }
    //-----------------------------------
    // Bind
    //-----------------------------------
    public void Bind(UpgradableSystemType type)
    {
        UpgradableSystemModule module = GlobalGameManager.Instance.m_GlobalGameUpgradeManager.GetModuleByType(type);
        Bind(module);
    }

    public void Bind(UpgradableSystemModule module)
    {
        m_Module = module;
        RebuildTree();
    }

    //-----------------------------------
    // Node Selection
    //-----------------------------------
    public void OnNodeSelected(UpgradeTreeNodeItem item)
    {
        if (m_SelectedItem != null && m_SelectedItem != item)
            m_SelectedItem.SetSelectedVisual(false);

        m_SelectedItem = item;

        if (m_SelectedItem != null)
            m_SelectedItem.SetSelectedVisual(true);

        RefreshSelectedInfo();
    }

    //-----------------------------------
    // Rebuild
    //-----------------------------------
    public void RebuildTree()
    {
        ClearNodes();
        m_NodeItems.Clear();
        m_SelectedItem = null;

        if (m_Module == null || m_Module.GetTree() == null)
        {
            RefreshSelectedInfo();
            return;
        }

        DataAssetUpgradeTree tree = m_Module.GetTree();
        tree.BuildCache();

        if (m_SystemTitleText != null)
            m_SystemTitleText.text = m_Module.m_SystemType.ToString();

        List<UpgradeNodeDataAsset> starts = GetStartNodes(tree);
        List<UpgradeNodeDataAsset> nodes = CollectReachable(tree, starts);
        Dictionary<UpgradeNodeDataAsset, int> orderIndex = BuildOrderIndex(tree);

        Dictionary<UpgradeNodeDataAsset, int> depthByNode;
        List<List<UpgradeNodeDataAsset>> layers = BuildTopoLayers(nodes, orderIndex, out depthByNode);

        BuildNodeViews(layers);
        BuildLines(nodes);

        RefreshSelectedInfo();
        ResetScrollToDefault();
    }

    private void ClearNodes()
    {
        if (m_NodeRoot != null)
        {
            int childCount = m_NodeRoot.childCount;
            for (int i = childCount - 1; i >= 0; i--)
            {
                Transform child = m_NodeRoot.GetChild(i);
                Destroy(child.gameObject);
            }
        }

        if (m_LineGraphic != null)
            m_LineGraphic.SetSegments(null);
    }

    private void BuildNodeViews(List<List<UpgradeNodeDataAsset>> layers)
    {
        int maxColumn = 1;
        int layerCount = layers.Count;

        for (int i = 0; i < layerCount; i++)
        {
            int c = layers[i].Count;
            if (c > maxColumn)
                maxColumn = c;
        }

        float contentWidth = m_PaddingLeft + m_PaddingRight + maxColumn * m_NodeSize.x + (maxColumn - 1) * m_XGap;
        float contentHeight = m_PaddingTop + m_PaddingBottom + layerCount * m_NodeSize.y + (layerCount - 1) * m_YGap;

        Vector2 contentSize = new Vector2(contentWidth, contentHeight);

        ApplyTopLeftRect(m_Content, contentSize);
        ApplyTopLeftRect(m_NodeRoot, contentSize);

        if (m_LineGraphic != null)
            ApplyTopLeftRect(m_LineGraphic.rectTransform, contentSize);

        for (int depth = 0; depth < layerCount; depth++)
        {
            List<UpgradeNodeDataAsset> row = layers[depth];
            int rowCount = row.Count;

            float startX = m_PaddingLeft;
            float y = -m_PaddingTop - depth * (m_NodeSize.y + m_YGap);

            for (int i = 0; i < rowCount; i++)
            {
                UpgradeNodeDataAsset node = row[i];
                UpgradeTreeNodeItem item = Instantiate(m_NodePrefab, m_NodeRoot);

                RectTransform itemRect = item.GetComponent<RectTransform>();
                itemRect.anchorMin = TOP_LEFT;
                itemRect.anchorMax = TOP_LEFT;
                itemRect.pivot = TOP_LEFT;
                itemRect.sizeDelta = m_NodeSize;
                itemRect.anchoredPosition = new Vector2(
                    startX + i * (m_NodeSize.x + m_XGap),
                    y
                );

                UpgradeNodeVisualState state = GetVisualState(node);
                item.Bind(this, node, state);

                m_NodeItems.Add(node, item);
            }
        }

        Canvas.ForceUpdateCanvases();
    }

    private void BuildLines(List<UpgradeNodeDataAsset> nodes)
    {
        List<UpgradeTreeLineGraphic.Segment> segments = new List<UpgradeTreeLineGraphic.Segment>(256);

        RectTransform lineRect = m_LineGraphic != null ? m_LineGraphic.rectTransform : m_Content;
        if (lineRect == null)
            return;

        int count = nodes.Count;
        for (int i = 0; i < count; i++)
        {
            UpgradeNodeDataAsset child = nodes[i];
            if (child == null)
                continue;

            UpgradeTreeNodeItem childItem;
            if (!m_NodeItems.TryGetValue(child, out childItem))
                continue;

            List<UpgradeNodeDataAsset> pres = child.m_Prerequisites;
            if (pres == null || pres.Count == 0)
                continue;

            Vector2 childTop = GetPointInRectSpace(childItem.Root, lineRect, new Vector2(0.5f, 1f));

            int preCount = pres.Count;
            for (int p = 0; p < preCount; p++)
            {
                UpgradeNodeDataAsset parent = pres[p];
                if (parent == null)
                    continue;

                UpgradeTreeNodeItem parentItem;
                if (!m_NodeItems.TryGetValue(parent, out parentItem))
                    continue;

                Vector2 parentBottom = GetPointInRectSpace(parentItem.Root, lineRect, new Vector2(0.5f, 0f));

                UpgradeTreeLineGraphic.Segment seg = new UpgradeTreeLineGraphic.Segment();
                seg.m_A = parentBottom + Vector2.up * 6f;
                seg.m_B = childTop + Vector2.down * 6f;

                bool parentApplied = m_Module.HasApplied(parent.NodeGuid);
                bool childApplied = m_Module.HasApplied(child.NodeGuid);
                seg.m_Color = (parentApplied && childApplied) ? m_AppliedLineColor : m_DefaultLineColor;

                segments.Add(seg);
            }
        }

        if (m_LineGraphic != null)
            m_LineGraphic.SetSegments(segments);
    }

    //-----------------------------------
    // Upgrade
    //-----------------------------------
    private void OnClickUpgrade()
    {
        if (m_SelectedItem == null || m_Module == null)
            return;

        string selectedGuid = m_SelectedItem.Data.NodeGuid;
        string reason;

        bool ok = m_Module.TryUpgrade(selectedGuid, out reason);
        if (!ok)
        {
            if (m_SelectedStateText != null)
                m_SelectedStateText.text = reason;

            RefreshSelectedInfo();
            return;
        }

        RebuildTree();
        SelectNodeByGuid(selectedGuid);
    }

    private void SelectNodeByGuid(string nodeGuid)
    {
        if (m_Module == null)
            return;

        UpgradeNodeDataAsset node = m_Module.GetNode(nodeGuid);
        if (node == null)
            return;

        UpgradeTreeNodeItem item;
        if (!m_NodeItems.TryGetValue(node, out item))
            return;

        if (m_SelectedItem != null && m_SelectedItem != item)
            m_SelectedItem.SetSelectedVisual(false);

        m_SelectedItem = item;
        m_SelectedItem.SetSelectedVisual(true);

        RefreshSelectedInfo();
    }

    //-----------------------------------
    // Refresh UI
    //-----------------------------------
    private void RefreshSelectedInfo()
    {
        if (m_SelectedItem == null || m_Module == null)
        {
            if (m_SelectedNameText != null)
                m_SelectedNameText.text = "-";

            if (m_SelectedStateText != null)
                m_SelectedStateText.text = "No Selection";

            if (m_CostWidget != null)
                m_CostWidget.HideAll();

            if (m_UpgradeButton != null)
                m_UpgradeButton.interactable = false;

            return;
        }

        UpgradeNodeDataAsset node = m_SelectedItem.Data;

        if (m_SelectedNameText != null)
            m_SelectedNameText.text = node.name;

        string reason;
        bool canUpgrade = m_Module.CanUpgradeSilently(node.NodeGuid, out reason);

        if (m_Module.HasApplied(node.NodeGuid))
            reason = "Applied";
        else if (string.IsNullOrEmpty(reason))
            reason = canUpgrade ? "Can Upgrade" : "Unavailable";

        if (m_SelectedStateText != null)
            m_SelectedStateText.text = reason;

        if (m_UpgradeButton != null)
            m_UpgradeButton.interactable = canUpgrade;

        RefreshCostWidget(node);
    }

    private void RefreshCostWidget(UpgradeNodeDataAsset node)
    {
        if (m_CostWidget == null || node == null)
            return;

        string textDesc0;
        bool textSatisfied0;
        string textDesc1;
        bool textSatisfied1;

        BuildTextRequirements(node, out textDesc0, out textSatisfied0, out textDesc1, out textSatisfied1);

        m_CostWidget.SetByTransferBundle(
            node.m_UpgradeCost,
            textDesc0,
            textSatisfied0,
            textDesc1,
            textSatisfied1
        );
    }

    private void BuildTextRequirements(
        UpgradeNodeDataAsset node,
        out string textDesc0,
        out bool textSatisfied0,
        out string textDesc1,
        out bool textSatisfied1)
    {
        textDesc0 = string.Empty;
        textSatisfied0 = true;

        textDesc1 = string.Empty;
        textSatisfied1 = true;

        if (node == null || m_Module == null)
            return;

        // 条件 0：前置节点
        List<UpgradeNodeDataAsset> pres = node.m_Prerequisites;
        if (pres != null && pres.Count > 0)
        {
            int total = 0;
            int unlocked = 0;

            for (int i = 0; i < pres.Count; i++)
            {
                UpgradeNodeDataAsset pre = pres[i];
                if (pre == null)
                    continue;

                total++;
                if (m_Module.HasApplied(pre.NodeGuid))
                    unlocked++;
            }

            textDesc0 = "Prerequisites (" + unlocked + "/" + total + ")";
            textSatisfied0 = (unlocked == total);
        }

        // 条件 1：Gate / 系统状态
        string gateDesc = BuildGateDescription(node.m_Gate);
        bool gateSatisfied = m_Module.IsGateMetSilently(node.NodeGuid);

        if (m_Module.GetStatus() == UpgradableSystemModule.SystemStatus.Locked)
        {
            textDesc1 = "System Unlocked";
            textSatisfied1 = false;
            return;
        }

        if (!string.IsNullOrEmpty(gateDesc))
        {
            textDesc1 = gateDesc;
            textSatisfied1 = gateSatisfied;
        }
    }

    private static string BuildGateDescription(UnlockGate gate)
    {
        if (gate == null)
            return string.Empty;

        List<string> parts = new List<string>(4);

        if (gate.m_RequireStoryChapter > 0)
            parts.Add("Chapter >= " + gate.m_RequireStoryChapter);

        if (gate.m_RequireSystemLevel > 0)
            parts.Add("System Lv >= " + gate.m_RequireSystemLevel);

        if (gate.m_PrerequisiteMainTasks != null && gate.m_PrerequisiteMainTasks.Count > 0)
            parts.Add("Main Tasks x" + gate.m_PrerequisiteMainTasks.Count);

        if (parts.Count == 0)
            return string.Empty;

        return string.Join(" | ", parts);
    }

    private UpgradeNodeVisualState GetVisualState(UpgradeNodeDataAsset node)
    {
        if (m_Module.HasApplied(node.NodeGuid))
            return UpgradeNodeVisualState.Applied;

        string reason;
        if (m_Module.CanUpgradeSilently(node.NodeGuid, out reason))
            return UpgradeNodeVisualState.Available;

        if (m_Module.ArePrerequisitesMetSilently(node.NodeGuid))
            return UpgradeNodeVisualState.Blocked;

        return UpgradeNodeVisualState.Locked;
    }

    private Vector2 GetCenterInContent(RectTransform target)
    {
        Vector3[] corners = new Vector3[4];
        target.GetWorldCorners(corners);

        Vector3 worldCenter = (corners[0] + corners[2]) * 0.5f;
        Vector3 localCenter = m_Content.InverseTransformPoint(worldCenter);

        return new Vector2(localCenter.x, localCenter.y);
    }

    private void ResetScrollToDefault()
    {
        if (m_ScrollRect == null)
            return;

        m_ScrollRect.horizontalNormalizedPosition = 0f;
        m_ScrollRect.verticalNormalizedPosition = 1f;
    }

    //-----------------------------------
    // Tree Utilities
    //-----------------------------------
    private static List<UpgradeNodeDataAsset> GetStartNodes(DataAssetUpgradeTree tree)
    {
        List<UpgradeNodeDataAsset> starts = new List<UpgradeNodeDataAsset>(16);

        if (tree.m_EntryNodes != null && tree.m_EntryNodes.Count > 0)
        {
            int count = tree.m_EntryNodes.Count;
            for (int i = 0; i < count; i++)
            {
                UpgradeNodeDataAsset node = tree.m_EntryNodes[i];
                if (node != null && !starts.Contains(node))
                    starts.Add(node);
            }

            return starts;
        }

        if (tree.m_AllNodes == null)
            return starts;

        int nodeCount = tree.m_AllNodes.Count;
        for (int i = 0; i < nodeCount; i++)
        {
            UpgradeNodeDataAsset node = tree.m_AllNodes[i];
            if (node == null)
                continue;

            if (node.m_Prerequisites == null || node.m_Prerequisites.Count == 0)
                starts.Add(node);
        }

        return starts;
    }

    private static List<UpgradeNodeDataAsset> CollectReachable(DataAssetUpgradeTree tree, List<UpgradeNodeDataAsset> starts)
    {
        List<UpgradeNodeDataAsset> result = new List<UpgradeNodeDataAsset>(256);
        Queue<UpgradeNodeDataAsset> queue = new Queue<UpgradeNodeDataAsset>(64);
        HashSet<UpgradeNodeDataAsset> visited = new HashSet<UpgradeNodeDataAsset>();

        int startCount = starts.Count;
        for (int i = 0; i < startCount; i++)
        {
            UpgradeNodeDataAsset node = starts[i];
            if (node == null)
                continue;

            if (visited.Add(node))
                queue.Enqueue(node);
        }

        while (queue.Count > 0)
        {
            UpgradeNodeDataAsset node = queue.Dequeue();
            result.Add(node);

            List<UpgradeNodeDataAsset> children = tree.GetChildren(node);
            if (children == null)
                continue;

            int childCount = children.Count;
            for (int i = 0; i < childCount; i++)
            {
                UpgradeNodeDataAsset child = children[i];
                if (child == null)
                    continue;

                if (visited.Add(child))
                    queue.Enqueue(child);
            }
        }

        return result;
    }

    private static Dictionary<UpgradeNodeDataAsset, int> BuildOrderIndex(DataAssetUpgradeTree tree)
    {
        Dictionary<UpgradeNodeDataAsset, int> map = new Dictionary<UpgradeNodeDataAsset, int>(256);

        if (tree.m_AllNodes == null)
            return map;

        int count = tree.m_AllNodes.Count;
        for (int i = 0; i < count; i++)
        {
            UpgradeNodeDataAsset node = tree.m_AllNodes[i];
            if (node == null)
                continue;

            if (!map.ContainsKey(node))
                map.Add(node, i);
        }

        return map;
    }

    private static List<List<UpgradeNodeDataAsset>> BuildTopoLayers(
        List<UpgradeNodeDataAsset> nodes,
        Dictionary<UpgradeNodeDataAsset, int> orderIndex,
        out Dictionary<UpgradeNodeDataAsset, int> depthByNode)
    {
        depthByNode = new Dictionary<UpgradeNodeDataAsset, int>(nodes.Count);

        HashSet<UpgradeNodeDataAsset> nodeSet = new HashSet<UpgradeNodeDataAsset>(nodes);
        Dictionary<UpgradeNodeDataAsset, int> indegree = new Dictionary<UpgradeNodeDataAsset, int>(nodes.Count);
        Dictionary<UpgradeNodeDataAsset, List<UpgradeNodeDataAsset>> childrenMap =
            new Dictionary<UpgradeNodeDataAsset, List<UpgradeNodeDataAsset>>(nodes.Count);

        int nodeCount = nodes.Count;
        for (int i = 0; i < nodeCount; i++)
        {
            UpgradeNodeDataAsset node = nodes[i];
            int deg = 0;

            if (node.m_Prerequisites != null)
            {
                int preCount = node.m_Prerequisites.Count;
                for (int p = 0; p < preCount; p++)
                {
                    UpgradeNodeDataAsset parent = node.m_Prerequisites[p];
                    if (parent == null || !nodeSet.Contains(parent))
                        continue;

                    deg++;

                    List<UpgradeNodeDataAsset> children;
                    if (!childrenMap.TryGetValue(parent, out children))
                    {
                        children = new List<UpgradeNodeDataAsset>(4);
                        childrenMap.Add(parent, children);
                    }

                    if (!children.Contains(node))
                        children.Add(node);
                }
            }

            indegree[node] = deg;
        }

        List<UpgradeNodeDataAsset> zeros = new List<UpgradeNodeDataAsset>(64);
        foreach (KeyValuePair<UpgradeNodeDataAsset, int> kv in indegree)
        {
            if (kv.Value == 0)
                zeros.Add(kv.Key);
        }

        zeros.Sort((a, b) => GetOrder(orderIndex, a).CompareTo(GetOrder(orderIndex, b)));

        Queue<UpgradeNodeDataAsset> queue = new Queue<UpgradeNodeDataAsset>(zeros.Count);
        int zeroCount = zeros.Count;
        for (int i = 0; i < zeroCount; i++)
            queue.Enqueue(zeros[i]);

        List<List<UpgradeNodeDataAsset>> layers = new List<List<UpgradeNodeDataAsset>>();
        int processed = 0;

        while (queue.Count > 0)
        {
            UpgradeNodeDataAsset node = queue.Dequeue();

            int depth = 0;
            if (node.m_Prerequisites != null)
            {
                int preCount = node.m_Prerequisites.Count;
                for (int p = 0; p < preCount; p++)
                {
                    UpgradeNodeDataAsset pre = node.m_Prerequisites[p];
                    int pd;
                    if (pre != null && depthByNode.TryGetValue(pre, out pd))
                    {
                        if (pd + 1 > depth)
                            depth = pd + 1;
                    }
                }
            }

            depthByNode[node] = depth;

            while (layers.Count <= depth)
                layers.Add(new List<UpgradeNodeDataAsset>());

            layers[depth].Add(node);
            processed++;

            List<UpgradeNodeDataAsset> children;
            if (!childrenMap.TryGetValue(node, out children))
                continue;

            children.Sort((a, b) => GetOrder(orderIndex, a).CompareTo(GetOrder(orderIndex, b)));

            int childCount = children.Count;
            for (int i = 0; i < childCount; i++)
            {
                UpgradeNodeDataAsset child = children[i];
                indegree[child] = indegree[child] - 1;

                if (indegree[child] == 0)
                    queue.Enqueue(child);
            }
        }

        if (processed < nodes.Count)
        {
            List<UpgradeNodeDataAsset> leftovers = new List<UpgradeNodeDataAsset>();

            for (int i = 0; i < nodeCount; i++)
            {
                UpgradeNodeDataAsset node = nodes[i];
                if (!depthByNode.ContainsKey(node))
                    leftovers.Add(node);
            }

            leftovers.Sort((a, b) => GetOrder(orderIndex, a).CompareTo(GetOrder(orderIndex, b)));

            int depth = layers.Count;
            layers.Add(new List<UpgradeNodeDataAsset>());

            int leftCount = leftovers.Count;
            for (int i = 0; i < leftCount; i++)
                layers[depth].Add(leftovers[i]);
        }

        return layers;
    }

    private static int GetOrder(Dictionary<UpgradeNodeDataAsset, int> orderIndex, UpgradeNodeDataAsset node)
    {
        int order;
        if (orderIndex != null && orderIndex.TryGetValue(node, out order))
            return order;

        return int.MaxValue;
    }

    private static readonly Vector2 TOP_LEFT = new Vector2(0f, 1f);

    private void ApplyTopLeftRect(RectTransform rt, Vector2 size)
    {
        if (rt == null)
            return;

        rt.anchorMin = TOP_LEFT;
        rt.anchorMax = TOP_LEFT;
        rt.pivot = TOP_LEFT;
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = size;
    }

    private Vector2 GetPointInRectSpace(RectTransform target, RectTransform targetSpace, Vector2 normalizedPoint)
    {
        Vector2 size = target.rect.size;

        Vector3 localPoint = new Vector3(
            (normalizedPoint.x - target.pivot.x) * size.x,
            (normalizedPoint.y - target.pivot.y) * size.y,
            0f
        );

        Vector3 worldPoint = target.TransformPoint(localPoint);
        Vector3 localInTargetSpace = targetSpace.InverseTransformPoint(worldPoint);
        return new Vector2(localInTargetSpace.x, localInTargetSpace.y);
    }
}