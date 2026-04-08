using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
public partial class MapChunk
{
    private const float m_GizmoMaxDistance = 150.0f;
#if UNITY_EDITOR
    // ----------------------------------------
    // 编辑器调试：在 Scene 视图中绘制 Gizmos
    // ----------------------------------------
    private void OnDrawGizmosSelected()
    {
        Camera sceneCamera = GetSceneViewCamera();
        if (sceneCamera == null)
        {
            return;
        }
        Vector3 camPos = sceneCamera.transform.position;
        float maxDist = m_GizmoMaxDistance;
        float maxDistSqr = maxDist * maxDist;
        // 绘制入口点（绿色）和出口点（红色）
        Draw(m_Entrance,  Color.green,  true);
        Draw(m_Exit,  Color.red, false);

        // 绘制格子点（绿色：空闲，红色：已占用）
        if (m_GridDataCollection == null || m_GridDataCollection.gridDataList == null) return;

        foreach (GridData gridData in m_GridDataCollection.gridDataList)
        {
            Vector3 worldPos = GetWorldWithNoiseByWorldGrid(gridData.m_GridPosition, gridData.m_Height);

            // 距离太远就不画
            float sqr = (worldPos - camPos).sqrMagnitude;
            if (sqr > maxDistSqr)
            {
                continue;
            }

            Gizmos.color = Color.green;// gridData.m_Unit == null ? Color.green : Color.red;
            Gizmos.DrawSphere(worldPos, 0.5f);

            Handles.Label(worldPos + Vector3.up * 1.0f,
                $"({gridData.m_GridPosition.x},{gridData.m_GridPosition.y}, {gridData.m_Value:F2})",
                new GUIStyle() { fontSize = 12, normal = new GUIStyleState() { textColor = Color.white } });
        }
    }
    // 绘制入口/出口点及其朝向箭头
    private void Draw(ChunkSocket socket, Color color, bool Enter)
    {
        Gizmos.color = new Color(color.r, color.g, color.b, 0.95f);

        Gizmos.DrawSphere(socket.m_Point.position, 0.5f);

        // 绘制朝向箭头
        Vector3 dir = DirToVector(socket.m_Direction);
        Gizmos.DrawLine(socket.m_Point.position, socket.m_Point.position + dir * 1.4f);

        string label = Enter ? $"(Enter:{socket.m_Direction})" : $"(Exit:{socket.m_Direction})";
        Handles.Label(socket.m_Point.position + Vector3.up * 2.0f,
            label,
            new GUIStyle() { fontSize = 40, normal = new GUIStyleState() { textColor = color } });
    }
    private static Vector3 DirToVector(CardinalDir d) =>
        d switch
        {
            CardinalDir.North => new Vector3(0, 0, 1),
            CardinalDir.East => new Vector3(1, 0, 0),
            CardinalDir.South => new Vector3(0, 0, -1),
            _ => new Vector3(-1, 0, 0), // West
        };

    // =====================================================================
    // 编辑器工具：生成格子数据（基于 NavMesh 和物理检测）
    // =====================================================================
    public void GenerateGridData()
    {
        int groundArea = NavMesh.GetAreaFromName("Ground");
        int groundAreaMask = 1 << groundArea;
        //float maxDistance = GameConstants.m_GridOffsetDistance;

        LayerMask ExcludeLayerMask = 1 << LayerMask.NameToLayer("Obstacle");
        LayerMask HasObstacleCoverLayerMask = 1 << LayerMask.NameToLayer("Obstacle");
        LayerMask layerMask = 1 << LayerMask.NameToLayer("Ground") | 1 << LayerMask.NameToLayer("Obstacle");
        int groundLayer = LayerMask.NameToLayer("Ground");
        int obstacleLayer = LayerMask.NameToLayer("Obstacle");
        //int obstacleLayer = LayerMask.NameToLayer("Obstacle");

        m_GridDataCollection.gridDataList = new List<GridData>();
        int halfSizeX = GridDataCellCount().x / 2;
        int halfSizeY = GridDataCellCount().y / 2;

        for (int x = -halfSizeX; x <= halfSizeX; x++)
        {
            for (int y = -halfSizeY; y <= halfSizeY; y++)
            {
                Vector2Int gridPos = new Vector2Int(x, y);
                Vector3 worldPos = GetWorldWithNoiseByWorldGrid(gridPos, 0);

                // 从高空往下射线检测
                Ray ray = new Ray(new Vector3(worldPos.x, 500f, worldPos.z), Vector3.down);

                if (Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, layerMask))
                {
                    if (NavMesh.SamplePosition(hit.point, out NavMeshHit hitNav, GameConstants.m_GridNavMeshDistance, groundAreaMask))
                    {
                        if (hit.collider.gameObject.layer == groundLayer || hit.collider.gameObject.layer == obstacleLayer)
                        {
                            Vector3 interestPoint = hit.point;
                            bool hasNearObstacle = IsNearObstacleOnXZCircle( interestPoint, GameConstants.m_GridObstacleOffDistance, ExcludeLayerMask);
                            if (!hasNearObstacle)
                            {
                                bool canWalk = false;
                                for (int i = 0; i < m_WalkableTestPts.Count; ++i)
                                {
                                    Vector3 pointA = m_WalkableTestPts[i].position;
                                    Vector3 pointB = new Vector3(worldPos.x, hit.point.y, worldPos.z);

                                    canWalk = UtilityNavMesh.IsPathWalkable(
                                                    pointA,
                                                    pointB,
                                                    GameConstants.m_GridNavWalkableMeshDistance,
                                                    groundAreaMask);
                                    if (canWalk)
                                    {
                                        // 掩体检测
                                        float value = 0.0f;
                                        float nearest = GetNearestObstacleDistanceOnXZCircle(
                                                            interestPoint,
                                                            GameConstants.m_CoverObstacleDistance,
                                                            HasObstacleCoverLayerMask);

                                        if (nearest < float.MaxValue)
                                        {
                                            value = 1.0f - Mathf.Clamp01(
                                                (nearest - GameConstants.m_GridObstacleOffDistance) /
                                                (GameConstants.m_CoverObstacleDistance - GameConstants.m_GridObstacleOffDistance));
                                        }

                                        GridData gridData = new GridData(gridPos, hit.point.y, value);
                                        m_GridDataCollection.gridDataList.Add(gridData);
                                        break;
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }
        // 标记资源已修改，自动保存
        EditorUtility.SetDirty(m_GridDataCollection);
        AssetDatabase.SaveAssets();
        Debug.Log("Grid data generated and saved.");
    }
    private static Camera GetSceneViewCamera()
    {
        if (SceneView.lastActiveSceneView != null)
        {
            return SceneView.lastActiveSceneView.camera;
        }

        // 有时在 Game 视图里也会调用 Gizmos，这里兜底一下
        return Camera.current;
    }

    private const int m_ObstacleCircleRayCount = 24;
    private const float m_ObstacleCircleRayHeight = 0.6f;
    private const float m_ObstacleNormalYAbsMax = 0.65f; // 越小越“只认墙面”，0=纯垂直面

    private static bool IsNearObstacleOnXZCircle(Vector3 center, float radius, int obstacleLayerMask)
    {
        Vector3 origin = center + Vector3.up * m_ObstacleCircleRayHeight;
        float step = Mathf.PI * 2.0f / m_ObstacleCircleRayCount;

        for (int i = 0; i < m_ObstacleCircleRayCount; ++i)
        {
            float angle = step * i;
            Vector3 dir = new Vector3(Mathf.Cos(angle), 0.0f, Mathf.Sin(angle));

            if (Physics.Raycast(origin,
                                dir,
                                out RaycastHit hit,
                                radius,
                                obstacleLayerMask,
                                QueryTriggerInteraction.Ignore))
            {
                // 命中法线越接近水平面(|y|越大)越像地面；越接近垂直面(|y|越小)越像墙
                if (Mathf.Abs(hit.normal.y) < m_ObstacleNormalYAbsMax)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static float GetNearestObstacleDistanceOnXZCircle(Vector3 center, float radius, int obstacleLayerMask)
    {
        Vector3 origin = center + Vector3.up * m_ObstacleCircleRayHeight;
        float step = Mathf.PI * 2.0f / m_ObstacleCircleRayCount;

        float nearest = float.MaxValue;

        for (int i = 0; i < m_ObstacleCircleRayCount; ++i)
        {
            float angle = step * i;
            Vector3 dir = new Vector3(Mathf.Cos(angle), 0.0f, Mathf.Sin(angle));

            if (Physics.Raycast(origin,
                                dir,
                                out RaycastHit hit,
                                radius,
                                obstacleLayerMask,
                                QueryTriggerInteraction.Ignore))
            {
                if (Mathf.Abs(hit.normal.y) < m_ObstacleNormalYAbsMax)
                {
                    if (hit.distance < nearest)
                    {
                        nearest = hit.distance;
                    }
                }
            }
        }

        return nearest;
    }
#endif
}
