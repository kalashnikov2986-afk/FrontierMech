using System.Collections.Generic;
using UnityEngine;
using System;
using UnityEngine.SceneManagement;

#if UNITY_EDITOR
using UnityEditor;
#endif

//-----------------------------------
//  ChunkPointMarker类型
//-----------------------------------
public enum ChunkPointKind
{
    None,               // 无
    MainObjective,          // 主任务候选点
    SideObjective,          // 支线任务候选点
    ProgressObjective,   // 进程任务候选点
}
//-----------------------------------
//  ChunkPointMarker数据类
//-----------------------------------
[Serializable]
public struct ChunkPointData
{
    [Header("唯一ID（Chunk 内唯一，可留空自动生成）")]
    public string m_Id;
    [Header("占位点类型")]
    public ChunkPointKind m_PointKind;
    [Header("占位点曲线位置")]
    public float m_SplineDistance;
    [Header("权重（越大越易被选）")]
    public int m_Weight;
    [Header("任务目标类型（可多选）")]
    public ObjectiveType m_ObjectiveMask;
    //发起位置与旋转
    public Vector3 m_Pos;
    public Quaternion m_Rot;
    //相关联的完成点位置与朝向（相对于 Chunk 原点）
    public List<Vector3> m_LinkPoses;
    public List<Quaternion> m_LinkRots;
}

//-----------------------------------
//  ChunkPointMarker运行时
//-----------------------------------
public class ChunkPointMarker : MonoBehaviour
{
    public ChunkPointData m_ChunkPointData = new ChunkPointData();
    public List<ChunkPointMarkerLink> m_MarkerLinks;
    public GameObject[] m_OnSelectHides;
    public List<TeamSpawner> m_StarterTeamSpawners;
    public List<TeamSpawner> m_FinisherTeamSpawners;
    public List<TeamSpawner> m_TargetTeamSpawners;
    public void OnSelectHide()
    {
        for (int i = 0; i < m_OnSelectHides.Length; i++)
        {
            if (m_OnSelectHides[i] != null)
            {
                m_OnSelectHides[i].SetActive(false);
            }
        }
    }
#if UNITY_EDITOR
    private void OnValidate()
    {
        // 只在场景中生效，避免 Prefab Asset
        if (!gameObject.scene.IsValid())
            return;

        // 你可以选择：只在空的时候自动生成
        if (!string.IsNullOrEmpty(m_ChunkPointData.m_Id))
            return;

        string sceneName = GetSceneFileName(gameObject.scene);
        string goName = gameObject.name;

        m_ChunkPointData.m_Id = $"{sceneName}_{goName}";

        // 标记脏，确保写回场景
        EditorUtility.SetDirty(this);
    }

    //-----------------------------------
    // 从 scene.path 提取最后文件名
    //-----------------------------------
    private static string GetSceneFileName(Scene scene)
    {
        // Assets/Scenes/XXX/MyScene.unity
        string path = scene.path;
        if (string.IsNullOrEmpty(path))
            return scene.name;

        string fileName = System.IO.Path.GetFileNameWithoutExtension(path);
        return fileName;
    }
#endif
}
