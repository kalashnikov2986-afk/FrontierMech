using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

[CustomEditor(typeof(TeamSpawner))]
public class TeamSpawnerEditor : Editor
{
    //-----------------------------------
    // Inspector 绘制
    //-----------------------------------
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        GUILayout.Space(8.0f);

        TeamSpawner region = (TeamSpawner)target;
        if (region == null)
        {
            return;
        }

        if (GUILayout.Button("Arrange Spawn Points: NxN Grid (方阵排布)"))
        {
            ArrangeSpawnPointsGrid(region);
            AlignAllSpawnPointsToGround(region);
        }

        if (GUILayout.Button("Arrange Spawn Points: Uniform Disk (圆形内均匀)"))
        {
            ArrangeSpawnPointsDisk(region);
            AlignAllSpawnPointsToGround(region);
        }

        GUILayout.Space(6.0f);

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
        TeamSpawner region = (TeamSpawner)target;
        if (region == null)
        {
            return;
        }

        List<Vector3> points = region.m_SpawnPoints;
        if (points == null)
        {
            return;
        }

        Transform regionTransform = region.transform;

        for (int i = 0; i < points.Count; i++)
        {
            Vector3 point = points[i];

            Vector3 worldPos = regionTransform.TransformPoint(point);
            Quaternion worldRot = regionTransform.rotation;

            EditorGUI.BeginChangeCheck();
            Vector3 newWorldPos = Handles.PositionHandle(worldPos, worldRot);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(region, "Move Spawn Point");
                Vector3 newLocalPos = regionTransform.InverseTransformPoint(newWorldPos);
                region.m_SpawnPoints[i] = newLocalPos;
                EditorUtility.SetDirty(region);
            }
        }
    }
    //-----------------------------------
    // 方阵排布：以 TeamSpawner 原点(本地 0,0,0)为中心
    // N = ceil(sqrt(count))
    // spacing 来自 region.m_ArrangeSpacing
    //-----------------------------------
    private void ArrangeSpawnPointsGrid(TeamSpawner region)
    {
        List<Vector3> points = region.m_SpawnPoints;
        if (points == null || points.Count == 0)
        {
            return;
        }

        int count = points.Count;
        int n = Mathf.CeilToInt(Mathf.Sqrt(count));
        if (n <= 0)
        {
            return;
        }

        float spacing = Mathf.Max(0.1f, region.m_ArrangeSpacing);

        // 以本地原点为中心
        float startX = -spacing * (n - 1) * 0.5f;
        float startZ = -spacing * (n - 1) * 0.5f;

        Undo.RecordObject(region, "Arrange Spawn Points Grid");

        for (int i = 0; i < count; i++)
        {
            int row = i / n;
            int col = i % n;

            Vector3 old = points[i];
            float x = startX + col * spacing;
            float z = startZ + row * spacing;

            points[i] = new Vector3(x, old.y, z);
        }

        EditorUtility.SetDirty(region);
    }

    //-----------------------------------
    // 圆形内均匀排布（圆盘）：以 TeamSpawner 原点为中心
    // spacing 来自 region.m_ArrangeSpacing
    // 半径用“每点占用面积 ~ spacing^2”推导：pi R^2 = count * spacing^2
    // => R = spacing * sqrt(count / pi)
    //-----------------------------------
    private void ArrangeSpawnPointsDisk(TeamSpawner region)
    {
        List<Vector3> points = region.m_SpawnPoints;
        if (points == null || points.Count == 0)
        {
            return;
        }

        int count = points.Count;
        float spacing = Mathf.Max(0.1f, region.m_ArrangeSpacing);

        // 以本地原点为中心
        float centerX = 0.0f;
        float centerZ = 0.0f;

        // 用 spacing 推导一个合适半径（圆盘内“均匀密度”）
        float radius = spacing * Mathf.Sqrt(count / Mathf.PI);

        // Vogel / Fibonacci Disk
        float goldenAngle = Mathf.PI * (3.0f - Mathf.Sqrt(5.0f));

        Undo.RecordObject(region, "Arrange Spawn Points Disk");

        for (int i = 0; i < count; i++)
        {
            Vector3 old = points[i];

            // 面积均匀：r = sqrt(t) * R
            float t = (i + 0.5f) / count;
            float r = Mathf.Sqrt(t) * radius;
            float a = i * goldenAngle;

            float x = centerX + r * Mathf.Cos(a);
            float z = centerZ + r * Mathf.Sin(a);

            points[i] = new Vector3(x, old.y, z);
        }

        EditorUtility.SetDirty(region);
    }
    //-----------------------------------
    // 一键贴地：对所有 SpawnPoint 执行
    //-----------------------------------
    private void AlignAllSpawnPointsToGround(TeamSpawner region)
    {
        List<Vector3> points = region.m_SpawnPoints;
        if (points == null || points.Count == 0)
        {
            return;
        }

        Transform regionTransform = region.transform;

        Undo.RecordObject(region, "Align Spawn Points To Ground");

        for (int i = 0; i < points.Count; i++)
        {
            Vector3 point = points[i];

            Vector3 worldPos = regionTransform.TransformPoint(point);

            const string SnapLayerName = "Ground";
            LayerMask SnapLayers = LayerMask.GetMask(SnapLayerName);

            Vector3 rayStartPos = new Vector3(worldPos.x, worldPos.y + 100.0f, worldPos.z);
            RaycastHit hit;
            if (Physics.Raycast(rayStartPos, Vector3.down, out hit, Mathf.Infinity, SnapLayers))
            {
                points[i] = regionTransform.InverseTransformPoint(hit.point);
            }
        }

        EditorUtility.SetDirty(region);
    }
}
