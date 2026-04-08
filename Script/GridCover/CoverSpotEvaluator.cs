using System.Collections.Generic;
using UnityEngine;
public class SpotSearchParams
{
    public PawnAISystem m_Spotter;
    public bool m_bHaveTarget;
    public Vector3 m_TargetPosition;
    public Vector3 m_NoTargetDirection;
    public bool m_bHavePreferPosition;
    public Vector3 m_PreferPosition;
    public float m_TargetHeight;
    public float m_SpotterHeight;
    public CoverSpot m_OldSpot;
    public int m_OldSpotRepeatCount; // 连续复用次数（0=上次没选它/或刚换点）
}
public interface ICoverSpotEvaluator
{
    float Weight { get; }
    float Evaluate(CoverSpot spot, SpotSearchParams searchParams);
}

public class CoverSpotStaticValueEvaluator : ICoverSpotEvaluator
{
    public float m_Weight;
    public float Weight => m_Weight;

    public float Evaluate(CoverSpot spot, SpotSearchParams searchParams)
    {
        //找最接近GameConstants.m_CoverSpotStaticValueEvaluator
        float value = Mathf.Clamp01(spot.m_StaticValue / GameConstants.m_CoverSpotStaticValueEvaluator);
        m_Weight = Mathf.Lerp(GameConstants.m_CoverSpotStaticValueEvaluatorWeightMax, GameConstants.m_CoverSpotStaticValueEvaluatorWeightMin, value);
        return value;
    }
}

public class CoverSpotVisibleEvaluator : ICoverSpotEvaluator
{
    public float m_Weight;
    public float Weight => m_Weight;

    public float Evaluate(CoverSpot spot, SpotSearchParams searchParams)
    {
        float bestScore = 0.0f;

        if (searchParams == null || !searchParams.m_bHaveTarget)
        {
            m_Weight = GameConstants.m_CoverSpotVisibleEvaluatorWeightMax;
            return 0.0f;
        }

        int count = spot.GetAttackOptionCount();
        for (int i = 0; i < count; i++)
        {
            if (!spot.IsAttackOptionEnabled(i))
                continue;

            Vector3 attackPos = spot.GetAttackPos(i);
            Vector3 centerDir = spot.GetCenterDirectionInWorld(i);
            float spotAngle = spot.GetSpotAngle(i);

            bool bVisible = LevelAIManager.Instance.IsTargetVisible(
                attackPos,
                searchParams.m_SpotterHeight,
                searchParams.m_TargetPosition,
                searchParams.m_TargetHeight,
                searchParams.m_Spotter.GetVisionRange() * GameConstants.m_VisionRangeMultiplier,
                centerDir,
                spotAngle
            );

            if (bVisible)
            {
                bestScore = 1.0f;
                break;
            }
        }

        m_Weight = Mathf.Lerp(
            GameConstants.m_CoverSpotVisibleEvaluatorWeightMax,
            GameConstants.m_CoverSpotVisibleEvaluatorWeightMin,
            bestScore
        );

        return bestScore;
    }
}
public class CoverSpotDirectionEvaluator : ICoverSpotEvaluator
{
    public float m_Weight;
    public float Weight => m_Weight;

    public float Evaluate(CoverSpot spot, SpotSearchParams searchParams)
    {
        float bestScore = 0.0f;

        if (searchParams == null)
        {
            m_Weight = GameConstants.m_CoverSpotDirectionEvaluatorWeightMax;
            return 0.0f;
        }

        int count = spot.GetAttackOptionCount();
        for (int i = 0; i < count; i++)
        {
            if (!spot.IsAttackOptionEnabled(i))
                continue;

            Vector3 centerDir = spot.GetCenterDirectionInWorld(i);
            float spotAngle = spot.GetSpotAngle(i);

            float cosHalf = Mathf.Cos(Mathf.Deg2Rad * (spotAngle * 0.5f));
            if (Vector3.Dot(centerDir, searchParams.m_NoTargetDirection) >= cosHalf)
            {
                bestScore = 1.0f;
                break;
            }
        }

        m_Weight = Mathf.Lerp(
            GameConstants.m_CoverSpotDirectionEvaluatorWeightMax,
            GameConstants.m_CoverSpotDirectionEvaluatorWeightMin,
            bestScore
        );

        return bestScore;
    }
}

public class CoverSpotDistanceEvaluator : ICoverSpotEvaluator
{
    public float m_Weight;
    public float Weight => m_Weight;
    public float Evaluate(CoverSpot spot, SpotSearchParams searchParams)
    {
        float distance = Utility.GetPathDistance(
            spot.GetCoverPos(),
            searchParams.m_Spotter.GetUnitCore().transform.position);

        float normalizedDistance = Mathf.Clamp01(
            distance / GameConstants.m_CoverSpotDistanceEvaluator);

        float score = 1.0f - normalizedDistance;
        score = score * score * score;   // 强化近距离偏好，远点分数掉得更快

        m_Weight = GameConstants.m_CoverSpotDistanceEvaluatorWeightMax;
        return score;
    }
}

public class CoverSpotPreferPositionEvaluator : ICoverSpotEvaluator
{
    public float m_Weight;
    public float Weight => m_Weight;

    public float Evaluate(CoverSpot spot, SpotSearchParams searchParams)
    {
        //找最小距离
        float distance = Utility.GetPathDistance(spot.GetCoverPos(), searchParams.m_PreferPosition);
        float normalizedDistance = Mathf.Clamp01(distance / GameConstants.m_CoverSpotPreferPositionEvaluator);
        m_Weight = Mathf.Lerp(GameConstants.m_CoverSpotPreferPositionEvaluatorWeightMin, GameConstants.m_CoverSpotPreferPositionEvaluatorWeightMax, normalizedDistance);

        return 1.0f - normalizedDistance;
    }
}

public class CoverSpotCombatPreferenceEvaluator : ICoverSpotEvaluator
{
    public float m_Weight;
    public float Weight => m_Weight;

    public float Evaluate(CoverSpot spot, SpotSearchParams searchParams)
    {
        if (searchParams == null || !searchParams.m_bHaveTarget)
        {
            m_Weight = GameConstants.m_CoverSpotCombatPreferenceEvaluatorWeightMax;
            return 0.0f;
        }

        float preferredDistance = Mathf.Max(
            1.0f,
            searchParams.m_Spotter.GetAIData().m_CombatPreferedDist);

        Vector3 spotPos = spot.GetCoverPos();
        Vector3 currentPos = searchParams.m_Spotter.GetUnitCore().transform.position;
        Vector3 targetPos = searchParams.m_TargetPosition;

        float candidateDistanceToTarget = Utility.GetPathDistance(spotPos, targetPos);
        float currentDistanceToTarget = Vector3.Distance(currentPos, targetPos);

        // 1) 更严格地贴近 preferredDistance
        float tolerance = preferredDistance * 0.5f;
        float deviation = Mathf.Abs(candidateDistanceToTarget - preferredDistance);
        float score = 1.0f - Mathf.Clamp01(deviation / tolerance);
        score = score * score;

        // 2) 如果候选点比当前位置离目标更远，额外惩罚
        float fartherDelta = Mathf.Max(0.0f, candidateDistanceToTarget - currentDistanceToTarget);
        float fartherPenalty = Mathf.Clamp01(fartherDelta / preferredDistance);

        score *= (1.0f - fartherPenalty);

        m_Weight = GameConstants.m_CoverSpotCombatPreferenceEvaluatorWeightMax;
        return score;
    }
}
