using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

//-----------------------------------
// 敌人生成点管理器
//-----------------------------------
public class SpawnPointManager : StaticSpatialGridManager<SpawnPoint>
{
    public static SpawnPointManager Instance { get; private set; }

    private readonly List<SpawnPoint> m_QueryBuffer = new List<SpawnPoint>(256);
    private NavMeshPath m_SharedPath;

    private void Awake()
    {
        Instance = this;
        m_SharedPath = new NavMeshPath();
        Initialize();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    protected override void Initialize()
    {
        base.Initialize();
    }

    //-----------------------------------
    // 查询：找一个最合适的点
    //-----------------------------------
    public bool TryFindBestSpawnPoint(SpawnPointQuery query, out SpawnPoint bestPoint)
    {
        bestPoint = null;

        Vector2Int centerCell = GetCell(query.m_Origin);
        FillObjectsWithinCellRange(centerCell, Mathf.Max(0, query.m_CellRange), m_QueryBuffer);

        float bestScore = float.MinValue;

        int i = 0;
        while (i < m_QueryBuffer.Count)
        {
            SpawnPoint point = m_QueryBuffer[i];

            if (!PassIntentFilter(point, query.m_Intent))
            {
                i++;
                continue;
            }

            if (!point.IsAvailableForThreat(query.m_ThreatKind))
            {
                i++;
                continue;
            }

            Vector3 pointPos = point.GetSpatialPosition();

            float worldDistance = Vector3.Distance(query.m_Origin, pointPos);
            if (worldDistance < query.m_MinWorldDistance || worldDistance > query.m_MaxWorldDistance)
            {
                i++;
                continue;
            }

            if (query.m_RequireHidden && IsVisibleToAnyObserver(pointPos, query))
            {
                i++;
                continue;
            }

            float pathDistance;
            float detourRatio;
            if (!TryCalculatePathDistance(pointPos, query.m_PathTarget, query, out pathDistance, out detourRatio))
            {
                i++;
                continue;
            }

            if (pathDistance < query.m_MinPathDistance || pathDistance > query.m_MaxPathDistance)
            {
                i++;
                continue;
            }

            if (detourRatio > query.m_MaxDetourRatio)
            {
                i++;
                continue;
            }

            float score = EvaluatePointScore(point, query, worldDistance, pathDistance, detourRatio);
            if (score > bestScore)
            {
                bestScore = score;
                bestPoint = point;
            }

            i++;
        }

        if (bestPoint == null)
        {
            return false;
        }

        return true;
    }

    //-----------------------------------
    // 过滤：运行时意图
    //-----------------------------------
    private bool PassIntentFilter(SpawnPoint point, SpawnIntent intent)
    {
        SpawnPointRole role = point.GetRole();

        if (intent == SpawnIntent.FrontPressure)
        {
            return role == SpawnPointRole.Front || role == SpawnPointRole.Fallback;
        }

        if (intent == SpawnIntent.Ambush)
        {
            return role == SpawnPointRole.Front || role == SpawnPointRole.Fallback;
        }

        if (intent == SpawnIntent.Flank)
        {
            return role == SpawnPointRole.Flank;
        }

        return false;
    }

    //-----------------------------------
    // 可见性：任一观察者能直视则淘汰
    //-----------------------------------
    private bool IsVisibleToAnyObserver(Vector3 pointPos, SpawnPointQuery query)
    {
        if (query.m_ObserverPositions.Count > 0)
        {
            int i = 0;
            while (i < query.m_ObserverPositions.Count)
            {
                Vector3 observerPos = query.m_ObserverPositions[i];

                if (IsVisibleFromPosition(observerPos, pointPos, query.m_EyeHeight, query.m_ObstacleMask))
                {
                    return true;
                }

                i++;
            }

            return false;
        }

        return IsVisibleFromPosition(query.m_Origin, pointPos, query.m_EyeHeight, query.m_ObstacleMask);
    }

    private bool IsVisibleFromPosition(Vector3 observerWorldPos, Vector3 targetWorldPos, float eyeHeight, LayerMask obstacleMask)
    {
        Vector3 start = observerWorldPos + Vector3.up * eyeHeight;
        Vector3 end = targetWorldPos + Vector3.up * eyeHeight;

        Vector3 delta = end - start;
        float dist = delta.magnitude;
        if (dist < 0.001f)
        {
            return true;
        }

        Vector3 dir = delta / dist;

        RaycastHit hit;
        bool blocked = Physics.Raycast(start, dir, out hit, dist, obstacleMask, QueryTriggerInteraction.Ignore);

        return !blocked;
    }

    //-----------------------------------
    // 路径长度：只接受完整路径
    //-----------------------------------
    private bool TryCalculatePathDistance(Vector3 startPos, Vector3 endPos, SpawnPointQuery query, out float pathDistance, out float detourRatio)
    {
        pathDistance = 0.0f;
        detourRatio = 999.0f;

        NavMeshHit startHit;
        if (!NavMesh.SamplePosition(startPos, out startHit, query.m_NavSampleDistance, query.m_AreaMask))
        {
            return false;
        }

        NavMeshHit endHit;
        if (!NavMesh.SamplePosition(endPos, out endHit, query.m_NavSampleDistance, query.m_AreaMask))
        {
            return false;
        }

        bool ok = NavMesh.CalculatePath(startHit.position, endHit.position, query.m_AreaMask, m_SharedPath);
        if (!ok)
        {
            return false;
        }

        if (m_SharedPath.status != NavMeshPathStatus.PathComplete)
        {
            return false;
        }

        Vector3[] corners = m_SharedPath.corners;
        if (corners == null || corners.Length < 2)
        {
            return false;
        }

        float length = 0.0f;

        int i = 1;
        while (i < corners.Length)
        {
            length += Vector3.Distance(corners[i - 1], corners[i]);
            i++;
        }

        float straightDistance = Vector3.Distance(startHit.position, endHit.position);
        if (straightDistance < 0.1f)
        {
            detourRatio = 1.0f;
        }
        else
        {
            detourRatio = length / straightDistance;
        }

        pathDistance = length;
        return true;
    }

    //-----------------------------------
    // 评分
    //-----------------------------------
    private float EvaluatePointScore(SpawnPoint point, SpawnPointQuery query, float worldDistance, float pathDistance, float detourRatio)
    {
        float distanceScore = EvaluateBandScore(pathDistance, query.m_MinPathDistance, query.m_MaxPathDistance);
        float directionScore = EvaluateDirectionScore(point.GetSpatialPosition(), query);
        float occlusionScore = point.GetOcclusionScore();
        float edgeScore = Mathf.Clamp01(point.GetNavEdgeDistance() / 2.0f);
        float detourScore = 1.0f / Mathf.Max(1.0f, detourRatio);

        float score = 0.0f;
        score += distanceScore * 3.0f;
        score += directionScore * 2.0f;
        score += occlusionScore * 2.0f;
        score += edgeScore * 1.0f;
        score += detourScore * 1.0f;
        score += Random.Range(0.0f, 0.15f);

        return score;
    }

    private float EvaluateBandScore(float value, float min, float max)
    {
        if (max <= min + 0.001f)
        {
            return 1.0f;
        }

        float mid = (min + max) * 0.5f;
        float half = Mathf.Max(0.001f, (max - min) * 0.5f);

        float t = Mathf.Abs(value - mid) / half;
        return 1.0f - Mathf.Clamp01(t);
    }

    private float EvaluateDirectionScore(Vector3 pointPos, SpawnPointQuery query)
    {
        Vector3 flatForward = query.m_Forward;
        flatForward.y = 0.0f;

        if (flatForward.sqrMagnitude < 0.0001f)
        {
            flatForward = Vector3.forward;
        }
        flatForward.Normalize();

        Vector3 flatDir = pointPos - query.m_Origin;
        flatDir.y = 0.0f;

        if (flatDir.sqrMagnitude < 0.0001f)
        {
            return 0.0f;
        }
        flatDir.Normalize();

        float dot = Vector3.Dot(flatForward, flatDir);

        if (query.m_Intent == SpawnIntent.FrontPressure)
        {
            return Mathf.InverseLerp(0.0f, 0.85f, dot);
        }

        if (query.m_Intent == SpawnIntent.Ambush)
        {
            // 第一版里 Ambush 主要靠“更近 + 不可见 + 高遮挡”来成立，
            // 方向权重先弱化，不做复杂细分。
            return 0.6f;
        }

        if (query.m_Intent == SpawnIntent.Flank)
        {
            return 1.0f - Mathf.Abs(dot);
        }

        return 0.35f;
    }
}