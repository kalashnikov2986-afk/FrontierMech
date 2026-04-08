using System.Collections.Generic;
using UnityEngine;
public class GridSearchParams
{
    public PawnAISystem m_Spotter;
    public bool m_bHaveTarget;
    public Vector3 m_TargetPosition;
    public Vector3 m_NoTargetDirection;
    public bool m_bHavePreferPosition;
    public Vector3 m_PreferPosition;
    public float m_TargetHeight;
    public float m_SpotterHeight;
    public bool m_UseObstacleCover = true;
    public GridDataRuntime m_OldGrid;
    public int m_OldGridRepeatCount;

}
public interface IGridEvaluator
{
    float Weight { get; }
    float Evaluate(GridDataRuntime grid, GridSearchParams searchParams);
}

public class GridVisibleEvaluator : IGridEvaluator
{
    public float m_Weight;
    public float Weight => m_Weight;

    public float Evaluate(GridDataRuntime grid, GridSearchParams searchParams)
    {
        float score = 0f;
        bool bVisible = LevelAIManager.Instance.IsTargetVisible(grid.GetWorldNoisedPos(), searchParams.m_SpotterHeight, searchParams.m_TargetPosition, searchParams.m_TargetHeight, searchParams.m_Spotter.GetVisionRange() * GameConstants.m_VisionRangeMultiplier, Vector3.forward, 0);
        if (bVisible)
        {
            score = 1.0f;
            m_Weight = Mathf.Lerp(GameConstants.m_GridVisibleEvaluatorWeightMax, GameConstants.m_GridVisibleEvaluatorWeightMin, score);
        }
        return score;
    }
}
public class GridCoverEvaluator : IGridEvaluator
{
    public float m_Weight;
    public float Weight => m_Weight;

    public float Evaluate(GridDataRuntime grid, GridSearchParams searchParams)
    {
        float score = Mathf.Clamp01(grid.m_GridData.m_Value);
        m_Weight = Mathf.Lerp(GameConstants.m_GridCoverEvaluatorWeightMax, GameConstants.m_GridCoverEvaluatorWeightMin, score);
        return score;
    }
}

public class GridDistanceEvaluator : IGridEvaluator
{
    public float m_Weight;
    public float Weight => m_Weight;

    public float Evaluate(GridDataRuntime grid, GridSearchParams searchParams)
    {
        float distance = Utility.GetPathDistance(
            grid.GetWorldNoisedPos(),
            searchParams.m_Spotter.GetUnitCore().transform.position);

        float normalizedDistance = Mathf.Clamp01(
            distance / GameConstants.m_GridDistanceEvaluator);

        float score = 1.0f - normalizedDistance;
        score = score * score * score;   // 强化近点偏好

        m_Weight = GameConstants.m_GridDistanceEvaluatorWeightMax;
        return score;
    }
}

public class GridPreferPositionEvaluator : IGridEvaluator
{
    public float m_Weight;
    public float Weight => m_Weight;

    public float Evaluate(GridDataRuntime grid, GridSearchParams searchParams)
    {
        //找最小距离
        float distance = Utility.GetPathDistance(grid.GetWorldNoisedPos(), searchParams.m_PreferPosition);
        float normalizedDistance = Mathf.Clamp01(distance / GameConstants.m_GridPreferPositionEvaluator);
        m_Weight = Mathf.Lerp(GameConstants.m_GridPreferPositionEvaluatorWeightMin, GameConstants.m_GridPreferPositionEvaluatorWeightMax, normalizedDistance);
        return 1.0f - normalizedDistance;
    }
}

public class GridCombatPreferenceEvaluator : IGridEvaluator
{
    public float m_Weight;
    public float Weight => m_Weight;

    public float Evaluate(GridDataRuntime grid, GridSearchParams searchParams)
    {
        if (searchParams == null || !searchParams.m_bHaveTarget)
        {
            m_Weight = GameConstants.m_GridCombatPreferenceEvaluatorWeightMax;
            return 0.0f;
        }

        float preferredDistance = Mathf.Max(
            1.0f,
            searchParams.m_Spotter.GetAIData().m_CombatPreferedDist);

        Vector3 gridPos = grid.GetWorldNoisedPos();
        Vector3 currentPos = searchParams.m_Spotter.GetUnitCore().transform.position;
        Vector3 targetPos = searchParams.m_TargetPosition;

        float candidateDistanceToTarget = Utility.GetPathDistance(gridPos, targetPos);
        float currentDistanceToTarget = Vector3.Distance(currentPos, targetPos);

        float tolerance = preferredDistance * 0.5f;
        float deviation = Mathf.Abs(candidateDistanceToTarget - preferredDistance);
        float score = 1.0f - Mathf.Clamp01(deviation / tolerance);
        score = score * score;

        float fartherDelta = Mathf.Max(0.0f, candidateDistanceToTarget - currentDistanceToTarget);
        float fartherPenalty = Mathf.Clamp01(fartherDelta / preferredDistance);

        score *= (1.0f - fartherPenalty);

        m_Weight = GameConstants.m_GridCombatPreferenceEvaluatorWeightMax;
        return score;
    }
}
