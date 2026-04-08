using UnityEngine;
using System.Collections.Generic;
public static class TargetSelectionUtility
{
    //------------------------------------
    //获取最佳目标
    //根据可见性、距离权重和威胁等级计算最佳目标。
    //------------------------------------
    public static UnitCore GetBestTarget(PawnAISystem member, List<TargetInfo> detectedTargets, float visibilityWeight, float distanceWeight, float overTargetWeight, float threatWeight, out float curTargetScore)
    {
        // 获取当前目标
        UnitCore currentTarget = member.GetCurTarget();
        bool contain = false;
        // 检查当前目标是否在检测到的目标列表中
        for (int i = 0; i < detectedTargets.Count; i++)
        {
            if (detectedTargets[i].m_Target == currentTarget)
            {
                contain = true;
                break;
            }
        }
        // 如果当前目标不存在于检测目标中，设置当前目标为null
        if (currentTarget != null && !contain)
        {
            currentTarget = null;
        }
        // 初始化最佳目标为当前目标
        UnitCore bestTarget = currentTarget;
        // 计算当前目标的威胁得分
        float bestScore = CalculateThreatScore(member, currentTarget, visibilityWeight, distanceWeight, overTargetWeight, threatWeight);
        // 遍历检测到的目标，寻找威胁得分最高的目标
        for (int i = 0; i < detectedTargets.Count; i++)
        {
            if (detectedTargets[i].m_Target != bestTarget)
            {
                float score = CalculateThreatScore(member, detectedTargets[i].m_Target, visibilityWeight, distanceWeight, overTargetWeight, threatWeight);
                if (score > bestScore)
                {
                    bestTarget = detectedTargets[i].m_Target;
                    bestScore = score;
                }
            }
        }
        curTargetScore = bestScore;
        // 返回最佳目标
        return bestTarget;
    }

    //--------------------------------
    //计算威胁得分
    //根据目标的可见性、距离和威胁等级计算目标的威胁得分。
    //--------------------------------
    public static float CalculateThreatScore(
    PawnAISystem member,
    UnitCore target,
    float visibilityWeight,
    float distanceWeight,
    float overTargetWeight,
    float threatWeight)
    {
        if (target == null) return 0.0f;

        //==================================================
        // 0) 集火上限（先裁剪候选）
        //==================================================
        int maxFocus = target.GetBasicSystem().GetMaxFocusCount();
        if (maxFocus <= 0) maxFocus = int.MaxValue;

        int focusCount = GetFocusCount(member, target);

        UnitCore curTarget = member.GetCurTarget();
        bool isCurTarget = (curTarget == target);

        // 达到上限：不允许“新加入”的AI选择它（但允许当前目标继续保持，防抖）
        if (!isCurTarget && focusCount >= maxFocus)
        {
            return -999999.0f;
        }

        //==================================================
        // 1) 威胁值（绝对优先）
        //==================================================
        float threatLevel = target.GetBasicSystem().GetThreatLevel();

        // 只要达到阈值：绝对优先（无视距离/可见性/分散权重）
        if (threatLevel >= GameConstants.AbsoluteThreatLevel)
        {
            // 仍然受集火上限控制（上面已裁剪）
            return GameConstants.AbsoluteThreatScoreBase + threatLevel;
        }

        //==================================================
        // 2) 其他权重评分（普通目标）
        //==================================================
        float distance = Vector3.Distance(member.GetUnitCore().transform.position, target.transform.position);
        float safeDist = Mathf.Max(distance, 0.5f); // 防止除0/爆炸

        bool isVisible = LevelAIManager.Instance.IsTargetVisible(
            member.GetUnitCore(),
            target,
            member.GetVisionRange() * GameConstants.m_VisionRangeMultiplier,
            Vector3.zero,
            0);

        float score = 0.0f;

        // 距离
        score += (100.0f / safeDist) * distanceWeight;

        // 可见性
        score += (isVisible ? 1.0f : 0.0f) * visibilityWeight;

        // 威胁（普通权重）
        score += threatLevel * threatWeight;

        //==================================================
        // 3) 分散 / 容量项（修复：使用 overTargetWeight）
        // 这里我建议用“剩余可容纳集火数”来引导分散，更直观
        //==================================================
        int remaining = maxFocus - focusCount;
        // 你也可以不 clamp，但 clamp 便于调参
        float remainingScore = Mathf.Clamp(remaining, 0, 3);
        score += remainingScore * overTargetWeight;

        return score;
    }


    //-----------------------------------
    // 统计当前队伍里有多少成员把 target 当作 CurTarget
    //-----------------------------------
    private static int GetFocusCount(PawnAISystem member, UnitCore target)
    {
        AITeam team = member.GetTeam();
        if (team == null) return 0;

        List<PawnAISystem> allMembers = team.GetAllMembers();
        int count = 0;

        for (int i = 0; i < allMembers.Count; ++i)
        {
            PawnAISystem ai = allMembers[i];
            if (ai != null && ai.GetCurTarget() == target)
            {
                count++;
            }
        }
        return count;
    }
}
