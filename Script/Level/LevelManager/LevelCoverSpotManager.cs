using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// LevelCoverSpotManager
// - 管理掩体点：网格索引、范围查询、评分评估
//-----------------------------------
public class LevelCoverSpotManager : MonoBehaviour
{
    public static LevelCoverSpotManager Instance { get; private set; }

    [SerializeField] private int m_GridSize = 10; // 网格边长（可在 Inspector 调整）

    // Spot grid
    private readonly Dictionary<Vector2Int, HashSet<CoverSpot>> m_CoverSpotGrid =
        new Dictionary<Vector2Int, HashSet<CoverSpot>>();

    // Spot evaluators
    private CoverSpotStaticValueEvaluator m_StaticValueEvaluator;
    private CoverSpotVisibleEvaluator m_VisibleEvaluator;
    private CoverSpotDirectionEvaluator m_DirectionEvaluator;
    private CoverSpotDistanceEvaluator m_DistanceEvaluator;
    private CoverSpotPreferPositionEvaluator m_PreferPositionEvaluator;
    private CoverSpotCombatPreferenceEvaluator m_CombatPreferenceEvaluator;

    //-----------------------------------
    // Awake
    // - 建立单例，初始化；重复实例直接销毁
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
    // - 构造评估器，清空网格
    //-----------------------------------
    protected void Initialize()
    {
        m_StaticValueEvaluator = new CoverSpotStaticValueEvaluator();
        m_VisibleEvaluator = new CoverSpotVisibleEvaluator();
        m_DirectionEvaluator = new CoverSpotDirectionEvaluator();
        m_DistanceEvaluator = new CoverSpotDistanceEvaluator();
        m_PreferPositionEvaluator = new CoverSpotPreferPositionEvaluator();
        m_CombatPreferenceEvaluator = new CoverSpotCombatPreferenceEvaluator();
        m_CoverSpotGrid.Clear();
    }

    //-----------------------------------
    // RegisterSpot
    // - 注册掩体点并放入对应网格
    //-----------------------------------
    public void RegisterSpot(CoverSpot spot)
    {
        if (spot == null) return;

        Vector2Int cell = GetCell(spot.transform.position);
        if (!m_CoverSpotGrid.TryGetValue(cell, out HashSet<CoverSpot> bucket))
        {
            bucket = new HashSet<CoverSpot>();
            m_CoverSpotGrid[cell] = bucket;
        }
        bucket.Add(spot);
        spot.CurrentCell = cell;
    }

    //-----------------------------------
    // UnregisterSpot
    // - 从网格移除掩体点并清理空桶
    //-----------------------------------
    public void UnregisterSpot(CoverSpot spot)
    {
        if (spot == null) return;

        Vector2Int cell = spot.CurrentCell;
        if (m_CoverSpotGrid.TryGetValue(cell, out HashSet<CoverSpot> bucket))
        {
            bucket.Remove(spot);
            if (bucket.Count == 0) m_CoverSpotGrid.Remove(cell);
        }
        // 若有需要也可将 spot.CurrentCell 重置
    }

    //-----------------------------------
    // UpdateSpotPosition
    // - 移动掩体点；跨格时在网格中搬家
    //-----------------------------------
    public void UpdateSpotPosition(CoverSpot spot, Vector3 newPosition)
    {
        if (spot == null) return;

        Vector2Int newCell = GetCell(newPosition);
        if (newCell != spot.CurrentCell)
        {
            // 从旧格移除
            if (m_CoverSpotGrid.TryGetValue(spot.CurrentCell, out HashSet<CoverSpot> oldBucket))
            {
                oldBucket.Remove(spot);
                if (oldBucket.Count == 0) m_CoverSpotGrid.Remove(spot.CurrentCell);
            }
            // 加入新格
            if (!m_CoverSpotGrid.TryGetValue(newCell, out HashSet<CoverSpot> newBucket))
            {
                newBucket = new HashSet<CoverSpot>();
                m_CoverSpotGrid[newCell] = newBucket;
            }
            newBucket.Add(spot);
            spot.CurrentCell = newCell;
        }

        spot.transform.position = newPosition;
    }

    //-----------------------------------
    // GetSpotsWithinDistance
    // - 在半径 distance 内获取掩体点；可选择过滤已占用
    //-----------------------------------
    public List<CoverSpot> GetSpotsWithinDistance(Vector3 position, float distance, bool bIgnoreTaken = false)
    {
        List<CoverSpot> result = new List<CoverSpot>();
        if (distance <= 0f) return result;

        Vector2Int cell = GetCell(position);
        int divisor = Mathf.Max(1, m_GridSize); // BUGFIX: 防除0
        int cellRadius = Mathf.CeilToInt(distance / divisor);
        float distSqr = distance * distance;

        for (int x = -cellRadius; x <= cellRadius; x++)
        {
            for (int y = -cellRadius; y <= cellRadius; y++)
            {
                Vector2Int checkCell = new Vector2Int(cell.x + x, cell.y + y);
                if (!m_CoverSpotGrid.TryGetValue(checkCell, out HashSet<CoverSpot> bucket)) continue;

                foreach (CoverSpot spot in bucket)
                {
                    if (spot == null) continue;
                    if (!bIgnoreTaken && spot.m_Unit != null) continue;

                    Vector3 diff = spot.transform.position - position;
                    // STYLE: 平面距离可继续用 PlaneDistance，这里用 sqrMagnitude 更省
                    if (new Vector2(diff.x, diff.z).sqrMagnitude <= distSqr)
                    {
                        result.Add(spot);
                    }
                }
            }
        }
        return result;
    }

    //-----------------------------------
    // GetCell
    // - 位置→网格坐标（XZ平面）
    //-----------------------------------
    private Vector2Int GetCell(Vector3 position)
    {
        int divisor = Mathf.Max(1, m_GridSize); // BUGFIX: 防止 0
        int x = Mathf.FloorToInt(position.x / divisor);
        int y = Mathf.FloorToInt(position.z / divisor);
        return new Vector2Int(x, y);
    }

    //-----------------------------------
    // CalculateVisiblePositions
    // - 计算在目标点附近（半径 radius）可见的位置数量（可配合视距/夹角）
    //-----------------------------------
    public int CalculateVisiblePositions(
        Vector3 spotterPosition, float spotterHeight,
        Vector3 targetPosition, float targetHeight,
        float viewDistance, Vector3 centerDirection,
        float spotAngle, float radius)
    {
        int visibleCount = 0;

        List<Vector3> positions = Utility.GetReachablePositions(targetPosition, radius, targetHeight);
        if (positions == null || positions.Count == 0) return 0;

        // BUGFIX: 防空引用
        if (LevelAIManager.Instance == null) return 0;

        for (int i = 0; i < positions.Count; ++i)
        {
            Vector3 pos = positions[i];
            bool visible = LevelAIManager.Instance.IsTargetVisible(
                spotterPosition, spotterHeight,
                pos, targetHeight,
                viewDistance, centerDirection, spotAngle);

            if (visible) visibleCount++;
        }
        return visibleCount;
    }

    //-----------------------------------
    // EvaluateSpot
    // - 综合各评估器计算掩体点得分（0~1），带权重
    //-----------------------------------
    public float EvaluateSpot(CoverSpot spot, SpotSearchParams searchParams)
    {
        if (spot == null) return 0f;

        float score = 0f;
        float maxScore = 0f;

        float value = m_StaticValueEvaluator.Evaluate(spot, searchParams);
        score += value * m_StaticValueEvaluator.Weight;
        maxScore += m_StaticValueEvaluator.Weight;

        value = m_DistanceEvaluator.Evaluate(spot, searchParams);
        score += value * m_DistanceEvaluator.Weight;
        maxScore += m_DistanceEvaluator.Weight;

        if (searchParams.m_bHaveTarget)
        {
            value = m_VisibleEvaluator.Evaluate(spot, searchParams);
            score += value * m_VisibleEvaluator.Weight;
            maxScore += m_VisibleEvaluator.Weight;

            value = m_CombatPreferenceEvaluator.Evaluate(spot, searchParams);
            score += value * m_CombatPreferenceEvaluator.Weight;
            maxScore += m_CombatPreferenceEvaluator.Weight;
        }
        else
        {
            value = m_DirectionEvaluator.Evaluate(spot, searchParams);
            score += value * m_DirectionEvaluator.Weight;
            maxScore += m_DirectionEvaluator.Weight;
        }

        if (searchParams.m_bHavePreferPosition)
        {
            value = m_PreferPositionEvaluator.Evaluate(spot, searchParams);
            score += value * m_PreferPositionEvaluator.Weight;
            maxScore += m_PreferPositionEvaluator.Weight;
        }

        // BUGFIX: 防止权重总和为 0 导致除零
        if (maxScore <= Mathf.Epsilon) return 0f;

        float finalScore = score / maxScore;

        if (searchParams != null && searchParams.m_OldSpot != null && searchParams.m_OldSpot == spot)
        {
            int repeatCount = searchParams.m_OldSpotRepeatCount + 1;
            float decay = Mathf.Pow(GameConstants.FindSpotOldScoreRate, repeatCount);
            finalScore *= decay;
        }
        return finalScore;
    }
}
