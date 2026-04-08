using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TeamAISensor
{
    private AITeam m_AITeam;

    private TeamAIBlackboard m_TeamAIBlackboard;
    public TeamAISensor(AITeam team)
    {
        m_AITeam = team;
    }

    public void SetBlackboard(TeamAIBlackboard blackboard)
    {
        m_TeamAIBlackboard = blackboard;
    }

    public void Update(TeamAIBlackboard teamBlackboard)
    {

    }
    //-------------------------------
    //  加入被侦测目标
    //-------------------------------
    public void AddDetectedTarget(UnitCore attacker, Vector3 beHitPos)
    {
        if (attacker.GetBasicSystem().GetSide() == m_AITeam.GetSide() || attacker.GetBasicSystem().GetSide() == GameConstants.Side.Neutral)
            return;
        if (!attacker.GetBasicSystem().CanBeTarget())
            return;
        m_TeamAIBlackboard.AddDetectedTarget(attacker.GetProxyUnitCore(), attacker.GetProxyUnitCore().GetPosition(), Time.time, beHitPos);
    }
    public void OnNoticeFire(UnitCore shooter, Vector3 fireSourcePos)
    {
        if(m_TeamAIBlackboard.m_DetectedTargets.Count <= 0)
        {
            TeamMessage tm = new TeamMessage();
            tm.m_MessageType = TeamMessageEnum.LookAtPos;
            tm.m_TargetPos = fireSourcePos;
            m_AITeam.PostTeamMessage(tm, true);
        }
    }
}

public class PawnAISensor
{
    private PawnAISystem m_PawnAISys;

    private PawnAIBlackboard m_PawnAIBlackboard;

    public PawnAISensor(PawnAISystem aiSys)
    {
        m_PawnAISys = aiSys;
    }
    public void SetBlackboard(PawnAIBlackboard blackboard)
    {
        m_PawnAIBlackboard = blackboard;
    }
    public void Update(PawnAIBlackboard blackboard, TeamAIBlackboard teamBlackboard)
    {
        Collider[] targetsInViewRadius = Physics.OverlapSphere(m_PawnAISys.GetUnitCore().GetVisual(), m_PawnAISys.GetVisionRange() * GameConstants.m_VisionRangeMultiplier, GameConstants.UnitLayerMask);

        foreach (Collider target in targetsInViewRadius)
        {
            Transform targetTransform = target.transform;
            UnitCore uc = targetTransform.GetComponent<UnitCore>();
            if (uc != null && uc.GetBasicSystem().GetSide() != m_PawnAISys.GetUnitCore().GetBasicSystem().GetSide() && uc.GetBasicSystem().GetSide() != GameConstants.Side.Neutral)
            {
                if (uc.GetBasicSystem().CanBeTarget())
                {
                    Vector3 directionToTarget = (uc.GetCenter() - m_PawnAISys.GetUnitCore().GetVisual()).normalized;
                    bool pass = false;
                    if (m_PawnAISys.GetAIData().m_UnitViewAngle <= 0 || m_PawnAISys.GetAIData().m_UnitViewAngle >= 360.0f)
                        pass = true;
                    if (pass || Vector3.Angle(m_PawnAISys.GetUnitCore().transform.forward, directionToTarget) < m_PawnAISys.GetAIData().m_UnitViewAngle / 2)
                    {
                        float distanceToTarget = Vector3.Distance(m_PawnAISys.GetUnitCore().GetVisual(), uc.GetCenter());

                        if (!Physics.Raycast(m_PawnAISys.GetUnitCore().GetVisual(), directionToTarget, distanceToTarget, GameConstants.ObstacleLayerMask))
                        {
                            teamBlackboard.AddDetectedTarget(uc.GetProxyUnitCore(), targetTransform.position, Time.time, m_PawnAISys.GetUnitCore().GetPosition());
                        }
                    }
                }
            }
        }

        for(int i = 0; i < teamBlackboard.m_DetectedTargets.Count; i++)
        {
            UnitCore target = teamBlackboard.m_DetectedTargets[i].m_Target;
            if(target != null && target.GetBasicSystem().CanBeTarget())
            {
                if(Time.time - teamBlackboard.m_DetectedTargets[i].m_LastDetectedTime > GameConstants.SensorReDetectTime)
                {
                    Vector3 distVec = target.GetCenter() - m_PawnAISys.GetUnitCore().GetVisual();
                    Vector3 directionToTarget = distVec.normalized;
                    if (distVec.magnitude <= m_PawnAISys.GetVisionRange() * GameConstants.m_VisionRangeMultiplier)
                    {
                        if (Vector3.Angle(m_PawnAISys.GetUnitCore().transform.forward, directionToTarget) < m_PawnAISys.GetAIData().m_UnitViewAngle / 2)
                        {
                            float distanceToTarget = Vector3.Distance(m_PawnAISys.GetUnitCore().GetVisual(), target.GetCenter());
                            if (!Physics.Raycast(m_PawnAISys.GetUnitCore().GetVisual(), directionToTarget, distanceToTarget, GameConstants.ObstacleLayerMask))
                            {
                                teamBlackboard.AddDetectedTarget(target.GetProxyUnitCore(), target.GetPosition(), Time.time, m_PawnAISys.GetUnitCore().GetPosition());
                            }
                        }
                    }
                }
                
            }
        }
    }

    public void OnHit()
    {
        m_PawnAIBlackboard.m_LastBeHitTime = Time.time;
        if (m_PawnAISys.GetTeam() == null)
            return;
        if(m_PawnAISys.GetTeam().GetBlackboard() == null)
            return;
        m_PawnAISys.GetTeam().GetBlackboard().m_LastBeHitTime = Time.time;
    }
    public void OnAttack()
    {
        m_PawnAIBlackboard.m_LastAttackTime = Time.time;
        if(m_PawnAISys != null && m_PawnAISys.GetTeam() != null)
            m_PawnAISys.GetTeam().GetBlackboard().m_LastAttackTime = Time.time;
    }
    public void OnInitialize()
    {

    }
    public void OnUninitialize()
    {
        //throw new NotImplementedException();
    }


}