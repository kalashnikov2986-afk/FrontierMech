// FindPrefabReferencePaths.cs
// 放置路径：Assets/Editor/FindPrefabReferencePaths.cs

using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

//-----------------------------------
// PrefabReferenceFinder
// - 用途：在一个 Prefab 内部，精确定位对“目标对象”的引用位置
// - 方法：反射遍历 SerializedProperty（ObjectReference）匹配 + 可选 YAML GUID 粗搜
//-----------------------------------
public class PrefabReferenceFinder : EditorWindow
{
    //-----------------------------------
    // 数据结构
    //-----------------------------------
    private class HitItem
    {
        public string m_GoPath;
        public string m_ComponentType;
        public string m_PropertyPath;
        public UnityEngine.Object m_Target;
        public UnityEngine.Object m_ComponentObj; // 用于 Ping
    }

    //-----------------------------------
    // 成员
    //-----------------------------------
    [SerializeField] private UnityEngine.Object m_SearchInPrefab;   // 粒子 Prefab（引用方）
    [SerializeField] private UnityEngine.Object m_TargetObject;     // 被引用对象（另一个 Prefab / 任意资产）
    [SerializeField] private bool m_ScanYamlByGuid = true;

    private List<HitItem> m_Hits = new List<HitItem>();
    private Vector2 m_Scroll;
    private string m_LastYamlContext = "";

    //-----------------------------------
    // 菜单
    //-----------------------------------
    [MenuItem("Tools/Art/Find References In Prefab")]
    public static void Open()
    {
        PrefabReferenceFinder w = GetWindow<PrefabReferenceFinder>("Find Prefab Refs");
        w.minSize = new Vector2(700, 420);
        w.Show();
    }

    //-----------------------------------
    // GUI
    //-----------------------------------
    private void OnGUI()
    {
        //-----------------------------------
        // 顶部输入
        //-----------------------------------
        EditorGUILayout.LabelField("在指定 Prefab 内查找对某个对象的精确引用位置", EditorStyles.boldLabel);
        EditorGUILayout.Space(6);

        m_SearchInPrefab = EditorGUILayout.ObjectField("Search In Prefab", m_SearchInPrefab, typeof(UnityEngine.Object), false);
        m_TargetObject = EditorGUILayout.ObjectField("Target Object", m_TargetObject, typeof(UnityEngine.Object), false);

        m_ScanYamlByGuid = EditorGUILayout.ToggleLeft("Also scan YAML by GUID (双保险)", m_ScanYamlByGuid);
        EditorGUILayout.Space(4);

        using (new EditorGUI.DisabledScope(m_SearchInPrefab == null || m_TargetObject == null))
        {
            if (GUILayout.Button("Scan", GUILayout.Height(26)))
            {
                DoScan();
            }
        }

        EditorGUILayout.Space(8);

        //-----------------------------------
        // 结果
        //-----------------------------------
        EditorGUILayout.LabelField("Matches", EditorStyles.boldLabel);
        m_Scroll = EditorGUILayout.BeginScrollView(m_Scroll);

        if (m_Hits.Count == 0)
        {
            EditorGUILayout.HelpBox("暂无结果。点击 Scan 开始查找。", MessageType.Info);
        }
        else
        {
            for (int i = 0; i < m_Hits.Count; i++)
            {
                HitItem h = m_Hits[i];
                EditorGUILayout.BeginVertical("box");
                EditorGUILayout.LabelField("GameObject", h.m_GoPath);
                EditorGUILayout.LabelField("Component", h.m_ComponentType);
                EditorGUILayout.LabelField("Property", h.m_PropertyPath);
                EditorGUILayout.ObjectField("Component Obj", h.m_ComponentObj, typeof(UnityEngine.Object), true);

                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Ping Component", GUILayout.Width(140)))
                {
                    EditorGUIUtility.PingObject(h.m_ComponentObj);
                }
                if (GUILayout.Button("Copy Property Path", GUILayout.Width(160)))
                {
                    EditorGUIUtility.systemCopyBuffer = h.m_GoPath + " | " + h.m_ComponentType + " | " + h.m_PropertyPath;
                }
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndVertical();
            }
        }

        EditorGUILayout.EndScrollView();

        if (m_ScanYamlByGuid && !string.IsNullOrEmpty(m_LastYamlContext))
        {
            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("YAML GUID 命中片段（只读）", EditorStyles.boldLabel);
            EditorGUILayout.TextArea(m_LastYamlContext, GUILayout.MinHeight(80));
        }
    }

    //-----------------------------------
    // 扫描主流程
    //-----------------------------------
    private void DoScan()
    {
        m_Hits.Clear();
        m_LastYamlContext = "";

        string prefabPath = AssetDatabase.GetAssetPath(m_SearchInPrefab);
        if (string.IsNullOrEmpty(prefabPath) || !prefabPath.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
        {
            EditorUtility.DisplayDialog("提示", "Search In Prefab 必须是一个 Prefab 资源。", "OK");
            return;
        }

        // 加载 Prefab 内容（安全方式）
        GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
        if (root == null)
        {
            EditorUtility.DisplayDialog("错误", "无法加载 Prefab 内容：" + prefabPath, "OK");
            return;
        }

        try
        {
            // 需要比对的对象集合：
            // 1) 直接对象
            // 2) 其主资产和子资产（有时引用的是子资产，如 Prefab 的某个子资源、子材质等）
            HashSet<UnityEngine.Object> targetSet = BuildTargetSet(m_TargetObject);

            // 遍历全部子物体与组件
            List<Transform> all = new List<Transform>();
            GetAllChildren(root.transform, all);

            for (int i = 0; i < all.Count; i++)
            {
                Transform t = all[i];
                Component[] comps = t.GetComponents<Component>();
                for (int c = 0; c < comps.Length; c++)
                {
                    Component comp = comps[c];
                    if (comp == null) continue;

                    SerializedObject so = new SerializedObject(comp);
                    SerializedProperty it = so.GetIterator();

                    // 遍历所有可见序列化属性
                    bool enterChildren = true;
                    while (it.NextVisible(enterChildren))
                    {
                        enterChildren = false;

                        if (it.propertyType == SerializedPropertyType.ObjectReference)
                        {
                            UnityEngine.Object refObj = it.objectReferenceValue;
                            if (refObj == null) continue;

                            if (IsHit(targetSet, refObj))
                            {
                                HitItem h = new HitItem();
                                h.m_GoPath = GetPath(t);
                                h.m_ComponentType = comp.GetType().Name;
                                h.m_PropertyPath = it.propertyPath; // e.g. m_Materials.Array.data[0]
                                h.m_Target = refObj;
                                h.m_ComponentObj = comp;
                                m_Hits.Add(h);
                            }
                        }
                    }
                }
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        // YAML 双保险：用 GUID 搜索，便于定位隐蔽字段（或 Unity 内部模块）
        if (m_ScanYamlByGuid)
        {
            TryYamlProbe(prefabPath, m_TargetObject);
        }

        if (m_Hits.Count == 0 && string.IsNullOrEmpty(m_LastYamlContext))
        {
            EditorUtility.DisplayDialog("结果", "未发现对目标对象的显式序列化引用。\n可能是运行时生成、或通过地址/路径加载。", "OK");
        }
        Repaint();
    }

    //-----------------------------------
    // 目标集合构建：主资源 + 子资源
    //-----------------------------------
    private HashSet<UnityEngine.Object> BuildTargetSet(UnityEngine.Object target)
    {
        HashSet<UnityEngine.Object> set = new HashSet<UnityEngine.Object>();
        set.Add(target);

        string p = AssetDatabase.GetAssetPath(target);
        if (!string.IsNullOrEmpty(p))
        {
            UnityEngine.Object[] subs = AssetDatabase.LoadAllAssetsAtPath(p);
            for (int i = 0; i < subs.Length; i++)
            {
                if (subs[i] != null) set.Add(subs[i]);
            }
        }
        return set;
    }

    private bool IsHit(HashSet<UnityEngine.Object> set, UnityEngine.Object obj)
    {
        if (set.Contains(obj)) return true;

        // 同一资产的主/子资源等价判断：通过路径 + 本体对比
        string a = AssetDatabase.GetAssetPath(obj);
        if (string.IsNullOrEmpty(a)) return false;

        UnityEngine.Object[] subs = AssetDatabase.LoadAllAssetsAtPath(a);
        for (int i = 0; i < subs.Length; i++)
        {
            if (set.Contains(subs[i])) return true;
        }
        return false;
    }

    //-----------------------------------
    // 遍历所有子节点
    //-----------------------------------
    private void GetAllChildren(Transform root, List<Transform> list)
    {
        list.Add(root);
        for (int i = 0; i < root.childCount; i++)
        {
            GetAllChildren(root.GetChild(i), list);
        }
    }

    //-----------------------------------
    // 获取 GameObject 层级路径
    //-----------------------------------
    private string GetPath(Transform t)
    {
        List<string> chain = new List<string>();
        Transform cur = t;
        while (cur != null)
        {
            chain.Add(cur.name);
            cur = cur.parent;
        }
        chain.Reverse();
        return string.Join("/", chain.ToArray());
    }

    //-----------------------------------
    // YAML 粗搜（GUID）
    //-----------------------------------
    private void TryYamlProbe(string prefabPath, UnityEngine.Object target)
    {
        try
        {
            string prefabText = File.ReadAllText(prefabPath);
            string targetPath = AssetDatabase.GetAssetPath(target);
            if (string.IsNullOrEmpty(targetPath)) return;

            string guid = AssetDatabase.AssetPathToGUID(targetPath);
            if (string.IsNullOrEmpty(guid)) return;

            int idx = prefabText.IndexOf(guid, StringComparison.OrdinalIgnoreCase);
            if (idx >= 0)
            {
                int start = Mathf.Max(0, idx - 160);
                int end = Mathf.Min(prefabText.Length, idx + 160);
                m_LastYamlContext =
                    "GUID 命中（" + guid + "）\n...\n" +
                    prefabText.Substring(start, end - start) +
                    "\n...";
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning("TryYamlProbe failed: " + ex.Message);
        }
    }
}
