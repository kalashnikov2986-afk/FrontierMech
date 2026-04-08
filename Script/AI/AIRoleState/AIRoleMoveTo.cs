using UnityEngine;
using System.Collections.Generic;
public class AIRoleMoveTo : AIRoleBase
{
    public class PawnTaskMove : IPawnTask
    {
        public Vector3 m_MoveDest;
        public Vector3 m_MoveDir;
        public bool m_bFire;
        public PawnTaskType GetPawnTaskType()
        {
            return PawnTaskType.Move;
        }
    }
    private AIBehaviorTeamMoveTo m_AIBehaviorMoveTo;
    private PawnTaskMove m_PawnTask = null;
    private AIBehaviorIdle m_IdleBehavior;
    public AIRoleMoveTo(PawnAISystem ai) : base(ai)
    {
        m_AIBehaviorMoveTo = new AIBehaviorTeamMoveTo(ai, this);
        m_IdleBehavior = new AIBehaviorIdle(ai, this);
    }
    public override PawnTaskType GetPawnTaskType()
    {
        return PawnTaskType.Move;
    }
    public override void Enter(IPawnTask currentPawnTask, IPawnTask lastPawnTask)
    {
        base.Enter(currentPawnTask, lastPawnTask);
        m_PawnTask = (PawnTaskMove)currentPawnTask;
        m_AIBehaviorMoveTo.m_bOpenFire = m_PawnTask.m_bFire;
        m_AIBehaviorMoveTo.m_MoveToDest = m_PawnTask.m_MoveDest;
        StartExecute(m_AIBehaviorMoveTo);
    }
    public override void Execute()
    {
        Debug.Assert(m_CurExecuting != null);
        if (m_CurExecuting != null)
        {
            if (m_CurExecuting.Execute())
            {
                if (m_CurExecuting == m_IdleBehavior)
                {
                    StartExecute(m_AIBehaviorMoveTo);
                }
            }
        }
    }

    public bool IsArrived()
    {
        if(m_AI.GetUnitCore().GetUnitData().m_MovementType == UnitMovementType.Stationary)
        {
            return true;
        }
        float dist = Utility.PlaneDistance(m_PawnTask.m_MoveDest, m_AI.GetUnitCore().transform.position);
        //if (dist < GameConstants.m_TeamMemberMoveStopDistance)
        //{
        //    return true;
        //}
        
        if (dist < m_AI.GetUnitCore().GetUnitData().m_StopDistance * GameConstants.TeamArriveScale)
        {
            return true;
        }
        return false;
    }
    public override void GoToIdle(float timeMin, float timeMax)
    {
        m_IdleBehavior.SetTime(timeMin, timeMax);
        StartExecute(m_IdleBehavior);
    }
}
