#if UNITY_EDITOR
using FluffyUnderware.Curvy;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(MapChunk))]
public class MapChunkEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        MapChunk mapChunk = (MapChunk)target;
        if (GUILayout.Button("Pre-build Grid Data"))
        {
            mapChunk.GenerateGridData();
        }
        if (GUILayout.Button("计算所有子节点的曲线距离"))
        {
            CalculateChildDistances(mapChunk);
            mapChunk.m_SplineLength = mapChunk.m_Spline.Length;
        }
    }
    private void CalculateChildDistances(MapChunk mapChunk)
    {
        Transform parent = mapChunk.m_TaskTriggerNode;
        CurvySpline spline = mapChunk.m_Spline;
        mapChunk.m_Markers.Clear();
        if (parent.childCount == 0)
        {
            Debug.LogWarning("此对象没有子节点，无距离计算对象。");
            return;
        }

        Undo.RecordObject(mapChunk, "Curvy 距离计算");

        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);

            // 保证子节点都有 Distance 组件
            ChunkPointMarker distComp = child.GetComponent<ChunkPointMarker>();
            mapChunk.m_Markers.Add(distComp);
            Vector3 worldPos = child.position;

            // 计算最近在曲线上的 TF 参数
            float nearestTF = spline.GetNearestPointTF(worldPos);

            // 将 TF 转换为实际曲线距离，从起点开始
            float worldDistance = spline.TFToDistance(nearestTF);

            Undo.RecordObject(distComp, "写入距离");
            distComp.m_ChunkPointData.m_SplineDistance = worldDistance;
        }

        Debug.Log("所有子节点的距离均已计算并写入 Distance.m_Distance");
    }
}
#endif

/*
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(MapChunk))]
public class MapChunkEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        var chunk = (MapChunk)target;

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Grid (This Chunk Only)", EditorStyles.boldLabel);

        if (GUILayout.Button("Generate Grid Data For This Chunk"))
        {
            Undo.RecordObject(chunk, "Generate Chunk Grid");
            chunk.GenerateGridDataForThisChunk();
            EditorUtility.SetDirty(chunk);
            SceneView.RepaintAll();
        }

        if (chunk.m_GridDataCollection == null)
        {
            EditorGUILayout.HelpBox("未指定 GridDataCollection：将以临时容器创建并写入内存（如需持久化可换成你的 ScriptableObject）。", MessageType.Info);
        }
    }
}
*/