using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// DecoyBeaconSystem
// - 定时广播自己为可侦测目标（诱饵信标）
//-----------------------------------
public class DecoyBeaconSystem : UnitSystemBase
{
    private float m_AlertInterval = 3.0f;
    private float m_AlertDistance = 150.0f;
    private float m_NextAlertTime = 0.0f;

    protected override void OnInitialize()
    {
        m_NextAlertTime = 0;
    }

    protected override void OnUnitSystemUpdate()
    {
        // 非玩法阶段直接退出（与你 PawnAISystem 一致）
        if (LevelCombatLevelManager.Instance != null &&
            LevelCombatLevelManager.Instance.m_LevelCombatPhaseSwitcher.GetCurPhaseEnum() != CombatLevelPhase.Phase.GamePlayPhase)
        {
            return;
        }

        if (Time.time < m_NextAlertTime)
        {
            return;
        }

        // 防御：对象/管理器可能已销毁或未就绪
        UnitCore self = GetUnitCore();
        if (self == null || LevelUnitManager.Instance == null)
        {
            m_NextAlertTime = Time.time + m_AlertInterval;
            return;
        }

        Alert(self, self.GetPosition());
        m_NextAlertTime = Time.time + m_AlertInterval;
    }

    protected override void OnUninitialize()
    {
        // 这里通常不需要做事；如果你后面要做“撤销侦测”，再在这里处理
    }

    private void Alert(UnitCore self, Vector3 pos)
    {
        GameConstants.Side mask = GameConstants.GetOppositeSides(GetUnitCore().GetBasicSystem().GetSide());
        HashSet<AITeam> teams = LevelUnitManager.Instance.GetTeamBySideWithinDistance(
            mask,
            GetUnitCore().GetPosition(),
            m_AlertDistance);

        foreach (AITeam team in teams)
        {
            if (team != null && team.GetSensor() != null)
            {
                team.GetSensor().AddDetectedTarget(self, pos);
            }
        }
    }
}
