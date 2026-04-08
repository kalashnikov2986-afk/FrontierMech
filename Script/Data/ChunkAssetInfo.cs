using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

[Serializable]
public class ChunkAssetInfo
{
    //-----------------------------------
    // 场景引用（编辑器期使用）
    //-----------------------------------
#if UNITY_EDITOR
    [Header("场景引用（仅编辑器使用）")]
    public SceneAsset m_SceneAsset;
#endif

    //-----------------------------------
    // 场景路径（运行时使用）
    //-----------------------------------
    [Header("场景Key")]
    public string m_Key;

    [Header("场景路径（运行时加载用）")]
    public string m_ScenePath;

    [Header("可用出入口描述")]
    public CardinalDir m_EntranceDir;
    public CardinalDir m_ExitDir;

    [Header("—— 占位点（编辑期烘焙，规划期使用）——")]
    public List<ChunkPointData> m_PointCandidates = new List<ChunkPointData>();

    public Vector3 m_EntrancePt;
    public Vector3 m_ExitPt;
    public float m_SplineLength;

    //-----------------------------------
    // 获取出入口方向（按可用数量加权）
    //-----------------------------------
    public CardinalDir GetEntranceDir() { return m_EntranceDir; }
    public CardinalDir GetExitDir() { return m_ExitDir; }

#if UNITY_EDITOR
    //-----------------------------------
    // 编辑器自动同步 SceneAsset → ScenePath
    //-----------------------------------
    public void SyncScenePathFromAsset()
    {
        if (m_SceneAsset == null)
        {
            m_ScenePath = string.Empty;
            return;
        }

        m_ScenePath = AssetDatabase.GetAssetPath(m_SceneAsset);
    }

    //-----------------------------------
    // Key 为空时，自动用 ScenePath 的文件名填充
    //-----------------------------------
    public void AutoFillKeyFromScenePathIfEmpty()
    {
        if (!string.IsNullOrWhiteSpace(m_Key))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(m_ScenePath))
        {
            return;
        }

        m_Key = Path.GetFileNameWithoutExtension(m_ScenePath);
    }
#endif
}