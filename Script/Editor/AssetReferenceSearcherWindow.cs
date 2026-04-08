#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

public class ProjectWideReferenceSearcher : EditorWindow
{
    private enum SearchMode
    {
        ComponentOnAsset,
        ReferenceOfAsset
    }

    private SearchMode _mode = SearchMode.ReferenceOfAsset;
    private MonoScript _scriptTarget = null;
    private UnityEngine.Object _assetTarget = null;
    private string _typeNameToFind = "";
    private Vector2 _scroll;
    private List<string> _results = new List<string>();

    [MenuItem("Tools/Project-Wide Reference Searcher")]
    public static void ShowWindow()
    {
        GetWindow<ProjectWideReferenceSearcher>("Project Reference Search");
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Project-Wide Reference Search", EditorStyles.boldLabel);
        _mode = (SearchMode)EditorGUILayout.EnumPopup("Search Mode", _mode);

        EditorGUILayout.Space();

        if (_mode == SearchMode.ComponentOnAsset)
        {
            EditorGUILayout.LabelField("Find Assets With Component Script");
            _scriptTarget = EditorGUILayout.ObjectField("Script (MonoBehaviour)", _scriptTarget, typeof(MonoScript), false) as MonoScript;
            _typeNameToFind = EditorGUILayout.TextField("Or Type Name", _typeNameToFind);
        }
        else if (_mode == SearchMode.ReferenceOfAsset)
        {
            EditorGUILayout.LabelField("Find Assets That Reference This Asset");
            _assetTarget = EditorGUILayout.ObjectField("Asset To Find References", _assetTarget, typeof(UnityEngine.Object), false);
        }

        EditorGUILayout.Space();
        if (GUILayout.Button("Search"))
        {
            _results.Clear();
            if (_mode == SearchMode.ComponentOnAsset)
            {
                if (_scriptTarget != null)
                {
                    DoSearch_Component(_scriptTarget);
                }
                else if (!string.IsNullOrEmpty(_typeNameToFind))
                {
                    DoSearch_Component(_typeNameToFind);
                }
                else
                {
                    EditorUtility.DisplayDialog("Error", "请输入脚本或类型名称。", "OK");
                }
            }
            else if (_mode == SearchMode.ReferenceOfAsset)
            {
                if (_assetTarget != null)
                {
                    DoSearch_References(_assetTarget);
                }
                else
                {
                    EditorUtility.DisplayDialog("Error", "请选择一个资源。", "OK");
                }
            }
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Results (" + _results.Count + "):", EditorStyles.boldLabel);
        _scroll = EditorGUILayout.BeginScrollView(_scroll);
        foreach (var path in _results)
        {
            if (GUILayout.Button(path, EditorStyles.linkLabel))
            {
                var asset = AssetDatabase.LoadMainAssetAtPath(path);
                Selection.activeObject = asset;
                EditorGUIUtility.PingObject(asset);
            }
        }
        EditorGUILayout.EndScrollView();
    }

    private void DoSearch_Component(MonoScript script)
    {
        string typeName = script.GetClass()?.FullName;
        if (string.IsNullOrEmpty(typeName))
        {
            EditorUtility.DisplayDialog("Error", "选中的脚本无法获取类名。", "OK");
            return;
        }
        DoSearch_Component(typeName);
    }

    private void DoSearch_Component(string typeName)
    {
        string[] guids = AssetDatabase.FindAssets("t:GameObject", new[] { "Assets" });
        foreach (var guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go == null) continue;

            var comps = go.GetComponentsInChildren(Type.GetType(typeName), true);
            if (comps != null && comps.Length > 0)
            {
                _results.Add(path);
            }
        }

        if (_results.Count == 0)
        {
            EditorUtility.DisplayDialog("No Results", $"No assets found containing component type: {typeName}", "OK");
        }
    }

    private void DoSearch_References(UnityEngine.Object target)
    {
        string targetPath = AssetDatabase.GetAssetPath(target);
        if (string.IsNullOrEmpty(targetPath))
        {
            EditorUtility.DisplayDialog("Error", "所选资源无路径。", "OK");
            return;
        }

        string[] allAssetPaths = AssetDatabase.GetAllAssetPaths()
            .Where(p => p.StartsWith("Assets/") && !p.EndsWith(".meta"))
            .ToArray();

        foreach (var path in allAssetPaths)
        {
            try
            {
                // 跳过目录
                if (Directory.Exists(path)) continue;

                // 限定文件类型（可扩展）
                string ext = Path.GetExtension(path).ToLowerInvariant();
                if (ext != ".prefab" && ext != ".unity" && ext != ".asset" && ext != ".mat" && ext != ".controller" && ext != ".anim")
                {
                    // 可选择继续检测其他类型，但当前先跳过
                    continue;
                }

                // 使用读取文本方式检查 GUID 引用
                string text = File.ReadAllText(path);
                string guid = AssetDatabase.AssetPathToGUID(targetPath);
                if (text.Contains(guid))
                {
                    _results.Add(path);
                }
            }
            catch (UnauthorizedAccessException)
            {
                // 权限被拒绝，跳过这个文件
                Debug.LogWarning($"Skip path (no access): {path}");
                continue;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Error reading path {path}: {ex.Message}");
                continue;
            }
        }

        if (_results.Count == 0)
        {
            EditorUtility.DisplayDialog("No Results", $"No references found to asset: {target.name}", "OK");
        }
    }
}
#endif

/*


#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

public class ProjectWideReferenceSearcher : EditorWindow
{
    private enum SearchMode
    {
        ComponentOnAsset,
        ReferenceOfAsset
    }

    private SearchMode _mode = SearchMode.ReferenceOfAsset;
    private MonoScript _scriptTarget = null;
    private UnityEngine.Object _assetTarget = null;
    private string _typeNameToFind = "";
    private bool _onlyDirectReferences = false;

    private Vector2 _scroll;
    private List<string> _results = new List<string>();

    [MenuItem("Tools/Project-Wide Reference Searcher")]
    public static void ShowWindow()
    {
        GetWindow<ProjectWideReferenceSearcher>("Project Reference Search");
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Project-Wide Reference Search", EditorStyles.boldLabel);
        _mode = (SearchMode)EditorGUILayout.EnumPopup("Search Mode", _mode);

        EditorGUILayout.Space();

        if (_mode == SearchMode.ComponentOnAsset)
        {
            EditorGUILayout.LabelField("Find Assets With Component Script");
            _scriptTarget = EditorGUILayout.ObjectField("Script (MonoBehaviour)", _scriptTarget, typeof(MonoScript), false) as MonoScript;
            _typeNameToFind = EditorGUILayout.TextField("Or Type Name", _typeNameToFind);
        }
        else if (_mode == SearchMode.ReferenceOfAsset)
        {
            EditorGUILayout.LabelField("Find Assets That Reference This Asset");
            _assetTarget = EditorGUILayout.ObjectField("Asset To Find References", _assetTarget, typeof(UnityEngine.Object), false);

            // 新增勾选框：仅查找直接引用
            _onlyDirectReferences = EditorGUILayout.ToggleLeft("仅查找直接引用", _onlyDirectReferences);
        }

        EditorGUILayout.Space();
        if (GUILayout.Button("Search"))
        {
            _results.Clear();
            if (_mode == SearchMode.ComponentOnAsset)
            {
                if (_scriptTarget != null)
                {
                    DoSearch_Component(_scriptTarget);
                }
                else if (!string.IsNullOrEmpty(_typeNameToFind))
                {
                    DoSearch_Component(_typeNameToFind);
                }
                else
                {
                    EditorUtility.DisplayDialog("Error", "请输入脚本或类型名称。", "OK");
                }
            }
            else if (_mode == SearchMode.ReferenceOfAsset)
            {
                if (_assetTarget != null)
                {
                    DoSearch_References(_assetTarget);
                }
                else
                {
                    EditorUtility.DisplayDialog("Error", "请选择一个资源。", "OK");
                }
            }
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Results (" + _results.Count + "):", EditorStyles.boldLabel);
        _scroll = EditorGUILayout.BeginScrollView(_scroll);
        foreach (var path in _results)
        {
            if (GUILayout.Button(path, EditorStyles.linkLabel))
            {
                var asset = AssetDatabase.LoadMainAssetAtPath(path);
                Selection.activeObject = asset;
                EditorGUIUtility.PingObject(asset);
            }
        }
        EditorGUILayout.EndScrollView();
    }

    private void DoSearch_Component(MonoScript script)
    {
        string typeName = script.GetClass()?.FullName;
        if (string.IsNullOrEmpty(typeName))
        {
            EditorUtility.DisplayDialog("Error", "选中的脚本无法获取类名。", "OK");
            return;
        }
        DoSearch_Component(typeName);
    }

    private void DoSearch_Component(string typeName)
    {
        string[] guids = AssetDatabase.FindAssets("t:GameObject", new[] { "Assets" });
        foreach (var guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go == null) continue;

            var comps = go.GetComponentsInChildren(Type.GetType(typeName), true);
            if (comps != null && comps.Length > 0)
            {
                _results.Add(path);
            }
        }

        if (_results.Count == 0)
        {
            EditorUtility.DisplayDialog("No Results", $"No assets found containing component type: {typeName}", "OK");
        }
    }

    private void DoSearch_References(UnityEngine.Object target)
    {
        string targetPath = AssetDatabase.GetAssetPath(target);
        if (string.IsNullOrEmpty(targetPath))
        {
            EditorUtility.DisplayDialog("Error", "所选资源无路径。", "OK");
            return;
        }

        string targetGuid = AssetDatabase.AssetPathToGUID(targetPath);
        if (string.IsNullOrEmpty(targetGuid))
        {
            EditorUtility.DisplayDialog("Error", "无法获取该资源的 GUID。", "OK");
            return;
        }

        string[] allAssetPaths = AssetDatabase.GetAllAssetPaths()
            .Where(p => p.StartsWith("Assets/") && !p.EndsWith(".meta"))
            .ToArray();

        foreach (var path in allAssetPaths)
        {
            // 忽略目录
            if (Directory.Exists(path)) continue;

            string ext = Path.GetExtension(path).ToLowerInvariant();
            // 限定需检查的资源类型，你可按需扩展
            if (ext != ".prefab" && ext != ".unity" && ext != ".asset" && ext != ".mat" && ext != ".controller" && ext != ".anim")
            {
                continue;
            }

            try
            {
                string text = File.ReadAllText(path);
                if (text.Contains(targetGuid))
                {
                    // 如果只查直接引用 => 只加当前文件
                    if (_onlyDirectReferences)
                    {
                        _results.Add(path);
                    }
                    else
                    {
                        // 非限定情况下也加当前文件
                        _results.Add(path);
                        // 如果需要，还可加入进一步找那些引用这个路径的文件（间接），不过本版本暂不做递归
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Error reading path {path}: {ex.Message}");
                continue;
            }
        }

        if (_results.Count == 0)
        {
            EditorUtility.DisplayDialog("No Results", $"No references found to asset: {target.name}", "OK");
        }
    }
}
#endif
*/