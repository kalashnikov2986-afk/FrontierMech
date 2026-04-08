//-----------------------------------
// UpgradeTreePreviewGraphView (Read-Only DAG Preview)
// - Relation source of truth: node.m_Prerequisites
// - Children derived from tree.BuildCache() / tree.GetChildren()
// - Auto layout by topological depth (multi-parents supported)
// - Right mouse pan + grid background
//-----------------------------------
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

public class UpgradeTreePreviewGraphView : GraphView
{
    private readonly EditorWindow m_Window;

    private DataAssetUpgradeTree m_Tree;

    private readonly Dictionary<UpgradeNodeDataAsset, UpgradeNodePreviewView> m_NodeToView =
        new Dictionary<UpgradeNodeDataAsset, UpgradeNodePreviewView>(256);

    public UpgradeTreePreviewGraphView(EditorWindow window)
    {
        m_Window = window;

        // Grid background
        GridBackground grid = new GridBackground();
        Insert(0, grid);
        grid.StretchToParentSize();

        // Zoom
        SetupZoom(ContentZoomer.DefaultMinScale, ContentZoomer.DefaultMaxScale);

        // Right mouse pan
        this.AddManipulator(new RightMousePanManipulator(this));

        // Read-only: no context menu, no graphViewChanged, no selection dragger, no rectangle selector
        graphViewChanged = null;
    }

    public void Populate(DataAssetUpgradeTree tree)
    {
        m_Tree = tree;

        DeleteElements(graphElements);
        m_NodeToView.Clear();

        if (m_Tree == null)
            return;

        // build reverse children cache from prerequisites
        m_Tree.BuildCache();

        // Step 1) determine start nodes
        List<UpgradeNodeDataAsset> starts = GetStartNodes(m_Tree);

        // Step 2) collect reachable nodes from starts via children cache
        List<UpgradeNodeDataAsset> nodes = CollectReachable(m_Tree, starts);

        if (nodes.Count == 0)
            return;

        // stable ordering index (prefer m_AllNodes order)
        Dictionary<UpgradeNodeDataAsset, int> orderIndex = BuildOrderIndex(m_Tree);

        // Step 3) topological depth layers
        Dictionary<UpgradeNodeDataAsset, int> depthByNode;
        List<List<UpgradeNodeDataAsset>> layers = BuildTopoLayers(nodes, orderIndex, out depthByNode);

        // Step 4) create node views & layout
        const float nodeW = 280f;
        const float nodeH = 120f;
        const float xGap = 80f;
        const float yGap = 90f;

        for (int depth = 0; depth < layers.Count; depth++)
        {
            List<UpgradeNodeDataAsset> row = layers[depth];
            for (int i = 0; i < row.Count; i++)
            {
                UpgradeNodeDataAsset node = row[i];
                if (node == null) continue;

                UpgradeNodePreviewView view = new UpgradeNodePreviewView(node);
                AddElement(view);

                float x = i * (nodeW + xGap);
                float y = depth * (nodeH + yGap);

                view.SetPosition(new Rect(new Vector2(x, y), new Vector2(nodeW, nodeH)));
                m_NodeToView.Add(node, view);
            }
        }

        // Step 5) create edges: prerequisite -> node
        for (int i = 0; i < nodes.Count; i++)
        {
            UpgradeNodeDataAsset child = nodes[i];
            if (child == null) continue;
            if (!m_NodeToView.TryGetValue(child, out UpgradeNodePreviewView childView))
                continue;

            List<UpgradeNodeDataAsset> pres = child.m_Prerequisites;
            if (pres == null || pres.Count == 0)
                continue;

            for (int p = 0; p < pres.Count; p++)
            {
                UpgradeNodeDataAsset parent = pres[p];
                if (parent == null) continue;

                if (!m_NodeToView.TryGetValue(parent, out UpgradeNodePreviewView parentView))
                    continue;

                Edge e = parentView.Output.ConnectTo(childView.Input);
                AddElement(e);
            }
        }

        FrameAll();
    }

    // -----------------------------
    // Start nodes:
    // - If EntryNodes provided => use them
    // - Else derive: nodes with no prerequisites
    // -----------------------------
    private static List<UpgradeNodeDataAsset> GetStartNodes(DataAssetUpgradeTree tree)
    {
        List<UpgradeNodeDataAsset> starts = new List<UpgradeNodeDataAsset>(16);

        if (tree.m_EntryNodes != null && tree.m_EntryNodes.Count > 0)
        {
            for (int i = 0; i < tree.m_EntryNodes.Count; i++)
            {
                UpgradeNodeDataAsset n = tree.m_EntryNodes[i];
                if (n != null && !starts.Contains(n))
                    starts.Add(n);
            }
            return starts;
        }

        if (tree.m_AllNodes == null)
            return starts;

        for (int i = 0; i < tree.m_AllNodes.Count; i++)
        {
            UpgradeNodeDataAsset n = tree.m_AllNodes[i];
            if (n == null) continue;

            if (n.m_Prerequisites == null || n.m_Prerequisites.Count == 0)
                starts.Add(n);
        }

        return starts;
    }

    // -----------------------------
    // Collect reachable nodes from starts using tree.GetChildren()
    // -----------------------------
    private static List<UpgradeNodeDataAsset> CollectReachable(DataAssetUpgradeTree tree, List<UpgradeNodeDataAsset> starts)
    {
        List<UpgradeNodeDataAsset> result = new List<UpgradeNodeDataAsset>(256);
        if (starts == null || starts.Count == 0)
            return result;

        Queue<UpgradeNodeDataAsset> q = new Queue<UpgradeNodeDataAsset>(starts.Count);
        HashSet<UpgradeNodeDataAsset> visited = new HashSet<UpgradeNodeDataAsset>();

        for (int i = 0; i < starts.Count; i++)
        {
            UpgradeNodeDataAsset s = starts[i];
            if (s == null) continue;
            if (visited.Add(s))
                q.Enqueue(s);
        }

        while (q.Count > 0)
        {
            UpgradeNodeDataAsset n = q.Dequeue();
            result.Add(n);

            List<UpgradeNodeDataAsset> children = tree.GetChildren(n);
            if (children == null || children.Count == 0)
                continue;

            for (int i = 0; i < children.Count; i++)
            {
                UpgradeNodeDataAsset c = children[i];
                if (c == null) continue;

                if (visited.Add(c))
                    q.Enqueue(c);
            }
        }

        return result;
    }

    private static Dictionary<UpgradeNodeDataAsset, int> BuildOrderIndex(DataAssetUpgradeTree tree)
    {
        Dictionary<UpgradeNodeDataAsset, int> map = new Dictionary<UpgradeNodeDataAsset, int>(256);
        if (tree.m_AllNodes == null)
            return map;

        for (int i = 0; i < tree.m_AllNodes.Count; i++)
        {
            UpgradeNodeDataAsset n = tree.m_AllNodes[i];
            if (n == null) continue;
            if (!map.ContainsKey(n))
                map.Add(n, i);
        }
        return map;
    }

    // -----------------------------
    // Build topological layers by depth (supports multi-parents)
    // Depth = max(parentDepth) + 1
    // Cycle tolerant: remaining nodes placed at last layer
    // -----------------------------
    private static List<List<UpgradeNodeDataAsset>> BuildTopoLayers(
        List<UpgradeNodeDataAsset> nodes,
        Dictionary<UpgradeNodeDataAsset, int> orderIndex,
        out Dictionary<UpgradeNodeDataAsset, int> depthByNode)
    {
        depthByNode = new Dictionary<UpgradeNodeDataAsset, int>(nodes.Count);

        // indegree within the reachable set
        HashSet<UpgradeNodeDataAsset> set = new HashSet<UpgradeNodeDataAsset>(nodes);
        Dictionary<UpgradeNodeDataAsset, int> indeg = new Dictionary<UpgradeNodeDataAsset, int>(nodes.Count);

        for (int i = 0; i < nodes.Count; i++)
        {
            UpgradeNodeDataAsset n = nodes[i];
            if (n == null) continue;

            int d = 0;
            List<UpgradeNodeDataAsset> pres = n.m_Prerequisites;
            if (pres != null)
            {
                for (int p = 0; p < pres.Count; p++)
                {
                    if (pres[p] != null && set.Contains(pres[p]))
                        d++;
                }
            }
            indeg[n] = d;
        }

        // queue init: indeg==0, stable order
        List<UpgradeNodeDataAsset> zero = new List<UpgradeNodeDataAsset>(64);
        foreach (KeyValuePair<UpgradeNodeDataAsset, int> kv in indeg)
        {
            if (kv.Value == 0 && kv.Key != null)
                zero.Add(kv.Key);
        }
        zero.Sort((a, b) => GetOrder(orderIndex, a).CompareTo(GetOrder(orderIndex, b)));

        Queue<UpgradeNodeDataAsset> q = new Queue<UpgradeNodeDataAsset>(zero.Count);
        for (int i = 0; i < zero.Count; i++)
            q.Enqueue(zero[i]);

        // Build parent->children adjacency from prerequisites (local)
        Dictionary<UpgradeNodeDataAsset, List<UpgradeNodeDataAsset>> children = new Dictionary<UpgradeNodeDataAsset, List<UpgradeNodeDataAsset>>(nodes.Count);
        for (int i = 0; i < nodes.Count; i++)
        {
            UpgradeNodeDataAsset child = nodes[i];
            if (child == null) continue;

            List<UpgradeNodeDataAsset> pres = child.m_Prerequisites;
            if (pres == null) continue;

            for (int p = 0; p < pres.Count; p++)
            {
                UpgradeNodeDataAsset parent = pres[p];
                if (parent == null) continue;
                if (!set.Contains(parent)) continue;

                if (!children.TryGetValue(parent, out List<UpgradeNodeDataAsset> list))
                {
                    list = new List<UpgradeNodeDataAsset>(4);
                    children.Add(parent, list);
                }
                if (!list.Contains(child))
                    list.Add(child);
            }
        }

        // Kahn + depth DP
        List<List<UpgradeNodeDataAsset>> layers = new List<List<UpgradeNodeDataAsset>>();
        int processed = 0;

        while (q.Count > 0)
        {
            UpgradeNodeDataAsset n = q.Dequeue();
            if (n == null) continue;

            // compute depth
            int depth = 0;
            List<UpgradeNodeDataAsset> pres = n.m_Prerequisites;
            if (pres != null)
            {
                for (int p = 0; p < pres.Count; p++)
                {
                    UpgradeNodeDataAsset pre = pres[p];
                    if (pre == null) continue;
                    if (!depthByNode.TryGetValue(pre, out int pd))
                        continue;
                    if (pd + 1 > depth) depth = pd + 1;
                }
            }

            depthByNode[n] = depth;

            while (layers.Count <= depth)
                layers.Add(new List<UpgradeNodeDataAsset>());

            layers[depth].Add(n);
            processed++;

            // relax children
            if (children.TryGetValue(n, out List<UpgradeNodeDataAsset> childs))
            {
                // stable: sort children too
                childs.Sort((a, b) => GetOrder(orderIndex, a).CompareTo(GetOrder(orderIndex, b)));

                for (int i = 0; i < childs.Count; i++)
                {
                    UpgradeNodeDataAsset c = childs[i];
                    if (c == null) continue;

                    indeg[c] = indeg[c] - 1;
                    if (indeg[c] == 0)
                        q.Enqueue(c);
                }
            }
        }

        // Cycle fallback: any leftover nodes go to last layer
        if (processed < nodes.Count)
        {
            List<UpgradeNodeDataAsset> leftovers = new List<UpgradeNodeDataAsset>();
            for (int i = 0; i < nodes.Count; i++)
            {
                UpgradeNodeDataAsset n = nodes[i];
                if (n == null) continue;
                if (!depthByNode.ContainsKey(n))
                    leftovers.Add(n);
            }

            leftovers.Sort((a, b) => GetOrder(orderIndex, a).CompareTo(GetOrder(orderIndex, b)));

            int depth = layers.Count; // new last layer
            layers.Add(new List<UpgradeNodeDataAsset>());
            for (int i = 0; i < leftovers.Count; i++)
                layers[depth].Add(leftovers[i]);
        }

        return layers;
    }

    private static int GetOrder(Dictionary<UpgradeNodeDataAsset, int> orderIndex, UpgradeNodeDataAsset n)
    {
        if (n == null) return int.MaxValue;
        if (orderIndex != null && orderIndex.TryGetValue(n, out int idx))
            return idx;
        return int.MaxValue - 1;
    }

    // -------------------------------
    // Right Mouse Pan Manipulator
    // -------------------------------
    private class RightMousePanManipulator : MouseManipulator
    {
        private readonly GraphView m_View;
        private bool m_Active;
        private Vector2 m_StartMouse;
        private Vector3 m_StartPos;
        private Vector3 m_StartScale;

        public RightMousePanManipulator(GraphView view)
        {
            m_View = view;
            activators.Add(new ManipulatorActivationFilter { button = MouseButton.RightMouse });
            activators.Add(new ManipulatorActivationFilter { button = MouseButton.LeftMouse });
        }

        protected override void RegisterCallbacksOnTarget()
        {
            target.RegisterCallback<MouseDownEvent>(OnMouseDown);
            target.RegisterCallback<MouseMoveEvent>(OnMouseMove);
            target.RegisterCallback<MouseUpEvent>(OnMouseUp);
        }

        protected override void UnregisterCallbacksFromTarget()
        {
            target.UnregisterCallback<MouseDownEvent>(OnMouseDown);
            target.UnregisterCallback<MouseMoveEvent>(OnMouseMove);
            target.UnregisterCallback<MouseUpEvent>(OnMouseUp);
        }

        private void OnMouseDown(MouseDownEvent evt)
        {
            if (!CanStartManipulation(evt))
                return;

            // ✅ 仅当点在空白处（非 Node/Port/Edge 等 GraphElement）才启动平移
            if (target.panel != null)
            {
                VisualElement picked = target.panel.Pick(evt.mousePosition); // mousePosition 是 panel 坐标
                if (IsOnGraphElement(picked))
                    return;
            }

            m_Active = true;
            m_StartMouse = evt.mousePosition;
            // 修复：使用 resolvedStyle.translate 替代过时的 position
            m_StartPos = new Vector3(
                m_View.viewTransform is VisualElement ve ? ve.resolvedStyle.translate.x : 0f,
                m_View.viewTransform is VisualElement ve2 ? ve2.resolvedStyle.translate.y : 0f,
                0f
            );
            //if(m_View.viewTransform is VisualElement)
            //{
            //    VisualElement ve = (VisualElement)m_View.viewTransform);
            //}
            
            m_StartScale = m_View.viewTransform.scale;

            //m_StartPos = m_View.viewTransform.position;
            //m_StartScale = m_View.viewTransform.scale;

            target.CaptureMouse();
            evt.StopImmediatePropagation();
        }
        private static bool IsOnGraphElement(VisualElement ve)
        {
            while (ve != null)
            {
                if (ve is GraphElement)
                    return true;
                ve = ve.parent;
            }
            return false;
        }
        private void OnMouseMove(MouseMoveEvent evt)
        {
            if (!m_Active || !target.HasMouseCapture())
                return;

            Vector2 delta = evt.mousePosition - m_StartMouse;

            Vector3 newPos = m_StartPos + new Vector3(delta.x, delta.y, 0f);
            m_View.UpdateViewTransform(newPos, m_StartScale);

            evt.StopImmediatePropagation();
        }

        private void OnMouseUp(MouseUpEvent evt)
        {
            if (!m_Active || !CanStopManipulation(evt))
                return;

            m_Active = false;
            if (target.HasMouseCapture())
                target.ReleaseMouse();

            evt.StopImmediatePropagation();
        }
    }
}
