// Assets/Editor/YamlTextSearchWindow.cs
using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class YamlTextSearchWindow : EditorWindow
{
    private DefaultAsset m_Folder = null;
    private string m_SearchString = "";
    private Vector2 m_Scroll;

    private class ResultInfo
    {
        public string assetPath;
        public List<string> matchingLines = new List<string>();
    }

    private List<ResultInfo> m_Results = new List<ResultInfo>();

    [MenuItem("Tools/Art/YAML Text Search")]
    public static void OpenWindow()
    {
        GetWindow<YamlTextSearchWindow>("YAML Text Search");
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("1) 拖入目录（Assets 下）", EditorStyles.boldLabel);
        m_Folder = (DefaultAsset)EditorGUILayout.ObjectField("Folder", m_Folder, typeof(DefaultAsset), false);

        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("2) 输入要查找的字符串（在 YAML 文本中匹配）", EditorStyles.boldLabel);
        m_SearchString = EditorGUILayout.TextField("Search String", m_SearchString);

        EditorGUILayout.Space(10);
        if (GUILayout.Button("查找目录下 YAML 文本"))
        {
            RunSearch();
        }

        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField($"结果：{m_Results.Count} 条资源", EditorStyles.boldLabel);

        m_Scroll = EditorGUILayout.BeginScrollView(m_Scroll);
        foreach (var r in m_Results)
        {
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("Asset Path: " + r.assetPath);

            foreach (var line in r.matchingLines)
            {
                EditorGUILayout.LabelField("  >> " + line, EditorStyles.miniLabel);
            }

            if (GUILayout.Button("Ping & Select Asset", GUILayout.Width(150)))
            {
                UnityEngine.Object obj = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(r.assetPath);
                if (obj != null)
                {
                    Selection.activeObject = obj;
                    EditorGUIUtility.PingObject(obj);
                }
                else
                {
                    Debug.LogWarning("无法加载资源以 Ping: " + r.assetPath);
                }
            }

            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(4);
        }
        EditorGUILayout.EndScrollView();
    }

    private void RunSearch()
    {
        m_Results.Clear();

        if (m_Folder == null)
        {
            EditorUtility.DisplayDialog("提示", "请拖入一个目录。", "OK");
            return;
        }
        if (string.IsNullOrEmpty(m_SearchString))
        {
            EditorUtility.DisplayDialog("提示", "请输入要查找的字符串。", "OK");
            return;
        }

        string folderPath = AssetDatabase.GetAssetPath(m_Folder);
        if (!AssetDatabase.IsValidFolder(folderPath))
        {
            EditorUtility.DisplayDialog("错误", "拖入的不是一个有效目录。", "OK");
            return;
        }

        string[] allFiles = Directory.GetFiles(folderPath, "*.*", SearchOption.AllDirectories);
        foreach (string fullPath in allFiles)
        {
            string ext = Path.GetExtension(fullPath).ToLower();
            if (ext != ".prefab" && ext != ".asset" && ext != ".controller" && ext != ".anim") continue;

            string assetPath = fullPath.Replace("\\", "/");
            if (!assetPath.StartsWith("Assets/"))
            {
                int idx = assetPath.IndexOf("Assets/");
                if (idx >= 0) assetPath = assetPath.Substring(idx);
                else continue;
            }

            try
            {
                string[] lines = File.ReadAllLines(fullPath);
                List<string> matchedLines = new List<string>();
                for (int i = 0; i < lines.Length; i++)
                {
                    if (lines[i].IndexOf(m_SearchString, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        matchedLines.Add($"Line {i + 1}: {lines[i].Trim()}");
                    }
                }

                if (matchedLines.Count > 0)
                {
                    ResultInfo info = new ResultInfo()
                    {
                        assetPath = assetPath,
                        matchingLines = matchedLines
                    };
                    m_Results.Add(info);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"读取文件出错: {fullPath}，原因: {ex.Message}");
            }
        }

        Repaint();
    }
}
