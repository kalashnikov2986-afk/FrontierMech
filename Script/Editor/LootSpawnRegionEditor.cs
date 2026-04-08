#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

//-----------------------------------
// Scene 视图交互 + Inspector 按钮
// LootSpawnRegion 的 Spawn 点编辑器
//-----------------------------------
[CustomEditor(typeof(LootSpawnRegion))]
public class LootSpawnRegionEditor : Editor
{
    //-----------------------------------
    // Inspector 绘制
    //-----------------------------------
    public override void OnInspectorGUI()
    {
        // 先画默认 Inspector
        base.OnInspectorGUI();

        GUILayout.Space(8.0f);

        LootSpawnRegion region = (LootSpawnRegion)target;
        if (region == null)
        {
            return;
        }

        // 对齐按钮
        if (GUILayout.Button("Align Spawn Points To Ground (贴合地面)"))
        {
            AlignAllSpawnPointsToGround(region);
        }
    }

    //-----------------------------------
    // Scene 视图中可拖动每个 Spawn 点
    //-----------------------------------
    private void OnSceneGUI()
    {
        LootSpawnRegion region = (LootSpawnRegion)target;
        if (region == null)
        {
            return;
        }

        List<LootSpawnRegion.LootSpawnPointData> points = region.SpawnPoints;
        if (points == null)
        {
            return;
        }

        Transform regionTransform = region.transform;

        for (int i = 0; i < points.Count; i++)
        {
            LootSpawnRegion.LootSpawnPointData point = points[i];
            if (point == null)
            {
                continue;
            }

            Vector3 worldPos = regionTransform.TransformPoint(point.m_LocalPosition);
            Quaternion worldRot = regionTransform.rotation;

            EditorGUI.BeginChangeCheck();

            // 可拖动的 Handle
            Vector3 newWorldPos = Handles.PositionHandle(worldPos, worldRot);

            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(region, "Move Loot Spawn Point");
                Vector3 newLocalPos = regionTransform.InverseTransformPoint(newWorldPos);
                point.m_LocalPosition = newLocalPos;
                EditorUtility.SetDirty(region);
            }
        }
    }

    //-----------------------------------
    // 一键贴地：对所有 SpawnPoint 执行
    // groundPos = Utility.GetGroundPosCompound(originalPos)
    //-----------------------------------
    private void AlignAllSpawnPointsToGround(LootSpawnRegion region)
    {
        List<LootSpawnRegion.LootSpawnPointData> points = region.SpawnPoints;
        if (points == null || points.Count == 0)
        {
            return;
        }

        Transform regionTransform = region.transform;

        Undo.RecordObject(region, "Align Spawn Points To Ground");

        for (int i = 0; i < points.Count; i++)
        {
            LootSpawnRegion.LootSpawnPointData point = points[i];
            if (point == null)
            {
                continue;
            }

            // 1. 原始世界坐标
            Vector3 worldPos = regionTransform.TransformPoint(point.m_LocalPosition);

            const string SnapLayerName = "Ground";   // 来自编辑器或配置

            LayerMask SnapLayers = LayerMask.GetMask(SnapLayerName);
            Vector3 rayStartPos = new Vector3(worldPos.x, worldPos.y + 100.0f, worldPos.z);
            if (Physics.Raycast(rayStartPos, Vector3.down, out RaycastHit hit, Mathf.Infinity, SnapLayers))
            {
                point.m_LocalPosition = regionTransform.InverseTransformPoint(hit.point);
            }
        }

        EditorUtility.SetDirty(region);
    }
}
#endif
