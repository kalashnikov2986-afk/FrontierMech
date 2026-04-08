// DependencyListerWindow.cs
// 放置路径：Assets/Editor/DependencyListerWindow.cs

using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

//-----------------------------------
// PrefabDependencyBrowser
// - 用途：扫描当前选中的资源（不限 Prefab），列出其依赖并支持一键选中/导出
// - 视图：平铺 / 树状
// - 高亮：路径包含子串显示绿色，否则红色
// - 引用来源：在每个依赖资源下方显示“谁引用了我”
//   * Prefab/Scene： GameObject路径 > 组件类型 : 字段
//   * 其它资产：     资产文件名(或对象名) > 对象类型 : 字段
//-----------------------------------
public class PrefabDependencyBrowser : EditorWindow
{
    //-----------------------------------
    // 数据结构（平铺）
    //-----------------------------------
    [Serializable]
    private class AssetEntry
    {
        public string m_Path;                 // 资源路径
        public UnityEngine.Object m_Object;   // 资源对象
        public string m_TypeName;             // 类型名称

        // 新增：记录“谁引用了我”（可能多处，用换行/分号拼接）
        public string m_ReferencerInfo;
    }

    private class TypeBucket
    {
        public string m_Title;
        public List<AssetEntry> m_Items = new List<AssetEntry>();
        public bool m_Foldout = true;
    }

    //-----------------------------------
    // 数据结构（树状）
    //-----------------------------------
    [Serializable]
    private class TreeNode
    {
        public string m_Path;
        public UnityEngine.Object m_Object;
        public string m_TypeName;
        public List<TreeNode> m_Children = new List<TreeNode>();
        public bool m_IsCycle = false;
        public bool m_Foldout = true;
    }

    //-----------------------------------
    // 成员变量
    //-----------------------------------
    private Vector2 m_Scroll;
    private readonly List<string> m_SelectedAssetPaths = new List<string>();
    private readonly Dictionary<string, AssetEntry> m_AllAssets = new Dictionary<string, AssetEntry>();
    private readonly List<TypeBucket> m_Buckets = new List<TypeBucket>();
    private readonly List<TreeNode> m_TreeRoots = new List<TreeNode>();

    // 过滤项
    private bool m_ExcludeScripts = true;
    private bool m_ExcludePackages = true;
    private bool m_ExcludeBuiltIn = true;
    private bool m_OnlyNonPrefab = false;

    // 统计
    private int m_TotalCount = 0;

    // 高亮
    private string m_HighlightPath = "Assets/GameRes";

    // 视图模式
    private enum ViewMode { Flat, Tree }
    private ViewMode m_ViewMode = ViewMode.Flat;

    // 树状设置
    private int m_MaxTreeDepth = 5;
    private bool m_ShowRootAssetRow = true;

    //-----------------------------------
    // 菜单与窗口
    //-----------------------------------
    [MenuItem("Tools/Art/Prefab Dependency Browser")]
    public static void OpenWindow()
    {
        PrefabDependencyBrowser window = GetWindow<PrefabDependencyBrowser>("Prefab Dependencies");
        window.minSize = new Vector2(760, 520);
        window.Focus();
    }

    //-----------------------------------
    // OnGUI
    //-----------------------------------
    private void OnGUI()
    {
        DrawHeader();
        EditorGUILayout.Space(6);
        DrawSelectionHint();
        EditorGUILayout.Space(4);

        EditorGUILayout.LabelField("高亮路径包含（命中绿色 / 否则红色）", EditorStyles.boldLabel);
        string highlightNew = EditorGUILayout.TextField(m_HighlightPath);
        if (!string.Equals(highlightNew, m_HighlightPath, StringComparison.Ordinal))
        {
            m_HighlightPath = highlightNew.Replace("\\", "/").Trim();
        }

        EditorGUILayout.Space(6);

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("视图：", GUILayout.Width(40));
        ViewMode newMode = (ViewMode)EditorGUILayout.EnumPopup(m_ViewMode, GUILayout.Width(120));
        if (newMode != m_ViewMode) m_ViewMode = newMode;

        GUILayout.FlexibleSpace();
        using (new EditorGUI.DisabledScope(m_ViewMode != ViewMode.Tree))
        {
            EditorGUILayout.LabelField("Max Depth", GUILayout.Width(70));
            int newDepth = EditorGUILayout.IntField(m_MaxTreeDepth, GUILayout.Width(50));
            if (newDepth != m_MaxTreeDepth) m_MaxTreeDepth = Mathf.Max(1, newDepth);

            m_ShowRootAssetRow = EditorGUILayout.ToggleLeft("显示根自身行", m_ShowRootAssetRow, GUILayout.Width(120));
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(4);
        DrawFiltersBar();
        EditorGUILayout.Space(6);

        if (GUILayout.Button("Scan (从当前 Project 选择的资源)", GUILayout.Height(28)))
        {
            ScanFromCurrentSelection();
        }

        EditorGUILayout.Space(8);
        DrawSummaryBar();
        EditorGUILayout.Space(6);

        if (m_ViewMode == ViewMode.Flat)
        {
            DrawBuckets();
            if (GUILayout.Button("导出 引用字段 CSV…", GUILayout.Height(22)))
            {
                string savePath = EditorUtility.SaveFilePanel("导出引用字段清单 (CSV)", Application.dataPath, "DependencyReferenceHits.csv", "csv");
                if (!string.IsNullOrEmpty(savePath))
                {
                    ExportCsvWithReferences(savePath);
                }
            }
        }
        else
        {
            DrawTreeView();
        }

        EditorGUILayout.Space(8);
        DrawFooterActions();
    }

    //-----------------------------------
    // 顶部说明
    //-----------------------------------
    private void DrawHeader()
    {
        EditorGUILayout.HelpBox(
            "在 Project 里选中任意资源（Prefab / Scene / Material / Controller / Clip / ScriptableObject 等），点击 Scan。\n" +
            "平铺视图：类型分组列出所有依赖，并在每条资源下显示“引用来源”。\n" +
            "树状视图：以缩进方式显示“直接依赖链”。\n" +
            "引用来源格式：\n" +
            " - Prefab/Scene： GameObject路径 > 组件类型 : 字段\n" +
            " - 其它资产：   资产文件名(或对象名) > 对象类型 : 字段",
            MessageType.Info);
    }

    //-----------------------------------
    // 当前选择提示
    //-----------------------------------
    private void DrawSelectionHint()
    {
        List<string> preview = GetCurrentSelectedAssetPaths();
        string label = "已选择资源数量：" + preview.Count;
        EditorGUILayout.LabelField(label, EditorStyles.boldLabel);

        if (preview.Count > 0)
        {
            using (new EditorGUI.IndentLevelScope())
            {
                for (int i = 0; i < preview.Count && i < 5; i++)
                    EditorGUILayout.LabelField("- " + preview[i]);
                if (preview.Count > 5)
                    EditorGUILayout.LabelField("...（共 " + preview.Count + " 项）");
            }
        }
    }

    //-----------------------------------
    // 过滤栏
    //-----------------------------------
    private void DrawFiltersBar()
    {
        EditorGUILayout.BeginHorizontal();
        m_ExcludeScripts = EditorGUILayout.ToggleLeft("排除 Scripts(.cs)", m_ExcludeScripts, GUILayout.Width(150));
        m_ExcludePackages = EditorGUILayout.ToggleLeft("排除 Packages/", m_ExcludePackages, GUILayout.Width(150));
        m_ExcludeBuiltIn = EditorGUILayout.ToggleLeft("排除内置资源", m_ExcludeBuiltIn, GUILayout.Width(150));
        m_OnlyNonPrefab = EditorGUILayout.ToggleLeft("仅非 Prefab", m_OnlyNonPrefab, GUILayout.Width(120));
        EditorGUILayout.EndHorizontal();
    }

    //-----------------------------------
    // 扫描按钮下方统计
    //-----------------------------------
    private void DrawSummaryBar()
    {
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("依赖资源总数（过滤后）：" + m_TotalCount, EditorStyles.boldLabel);
        GUILayout.FlexibleSpace();
        if (GUILayout.Button("全选（在 Project）", GUILayout.Height(22))) SelectAllInProject();
        if (GUILayout.Button("复制路径到剪贴板", GUILayout.Height(22))) CopyAllPathsToClipboard();
        if (GUILayout.Button("导出 CSV...", GUILayout.Height(22))) ExportCsv();
        EditorGUILayout.EndHorizontal();
    }

    //-----------------------------------
    // 平铺视图绘制
    //-----------------------------------
    private void DrawBuckets()
    {
        m_Scroll = EditorGUILayout.BeginScrollView(m_Scroll);
        foreach (var bucket in m_Buckets)
        {
            if (bucket.m_Items.Count == 0) continue;

            bucket.m_Foldout = EditorGUILayout.Foldout(bucket.m_Foldout, $"{bucket.m_Title} ({bucket.m_Items.Count})", true);
            if (!bucket.m_Foldout) continue;

            using (new EditorGUI.IndentLevelScope())
            {
                foreach (var entry in bucket.m_Items)
                {
                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.ObjectField(entry.m_Object, typeof(UnityEngine.Object), false);
                    GUILayout.Label(entry.m_TypeName, GUILayout.Width(180));
                    if (GUILayout.Button("Ping", GUILayout.Width(60)))
                        EditorGUIUtility.PingObject(entry.m_Object);
                    EditorGUILayout.EndHorizontal();

                    // 路径着色
                    bool matched = IsHighlightMatched(entry.m_Path);
                    Color prev = GUI.contentColor;
                    GUI.contentColor = matched ? Color.green : Color.red;
                    EditorGUILayout.LabelField("    " + entry.m_Path, EditorStyles.miniLabel);
                    GUI.contentColor = prev;

                    // 引用来源（可能多处，换行显示）
                    if (!string.IsNullOrEmpty(entry.m_ReferencerInfo))
                    {
                        using (new EditorGUI.IndentLevelScope())
                        {
                            foreach (var line in entry.m_ReferencerInfo.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries))
                                EditorGUILayout.LabelField("→ " + line, EditorStyles.miniLabel);
                        }
                    }

                    EditorGUILayout.Space(10);
                }
            }

            EditorGUILayout.Space(6);
        }
        EditorGUILayout.EndScrollView();
    }

    //-----------------------------------
    // 树状视图绘制
    //-----------------------------------
    private void DrawTreeView()
    {
        m_Scroll = EditorGUILayout.BeginScrollView(m_Scroll);

        if (m_TreeRoots.Count == 0)
        {
            EditorGUILayout.HelpBox("树状数据为空。请先选择资源并点击 Scan。", MessageType.Info);
            EditorGUILayout.EndScrollView();
            return;
        }

        foreach (var root in m_TreeRoots)
        {
            if (root == null) continue;

            root.m_Foldout = EditorGUILayout.Foldout(root.m_Foldout, "Root: " + root.m_Path, true);
            if (!root.m_Foldout) continue;

            using (new EditorGUI.IndentLevelScope())
            {
                if (m_ShowRootAssetRow)
                {
                    DrawTreeNodeRow(root, 0);
                    EditorGUILayout.Space(6);
                }
                foreach (var child in root.m_Children)
                    DrawTreeNodeRecursive(child, 1);
            }
            EditorGUILayout.Space(8);
        }
        EditorGUILayout.EndScrollView();
    }

    private void DrawTreeNodeRecursive(TreeNode node, int depth)
    {
        DrawTreeNodeRow(node, depth);
        EditorGUILayout.Space(6);

        if (node.m_IsCycle) return;
        foreach (var child in node.m_Children)
            DrawTreeNodeRecursive(child, depth + 1);
    }

    private void DrawTreeNodeRow(TreeNode node, int depth)
    {
        using (new EditorGUI.IndentLevelScope(depth))
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.ObjectField(node.m_Object, typeof(UnityEngine.Object), false);
            GUILayout.Label(node.m_TypeName + (node.m_IsCycle ? "  (循环引用停止)" : ""), GUILayout.Width(260));
            if (GUILayout.Button("Ping", GUILayout.Width(60)))
                EditorGUIUtility.PingObject(node.m_Object);
            EditorGUILayout.EndHorizontal();

            bool matched = IsHighlightMatched(node.m_Path);
            Color prev = GUI.contentColor;
            GUI.contentColor = matched ? Color.green : Color.red;
            EditorGUILayout.LabelField("    " + node.m_Path, EditorStyles.miniLabel);
            GUI.contentColor = prev;
        }
    }

    private bool IsHighlightMatched(string path)
    {
        if (string.IsNullOrEmpty(path) || string.IsNullOrEmpty(m_HighlightPath)) return false;
        return path.Replace("\\", "/").IndexOf(m_HighlightPath, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    //-----------------------------------
    // 扫描入口
    //-----------------------------------
    private void ScanFromCurrentSelection()
    {
        m_SelectedAssetPaths.Clear();
        m_SelectedAssetPaths.AddRange(GetCurrentSelectedAssetPaths());
        if (m_SelectedAssetPaths.Count == 0)
        {
            EditorUtility.DisplayDialog("提示", "请先在 Project 里选中一个或多个资源。", "OK");
            return;
        }

        BuildDependencyList(m_SelectedAssetPaths);
        BuildDependencyTrees(m_SelectedAssetPaths);

        // 扫描“引用来源”
        // 说明：对每个被选中的“根资产”都做一次“谁在它内部引用了哪些依赖”的扫描
        foreach (var path in m_SelectedAssetPaths)
        {
            string ext = Path.GetExtension(path).ToLowerInvariant();
            if (ext == ".prefab")
                ScanReferencesInPrefab(path);
            else if (ext == ".unity")
                ScanReferencesInScene(path);
            else
                ScanReferencesInGenericAsset(path);
        }
    }

    private List<string> GetCurrentSelectedAssetPaths()
    {
        List<string> result = new List<string>();
        foreach (var obj in Selection.objects)
        {
            string p = AssetDatabase.GetAssetPath(obj);
            if (!string.IsNullOrEmpty(p) && ShouldIncludePath(p))
                result.Add(p);
        }
        return result;
    }

    //-----------------------------------
    // 构建依赖清单（平铺）
    //-----------------------------------
    private void BuildDependencyList(List<string> rootPaths)
    {
        m_AllAssets.Clear();
        m_Buckets.Clear();

        string[] deps = AssetDatabase.GetDependencies(rootPaths.ToArray(), true);
        HashSet<string> added = new HashSet<string>();

        foreach (var path in deps)
        {
            if (!ShouldIncludePath(path)) continue;
            if (added.Contains(path)) continue;
            added.Add(path);

            UnityEngine.Object obj = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path);
            if (obj == null) continue;

            AssetEntry entry = new AssetEntry
            {
                m_Path = path,
                m_Object = obj,
                m_TypeName = obj.GetType().Name,
                m_ReferencerInfo = ""
            };
            m_AllAssets.Add(path, entry);
        }

        BuildBuckets();
        m_TotalCount = m_AllAssets.Count;
        Repaint();
        EditorUtility.FocusProjectWindow();
    }

    //-----------------------------------
    // 构建依赖树（仅“直接依赖”递归）
    //-----------------------------------
    private void BuildDependencyTrees(List<string> rootPaths)
    {
        m_TreeRoots.Clear();

        foreach (var rootPath in rootPaths)
        {
            if (!File.Exists(rootPath)) continue;
            UnityEngine.Object rootObj = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(rootPath);
            if (rootObj == null) continue;

            TreeNode root = new TreeNode
            {
                m_Path = rootPath,
                m_Object = rootObj,
                m_TypeName = rootObj.GetType().Name
            };

            HashSet<string> visiting = new HashSet<string>();
            visiting.Add(rootPath);
            root.m_Children.AddRange(BuildDirectChildren(rootPath, 1, visiting));
            m_TreeRoots.Add(root);
        }
    }

    private List<TreeNode> BuildDirectChildren(string parentPath, int depth, HashSet<string> visiting)
    {
        List<TreeNode> list = new List<TreeNode>();
        if (depth > m_MaxTreeDepth) return list;

        string[] direct = AssetDatabase.GetDependencies(new string[] { parentPath }, false);
        foreach (var childPath in direct)
        {
            if (string.IsNullOrEmpty(childPath)) continue;
            if (childPath.Equals(parentPath, StringComparison.OrdinalIgnoreCase)) continue;
            if (!ShouldIncludePath(childPath)) continue;

            UnityEngine.Object childObj = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(childPath);
            if (childObj == null) continue;

            TreeNode child = new TreeNode
            {
                m_Path = childPath,
                m_Object = childObj,
                m_TypeName = childObj.GetType().Name
            };

            if (visiting.Contains(childPath))
            {
                child.m_IsCycle = true;
                list.Add(child);
                continue;
            }

            visiting.Add(childPath);
            child.m_Children.AddRange(BuildDirectChildren(childPath, depth + 1, visiting));
            visiting.Remove(childPath);

            list.Add(child);
        }

        return list;
    }

    //-----------------------------------
    // Prefab：扫描内部序列化字段引用
    //-----------------------------------
    private void ScanReferencesInPrefab(string prefabPath)
    {
        GameObject rootGO = PrefabUtility.LoadPrefabContents(prefabPath);
        if (rootGO == null) return;

        try
        {
            var objToPath = BuildObjectToPathMap();

            Transform[] allTransforms = rootGO.GetComponentsInChildren<Transform>(true);
            foreach (var t in allTransforms)
            {
                GameObject go = t.gameObject;
                string goPath = GetGameObjectPath(go.transform, rootGO.transform);

                Component[] comps = go.GetComponents<Component>();
                foreach (var comp in comps)
                {
                    if (comp == null) continue;
                    SerializedObject so = new SerializedObject(comp);
                    SerializedProperty prop = so.GetIterator();
                    bool enterChildren = true;
                    while (prop.NextVisible(enterChildren))
                    {
                        enterChildren = false;
                        if (prop.propertyType != SerializedPropertyType.ObjectReference) continue;

                        UnityEngine.Object refObj = prop.objectReferenceValue;
                        if (refObj == null) continue;

                        string referencedPath;
                        if (objToPath.TryGetValue(refObj, out referencedPath))
                        {
                            if (m_AllAssets.TryGetValue(referencedPath, out var entry))
                                AppendReferencer(entry, $"{goPath} > {comp.GetType().Name} : {prop.propertyPath}");
                        }
                    }
                }
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(rootGO);
        }
    }

    //-----------------------------------
    // Scene：扫描内部序列化字段引用
    //-----------------------------------
    private void ScanReferencesInScene(string scenePath)
    {
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
        if (!scene.IsValid()) return;

        try
        {
            var objToPath = BuildObjectToPathMap();

            var roots = scene.GetRootGameObjects();
            foreach (var root in roots)
            {
                Transform[] allTransforms = root.GetComponentsInChildren<Transform>(true);
                foreach (var t in allTransforms)
                {
                    GameObject go = t.gameObject;
                    string goPath = GetGameObjectPath(go.transform, root.transform); // 相对场景根

                    Component[] comps = go.GetComponents<Component>();
                    foreach (var comp in comps)
                    {
                        if (comp == null) continue;
                        SerializedObject so = new SerializedObject(comp);
                        SerializedProperty prop = so.GetIterator();
                        bool enterChildren = true;
                        while (prop.NextVisible(enterChildren))
                        {
                            enterChildren = false;
                            if (prop.propertyType != SerializedPropertyType.ObjectReference) continue;

                            UnityEngine.Object refObj = prop.objectReferenceValue;
                            if (refObj == null) continue;

                            string referencedPath;
                            if (objToPath.TryGetValue(refObj, out referencedPath))
                            {
                                if (m_AllAssets.TryGetValue(referencedPath, out var entry))
                                    AppendReferencer(entry, $"{Path.GetFileNameWithoutExtension(scenePath)}:{goPath} > {comp.GetType().Name} : {prop.propertyPath}");
                            }
                        }
                    }
                }
            }
        }
        finally
        {
            // 关闭并移除（不保存）
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    //-----------------------------------
    // 通用资产：扫描自身序列化字段引用
    //-----------------------------------
    private void ScanReferencesInGenericAsset(string assetPath)
    {
        var objToPath = BuildObjectToPathMap();

        // 加载该路径下的所有对象（主对象 + 子对象）
        UnityEngine.Object[] objs = AssetDatabase.LoadAllAssetsAtPath(assetPath);
        if (objs == null || objs.Length == 0) return;

        string assetShort = Path.GetFileName(assetPath);

        foreach (var o in objs)
        {
            if (o == null) continue;

            // 跳过 GameObject/Component（它们通常属于 Prefab/场景）
            if (o is GameObject || o is Component) continue;

            // 对泛型资源（Material/AnimatorController/AnimationClip/SO/Avatar/PhysicMaterial…）遍历序列化字段
            var so = new SerializedObject(o);
            SerializedProperty prop = so.GetIterator();
            bool enterChildren = true;
            while (prop.NextVisible(enterChildren))
            {
                enterChildren = false;
                if (prop.propertyType != SerializedPropertyType.ObjectReference) continue;

                UnityEngine.Object refObj = prop.objectReferenceValue;
                if (refObj == null) continue;

                string referencedPath;
                if (objToPath.TryGetValue(refObj, out referencedPath))
                {
                    if (m_AllAssets.TryGetValue(referencedPath, out var entry))
                    {
                        string ownerName = string.IsNullOrEmpty(o.name) ? o.GetType().Name : o.name;
                        AppendReferencer(entry, $"{assetShort} > {o.GetType().Name} : {prop.propertyPath} ({ownerName})");
                    }
                }
            }
        }
    }

    //-----------------------------------
    // 工具：对象→路径 映射表（只覆盖 m_AllAssets 中的对象）
    //-----------------------------------
    private Dictionary<UnityEngine.Object, string> BuildObjectToPathMap()
    {
        var map = new Dictionary<UnityEngine.Object, string>();
        foreach (var kv in m_AllAssets)
            map[kv.Value.m_Object] = kv.Value.m_Path;
        return map;
    }

    private void AppendReferencer(AssetEntry entry, string who)
    {
        if (string.IsNullOrEmpty(entry.m_ReferencerInfo))
            entry.m_ReferencerInfo = who;
        else if (!entry.m_ReferencerInfo.Contains(who))
            entry.m_ReferencerInfo += "\n" + who;
    }

    //-----------------------------------
    // 层级路径
    //-----------------------------------
    private string GetGameObjectPath(Transform t, Transform root)
    {
        List<string> parts = new List<string>();
        Transform cur = t;
        while (cur != null && cur != root)
        {
            parts.Add(cur.name);
            cur = cur.parent;
        }
        parts.Reverse();
        return string.Join("/", parts.ToArray());
    }

    //-----------------------------------
    // 分桶构建（平铺）
    //-----------------------------------
    private void BuildBuckets()
    {
        TypeBucket tex = NewBucket("Texture2D / Sprite");
        TypeBucket mat = NewBucket("Material");
        TypeBucket mesh = NewBucket("Mesh");
        TypeBucket anim = NewBucket("AnimationClip / Animator");
        TypeBucket audio = NewBucket("AudioClip");
        TypeBucket shader = NewBucket("Shader");
        TypeBucket so = NewBucket("ScriptableObject");
        TypeBucket other = NewBucket("Other");

        foreach (var kv in m_AllAssets)
        {
            AssetEntry e = kv.Value;
            UnityEngine.Object o = e.m_Object;

            if (o is Texture2D || o is Sprite) { tex.m_Items.Add(e); continue; }
            if (o is Material) { mat.m_Items.Add(e); continue; }
            if (o is Mesh) { mesh.m_Items.Add(e); continue; }
            if (o is AnimationClip || o is RuntimeAnimatorController || o is Avatar)
            { anim.m_Items.Add(e); continue; }
            if (o is AudioClip) { audio.m_Items.Add(e); continue; }
            if (o is Shader) { shader.m_Items.Add(e); continue; }
            if (o is ScriptableObject) { so.m_Items.Add(e); continue; }
            other.m_Items.Add(e);
        }

        m_Buckets.Clear();
        m_Buckets.Add(tex);
        m_Buckets.Add(mat);
        m_Buckets.Add(mesh);
        m_Buckets.Add(anim);
        m_Buckets.Add(audio);
        m_Buckets.Add(shader);
        m_Buckets.Add(so);
        m_Buckets.Add(other);
    }

    private TypeBucket NewBucket(string title) => new TypeBucket { m_Title = title };

    //-----------------------------------
    // Project 里全选（平铺集合）
    //-----------------------------------
    private void SelectAllInProject()
    {
        List<UnityEngine.Object> list = new List<UnityEngine.Object>();
        foreach (var kv in m_AllAssets)
            list.Add(kv.Value.m_Object);
        Selection.objects = list.ToArray();
        EditorUtility.FocusProjectWindow();
    }

    //-----------------------------------
    // 复制全部路径（平铺集合）
    //-----------------------------------
    private void CopyAllPathsToClipboard()
    {
        List<string> lines = new List<string>();
        foreach (var kv in m_AllAssets)
        {
            string line = kv.Value.m_Path;
            if (!string.IsNullOrEmpty(kv.Value.m_ReferencerInfo))
                line += "    // " + kv.Value.m_ReferencerInfo.Replace("\n", " | ");
            lines.Add(line);
        }
        EditorGUIUtility.systemCopyBuffer = string.Join("\n", lines.ToArray());
        ShowNotification(new GUIContent("已复制路径到剪贴板"));
    }

    //-----------------------------------
    // 导出 CSV（平铺集合）
    //-----------------------------------
    private void ExportCsv()
    {
        string savePath = EditorUtility.SaveFilePanel("导出依赖清单 (CSV)", Application.dataPath, "PrefabDependencies.csv", "csv");
        if (string.IsNullOrEmpty(savePath)) return;

        List<string> lines = new List<string>();
        lines.Add("Type,Path,Name,ReferencedBy");
        foreach (var kv in m_AllAssets)
        {
            AssetEntry e = kv.Value;
            string typeCsv = EscapeCsv(e.m_TypeName);
            string pathCsv = EscapeCsv(e.m_Path);
            string nameCsv = EscapeCsv(e.m_Object.name);
            string refCsv = EscapeCsv(e.m_ReferencerInfo);
            lines.Add($"{typeCsv},{pathCsv},{nameCsv},{refCsv}");
        }

        File.WriteAllLines(savePath, lines.ToArray());
        EditorUtility.RevealInFinder(savePath);
    }

    //-----------------------------------
    // 导出 CSV（仅资源路径+引用来源）
    //-----------------------------------
    private void ExportCsvWithReferences(string savePath)
    {
        List<string> lines = new List<string>();
        lines.Add("AssetPath,ReferencedByInfo");
        foreach (var kv in m_AllAssets)
        {
            AssetEntry e = kv.Value;
            string pathCsv = EscapeCsv(e.m_Path);
            string refCsv = EscapeCsv(e.m_ReferencerInfo);
            lines.Add($"{pathCsv},{refCsv}");
        }
        File.WriteAllLines(savePath, lines.ToArray());
        EditorUtility.RevealInFinder(savePath);
    }

    private string EscapeCsv(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        if (s.IndexOf(',') >= 0 || s.IndexOf('"') >= 0 || s.IndexOf('\n') >= 0 || s.IndexOf('\r') >= 0)
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        return s;
    }

    //-----------------------------------
    // 过滤/工具
    //-----------------------------------
    private bool IsPrefabAssetPath(string path)
    {
        return Path.GetExtension(path).Equals(".prefab", StringComparison.OrdinalIgnoreCase);
    }

    private bool IsScenePath(string path)
    {
        return Path.GetExtension(path).Equals(".unity", StringComparison.OrdinalIgnoreCase);
    }

    private bool IsPackagePath(string path)
    {
        return path.StartsWith("Packages/", StringComparison.OrdinalIgnoreCase);
    }

    private bool IsBuiltInPath(string path)
    {
        if (path.IndexOf("unity_builtin_extra", StringComparison.OrdinalIgnoreCase) >= 0) return true;
        if (path.StartsWith("Library/", StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    private bool ShouldIncludePath(string path)
    {
        if (string.IsNullOrEmpty(path)) return false;
        if (!File.Exists(path)) return false;
        if (m_ExcludePackages && IsPackagePath(path)) return false;
        if (m_ExcludeBuiltIn && IsBuiltInPath(path)) return false;
        if (m_ExcludeScripts && Path.GetExtension(path).Equals(".cs", StringComparison.OrdinalIgnoreCase)) return false;
        if (m_OnlyNonPrefab && IsPrefabAssetPath(path)) return false;
        return true;
    }

    private void DrawFooterActions()
    {
        EditorGUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();
        if (GUILayout.Button("清空结果", GUILayout.Width(100))) ClearResults();
        EditorGUILayout.EndHorizontal();
    }

    private void ClearResults()
    {
        m_AllAssets.Clear();
        m_Buckets.Clear();
        m_TreeRoots.Clear();
        m_TotalCount = 0;
    }
}
