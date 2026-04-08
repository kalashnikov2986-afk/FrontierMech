using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
//主动进攻模式下，围绕目标旋转走位，不进行攻击
//-----------------------------------
public class AIBehaviorEngageReposition : AIBehaviorBase
{
    private float m_StrafeSpeed = 30.0f; // Speed of strafing movement
    private bool m_StrafeLeft = true; // Toggle between strafing left (true) or right (false)
    private float m_MaxStateTime = 0;
    //private bool m_bQuickStrafeMove;
    //private bool m_bTryQuickStarafeMove = false;
    public AIBehaviorEngageReposition(PawnAISystem ai, AIRoleBase roleState): base(ai, roleState)
    {
        m_MoveSys = ai.GetUnitCore().GetAIMovementSystem();
    }
    public override BehaviorType GetBehaviorType()
    {
        return BehaviorType.EngageReposition;
    }
    public override void Start(AIRoleBase roleState)
    {
        base.Start(roleState);
        //m_bQuickStrafeMove = false;
        //m_bTryQuickStarafeMove = false;
        //随机向左或者向右
        m_StrafeLeft = Random.value < 0.5f;
        m_MaxStateTime = Random.Range(m_AI.GetAIData().m_EngageReposTimeMin, m_AI.GetAIData().m_EngageReposTimeMax);
    }

    public override bool Execute()
    {
        base.Execute();

        //旋转时间到了，进入下一个攻击状态
        if (m_CurStateTimer > m_MaxStateTime)
        {
            return true;
        }

        //if(m_bQuickStrafeMove)
        //    return false;
        UnitCore target = m_AI.GetCurTarget();
        if (target == null || !target.GetBasicSystem().CanBeTarget())
        {
            return true;
        }
        Vector3 strafeCenter = target.transform.position;
        float strafeRadius = m_AI.GetAIData().m_CombatPreferedDist;

        Vector3 directionToTarget = m_AI.GetUnitCore().transform.position - strafeCenter;
        directionToTarget.y = 0; // Keep Y-axis constant for 2D plane calculations
        float currentAngle = Mathf.Atan2(directionToTarget.z, directionToTarget.x) * Mathf.Rad2Deg;

        float directionMultiplier = m_StrafeLeft ? 1f : -1f;
        currentAngle += directionMultiplier * m_StrafeSpeed ;
        float angleRadians = currentAngle * Mathf.Deg2Rad;
        float newX = strafeCenter.x + strafeRadius * Mathf.Cos(angleRadians);
        float newZ = strafeCenter.z + strafeRadius * Mathf.Sin(angleRadians);
        Vector3 newPosition = new Vector3(newX, m_AI.GetUnitCore().transform.position.y, newZ); // Keep Y constant (same height)

        newPosition = Utility.GetGroundPosCompound(newPosition, newPosition);

/*
        if(!m_bTryQuickStarafeMove)
        {
            m_bTryQuickStarafeMove = true;
            if(m_AI.TryQuickStrafeMove(newPosition, out float duration))
            {
                m_bQuickStrafeMove = true;
                m_CurStateTimer = 0;
                m_MaxStateTime = duration;
            }
        }
        else
        {
            m_MoveSys.PlanMove(newPosition, null);
        }
*/
        m_MoveSys.PlanMove(newPosition, null);            

        //TryEmergencySkill();
        if (!TryEmergencySkill())
            TryMovementSkill();

        return false;
    }
}