using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

//-----------------------------------
// LevelMapGridManager
// - 全局网格管理器（单字典）
// - 统一维护所有 Chunk 的 GridData → 世界格子索引(Vector2Int)
// - 提供：加载/释放、查询、单位注册、范围搜索与评分
//-----------------------------------
public class LevelMapGridManager : MonoBehaviour
{
    public static LevelMapGridManager Instance { get; private set; }

    //-----------------------------------
    // 全局网格字典
    // - Key：世界格子索引 (ix=floor(x/cell), iy=floor(z/cell))
    // - Value：运行时 GridData 容器（含来源Chunk、占用单位等）
    //-----------------------------------
    private readonly Dictionary<Vector2Int, GridDataRuntime> m_AllGrids =
        new Dictionary<Vector2Int, GridDataRuntime>();

    // 网格评分评估器
    private GridVisibleEvaluator m_VisibleEvaluator;
    private GridCoverEvaluator m_CoverEvaluator;
    private GridDistanceEvaluator m_DistanceEvaluator;
    private GridPreferPositionEvaluator m_PreferPositionEvaluator;
    private GridCombatPreferenceEvaluator m_CombatPreferenceEvaluator;

    [Header("默认格子")]
    public GridDataCollection m_InitialGridDataCollection;
    [Header("可行走性测试点集合")]
    public List<Transform> m_WalkableTestPts;
    public const float m_GizmoMaxDistance = 100.0f;

    public Vector2 m_DefaultGridChunkSize = new Vector2(1024.0f, 1024.0f); // 地图块大小（单位：米）

    //-----------------------------------
    // Awake
    // - 单例初始化；重复实例直接销毁（BUGFIX）
    //-----------------------------------
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            Initialize();
        }
        else
        {
            Instance.Initialize();
        }
    }

    //-----------------------------------
    // OnDestroy
    // - 清理单例引用
    //-----------------------------------
    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    //-----------------------------------
    // Initialize
    // - 构建评估器；清空全局网格字典（BUGFIX：防残留）
    //-----------------------------------
    private void Initialize()
    {
        m_VisibleEvaluator = new GridVisibleEvaluator();
        m_CoverEvaluator = new GridCoverEvaluator();
        m_DistanceEvaluator = new GridDistanceEvaluator();
        m_PreferPositionEvaluator = new GridPreferPositionEvaluator();
        m_CombatPreferenceEvaluator = new GridCombatPreferenceEvaluator();

        m_AllGrids.Clear(); // BUGFIX: 场景切换/重复加载时清空旧数据
        ProcessInitialData();
    }
    private void ProcessInitialData()
    {
        if (m_InitialGridDataCollection)
        {
            foreach (GridData grid in m_InitialGridDataCollection.gridDataList)
            {
                Vector2Int worldCell = ComputeWorldCellIndexFromChunkLocal(null, grid.m_GridPosition);
                GridDataRuntime gdr = new GridDataRuntime
                {
                    m_GridData = grid,
                    m_Chunk = null,
                };
                m_AllGrids[worldCell] = gdr; // 覆盖式插入，避免重复加载冲突
            }
        }
    }
    //-----------------------------------
    // AddMapGrid
    // - 将 Chunk 的所有 GridData 映射进全局字典（覆盖式插入）
    //-----------------------------------
    public void AddMapGrid(MapChunk chunkInstance)
    {
        if (!chunkInstance || chunkInstance.m_GridDataCollection == null ||
            chunkInstance.m_GridDataCollection.gridDataList == null)
            return;

        foreach (GridData grid in chunkInstance.m_GridDataCollection.gridDataList)
        {
            Vector2Int worldCell = ComputeWorldCellIndexFromChunkLocal(chunkInstance, grid.m_GridPosition);
            GridDataRuntime gdr = new GridDataRuntime
            {
                m_GridData = grid,
                m_Chunk = chunkInstance
            };
            m_AllGrids[worldCell] = gdr; // 覆盖式插入，避免重复加载冲突
        }
    }

    //-----------------------------------
    // RemoveMapGrid
    // - 从全局字典移除该 Chunk 的所有网格条目
    //-----------------------------------
    public void RemoveMapGrid(MapChunk chunkInstance)
    {
        if (!chunkInstance || chunkInstance.m_GridDataCollection == null ||
            chunkInstance.m_GridDataCollection.gridDataList == null)
            return;

        foreach (GridData grid in chunkInstance.m_GridDataCollection.gridDataList)
        {
            Vector2Int worldCell = ComputeWorldCellIndexFromChunkLocal(chunkInstance, grid.m_GridPosition);
            m_AllGrids.Remove(worldCell);
        }
    }

    //-----------------------------------
    // GetGrid
    // - 世界坐标 → GridDataRuntime（无则返回 null）
    //-----------------------------------
    public GridDataRuntime GetGrid(Vector3 worldPosition)
    {
        Vector2Int cell = WorldToCellIndex(worldPosition);
        return m_AllGrids.TryGetValue(cell, out GridDataRuntime grid) ? grid : null;
    }

    //-----------------------------------
    // IsGridTaken
    // - 该世界位置对应格子是否被单位占用
    //-----------------------------------
    public bool IsGridTaken(Vector3 worldPosition)
    {
        GridDataRuntime g = GetGrid(worldPosition);
        return g != null && g.m_Unit != null;
    }

    //-----------------------------------
    // RegisterUnit
    // - 在对应世界格子注册单位；若已占用则报警并返回 null（BUGFIX）
    //-----------------------------------
    public GridDataRuntime RegisterUnit(PawnAISystem unit, Vector3 worldPosition)
    {
        GridDataRuntime grid = GetGrid(worldPosition);
        if (grid == null)
        {
            Debug.LogWarning($"[LevelMapGridManager] No grid at world pos {worldPosition}");
            return null;
        }
        if (grid.m_Unit != null)
        {
            Debug.LogWarning($"[LevelMapGridManager] Grid already taken at {worldPosition} by {grid.m_Unit.GetUnitCore().name}"); // BUGFIX
            return null;
        }
        grid.m_Unit = unit;
        return grid;
    }

    //-----------------------------------
    // UnregisterUnit
    // - 从指定格子移除该单位的占用标记
    //-----------------------------------
    public void UnregisterUnit(PawnAISystem unit, GridDataRuntime grid)
    {
        if (grid != null && grid.m_Unit == unit)
        {
            grid.m_Unit = null;
        }
    }

    //-----------------------------------
    // GetGridsWithinDistance
    // - 圆形范围搜索（可跨 Chunk），可选择忽略已占用
    //-----------------------------------
    public List<GridDataRuntime> GetGridsWithinDistance(Vector3 center, float distance, bool ignoreTaken = false)
    {
        List<GridDataRuntime> result = new List<GridDataRuntime>();
        float cell = Mathf.Max(0.0001f, GameConstants.m_GridDataCellSize); // BUGFIX: 防除0
        int radiusCells = (int)Math.Round(distance / cell);
        Vector2Int centerCell = WorldToCellIndex(center);

        for (int dx = -radiusCells; dx <= radiusCells; dx++)
        {
            for (int dy = -radiusCells; dy <= radiusCells; dy++)
            {
                Vector2Int c = new Vector2Int(centerCell.x + dx, centerCell.y + dy);
                if (!m_AllGrids.TryGetValue(c, out GridDataRuntime grid)) 
                    continue;

                Vector3 gridCenter = GetWorldWithNoiseByWorldGrid(grid.m_Chunk, c, grid.m_GridData.m_Height);
                if (Utility.PlaneDistance(gridCenter, center) > distance) 
                    continue;

                if (ignoreTaken && grid.m_Unit != null) continue;
                result.Add(grid);
            }
        }
        return result;
    }

    //-----------------------------------
    // ComputeWorldCellIndexFromChunkLocal
    // - Chunk 本地格子坐标 → 世界格子索引
    //-----------------------------------
    private Vector2Int ComputeWorldCellIndexFromChunkLocal(MapChunk chunk, Vector2Int local)
    {
        float cell = Mathf.Max(0.0001f, GameConstants.m_GridDataCellSize); // BUGFIX: 防除0
        int X = local.x;
        int Z = local.y;
        if (chunk != null)
        {
            X += (int)Math.Round(chunk.transform.position.x / cell);
            Z += (int)Math.Round(chunk.transform.position.z / cell);
        }
        return new Vector2Int(X, Z);
    }

    //-----------------------------------
    // WorldToCellIndex
    // - 世界坐标 → 世界格子索引
    //-----------------------------------、
    ///*
    private Vector2Int WorldToCellIndex(Vector3 worldPos)
    {
        float cell = Mathf.Max(0.0001f, GameConstants.m_GridDataCellSize); // BUGFIX: 防除0
        int ix = (int)Math.Round(worldPos.x / cell);
        int iy = (int)Math.Round(worldPos.z / cell);
        return new Vector2Int(ix, iy);
    }
    //*/

    //-----------------------------------
    // GetWorldPositionFromWorldCell
    // - 世界格子索引 → 世界中心点坐标（无噪声）
    //-----------------------------------
    /*
    private Vector3 GetWorldPositionFromWorldCell(Vector2Int worldCell, float height = 0f)
    {
        float cell = Mathf.Max(0.0001f, GameConstants.m_GridDataCellSize); // BUGFIX
        float x = (worldCell.x + 0.5f) * cell;
        float z = (worldCell.y + 0.5f) * cell;
        return new Vector3(x, height, z);
    }
    */
    /*
    //-----------------------------------
    // GetWorldPosition
    // - 已知 Chunk+本地格子 → 世界中心点坐标（无噪声）
    //-----------------------------------
    public Vector3 GetWorldPosition(MapChunk chunk, Vector2Int gridPosition, float height = 0f)
    {
        float cell = Mathf.Max(0.0001f, GameConstants.m_GridDataCellSize); // BUGFIX
        Vector3 start = GameConstants.m_GridDataStartOffset;

        float x = chunk.transform.position.x + start.x + (gridPosition.x + 0.5f) * cell;
        float z = chunk.transform.position.z + start.z + (gridPosition.y + 0.5f) * cell;
        return new Vector3(x, height, z);
    }
    */
    //-----------------------------------
    // GetGridCenterWithNoise (static)
    // - 已知 Chunk+本地格子 → 世界中心点坐标（带噪声）
    //-----------------------------------
    public static Vector3 GetWorldWithNoiseByWorldGrid(MapChunk chunk, Vector2Int worldGrid, float height)
    {
        float cell = Mathf.Max(0.0001f, GameConstants.m_GridDataCellSize); // BUGFIX

        float worldX = worldGrid.x * cell;
        float worldZ = worldGrid.y * cell;
        float localX = worldX;
        float localZ = worldZ;
        float heightOffset = 0;
        if (chunk != null)
        {
            localX -= chunk.transform.position.x;
            localZ -= chunk.transform.position.z;
            heightOffset = chunk.transform.localPosition.y;
        }
        float a = localX * GameConstants.m_GridNoiseScale;
        float b = localZ * GameConstants.m_GridNoiseScale + 1000f;
        float c = localZ * GameConstants.m_GridNoiseScale + 500f;
        float d = localX * GameConstants.m_GridNoiseScale + 2000f;

        float noiseX = Mathf.PerlinNoise(HashX(a, b) * 1000f, HashX(b, a) * 1000f) - 0.5f;
        float noiseZ = Mathf.PerlinNoise(HashY(a, b) * 1000f, HashY(b, a) * 1000f) - 0.5f;

        float adjustedX = worldX + noiseX * cell * 0.95f;
        float adjustedZ = worldZ + noiseZ * cell * 0.95f;

        return new Vector3(adjustedX, height + heightOffset, adjustedZ);
    }

    private static float HashX(float x, float y)
    {
        return Mathf.Abs(Mathf.Sin(x * 12.9898f + y * 78.233f) * 43758.5453f) % 1f;
    }
    private static float HashY(float x, float y)
    {
        return Mathf.Abs(Mathf.Sin(x * 22.9898f + y * 48.233f) * 73758.5453f) % 1f;
    }

    //-----------------------------------
    // EvaluateGrid
    // - 计算网格综合评分（0~1）：距离/偏好/掩体/可见性/战斗偏好
    //-----------------------------------
    public float EvaluateGrid(GridDataRuntime grid, GridSearchParams searchParams)
    {
        float score = 0f, maxScore = 0f;

        float value = m_DistanceEvaluator.Evaluate(grid, searchParams);
        score += value * m_DistanceEvaluator.Weight; maxScore += m_DistanceEvaluator.Weight;

        if (searchParams.m_bHavePreferPosition)
        {
            value = m_PreferPositionEvaluator.Evaluate(grid, searchParams);
            score += value * m_PreferPositionEvaluator.Weight; maxScore += m_PreferPositionEvaluator.Weight;
        }
        if (searchParams.m_UseObstacleCover)
        {
            value = m_CoverEvaluator.Evaluate(grid, searchParams);
            score += value * m_CoverEvaluator.Weight; maxScore += m_CoverEvaluator.Weight;
        }
        if (searchParams.m_bHaveTarget)
        {
            value = m_VisibleEvaluator.Evaluate(grid, searchParams);
            score += value * m_VisibleEvaluator.Weight; maxScore += m_VisibleEvaluator.Weight;

            value = m_CombatPreferenceEvaluator.Evaluate(grid, searchParams);
            score += value * m_CombatPreferenceEvaluator.Weight; maxScore += m_CombatPreferenceEvaluator.Weight;
        }

        float finalScore = score / maxScore;

        if (searchParams != null && searchParams.m_OldGrid != null && searchParams.m_OldGrid == grid)
        {
            int repeatCount = searchParams.m_OldGridRepeatCount + 1;
            float decay = Mathf.Pow(GameConstants.FindGridOldScoreRate, repeatCount);
            finalScore *= decay;
        }

        return finalScore;
    }

    public void GenerateGridData()
    {
        int groundArea = NavMesh.GetAreaFromName("Ground");
        int groundAreaMask = 1 << groundArea;
        //float maxDistance = GameConstants.m_GridOffsetDistance;

        LayerMask ExcludeLayerMask = 1 << LayerMask.NameToLayer("Obstacle");
        LayerMask HasObstacleCoverLayerMask = 1 << LayerMask.NameToLayer("Obstacle");
        LayerMask layerMask = 1 << LayerMask.NameToLayer("Ground") | 1 << LayerMask.NameToLayer("Obstacle");
        int groundLayer = LayerMask.NameToLayer("Ground");

        Vector2Int DefaultGridDataCellCount = new Vector2Int((int)(m_DefaultGridChunkSize.x / GameConstants.m_GridDataCellSize), (int)(m_DefaultGridChunkSize.y / GameConstants.m_GridDataCellSize));

        m_InitialGridDataCollection.gridDataList = new List<GridData>();
        int halfSizeX = DefaultGridDataCellCount.x / 2;
        int halfSizeY = DefaultGridDataCellCount.y / 2;

        for (int x = -halfSizeX; x <= halfSizeX; x++)
        {
            for (int y = -halfSizeY; y <= halfSizeY; y++)
            {
                Vector2Int gridPos = new Vector2Int(x, y);
                Vector3 worldPos = GetWorldWithNoiseByWorldGrid(null, gridPos, 0);

                // 从高空往下射线检测
                Ray ray = new Ray(new Vector3(worldPos.x, 500f, worldPos.z), Vector3.down);

                if (Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, layerMask))
                {
                    if (NavMesh.SamplePosition(hit.point, out NavMeshHit hitNav, GameConstants.m_GridNavMeshDistance, groundAreaMask))
                    {
                        if (hit.collider.gameObject.layer == groundLayer)
                        {
                            Vector3 interestPoint = hit.point;
                            Collider[] obstacles = Physics.OverlapSphere(interestPoint, GameConstants.m_GridObstacleOffDistance, ExcludeLayerMask);

                            if (obstacles.Length == 0)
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
                                        Collider[] coverObs = Physics.OverlapSphere(interestPoint, GameConstants.m_CoverObstacleDistance, HasObstacleCoverLayerMask);
                                        float value = 0;

                                        if (coverObs.Length > 0)
                                        {
                                            float nearest = float.MaxValue;
                                            for (int k = 0; k < coverObs.Length; ++k)
                                            {
                                                Vector3 closest = coverObs[k].bounds.ClosestPoint(interestPoint);
                                                float distance = Utility.PlaneDistance(interestPoint, closest);
                                                if (nearest > distance) nearest = distance;
                                            }
                                            value = 1.0f - Mathf.Clamp01((nearest - GameConstants.m_GridObstacleOffDistance) /
                                                                         (GameConstants.m_CoverObstacleDistance - GameConstants.m_GridObstacleOffDistance));
                                        }

                                        GridData gridData = new GridData(gridPos, hit.point.y, value);
                                        m_InitialGridDataCollection.gridDataList.Add(gridData);
                                        break;
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }
#if UNITY_EDITOR
        // 标记资源已修改，自动保存
        EditorUtility.SetDirty(m_InitialGridDataCollection);

        AssetDatabase.SaveAssets();
#endif
        Debug.Log("Grid data generated and saved.");
    }
     
#if UNITY_EDITOR
    // =====================================================================
    // 编辑器调试：在 Scene 视图中绘制 Gizmos
    // =====================================================================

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

        // 绘制格子点（绿色：空闲，红色：已占用）
        if (m_InitialGridDataCollection == null || m_InitialGridDataCollection.gridDataList == null) return;

        foreach (GridData gridData in m_InitialGridDataCollection.gridDataList)
        {
            Vector3 worldPos = GetWorldWithNoiseByWorldGrid(null, gridData.m_GridPosition, gridData.m_Height);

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
    private void Draw(List<ChunkSocket> list, Color color, bool Enter)
    {
        if (list == null) return;
        Gizmos.color = new Color(color.r, color.g, color.b, 0.95f);

        foreach (ChunkSocket s in list)
        {
            if (!s.m_Point) continue;
            Gizmos.DrawSphere(s.m_Point.position, 0.5f);

            // 绘制朝向箭头
            Vector3 dir = DirToVector(s.m_Direction);
            Gizmos.DrawLine(s.m_Point.position, s.m_Point.position + dir * 1.4f);

            string label = Enter ? $"(Enter:{s.m_Direction})" : $"(Exit:{s.m_Direction})";
            Handles.Label(s.m_Point.position + Vector3.up * 2.0f,
                label,
                new GUIStyle() { fontSize = 40, normal = new GUIStyleState() { textColor = color } });
        }
    }
    private static Vector3 DirToVector(CardinalDir d) =>
        d switch
        {
            CardinalDir.North => new Vector3(0, 0, 1),
            CardinalDir.East => new Vector3(1, 0, 0),
            CardinalDir.South => new Vector3(0, 0, -1),
            _ => new Vector3(-1, 0, 0), // West
        };
    public static Camera GetSceneViewCamera()
    {
        if (SceneView.lastActiveSceneView != null)
        {
            return SceneView.lastActiveSceneView.camera;
        }

        // 有时在 Game 视图里也会调用 Gizmos，这里兜底一下
        return Camera.current;
    }
#endif
}
