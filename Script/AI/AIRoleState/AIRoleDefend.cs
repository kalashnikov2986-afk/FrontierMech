using System.Collections.Generic;
using UnityEngine;

public class AIRoleDefend : AIRoleBase
{
    public class PawnTaskDefend : IPawnTask
    {
        public Vector3 m_TeamDefendCenter;
        public Vector3 m_TeamDefendDir;
        public float m_TeamDefendRadius;
        public Vector3 m_PawnPosition;

        public PawnTaskType GetPawnTaskType()
        {
            return PawnTaskType.Defend;
        }
    }
    private AIBehaviorDefendReposition m_DefendRepositionBehavior;
    private AIBehaviorIndividualMoveTo m_MoveToBehavior;
    private AIBehaviorDefendUseSkill m_DefendUseSkillBehavior;
    private AIBehaviorDefendIdle m_DefendIdleBehavior;
    private PawnTaskDefend m_PawnTask = null;
    private AIBehaviorIdle m_IdleBehavior;
    private AIBehaviorWander m_WanderBehavior;

    public AIRoleDefend(PawnAISystem ai) : base(ai)
    {
        m_MoveToBehavior = new AIBehaviorIndividualMoveTo(ai, this);
        m_MoveToBehavior.m_bOpenFire = true;
        m_DefendRepositionBehavior = new AIBehaviorDefendReposition(ai, this);
        m_DefendUseSkillBehavior = new AIBehaviorDefendUseSkill(ai, this);
        m_DefendIdleBehavior = new AIBehaviorDefendIdle(ai, this);
        m_IdleBehavior = new AIBehaviorIdle(ai, this);
        m_WanderBehavior = new AIBehaviorWander(ai, this);
    }

    public override void Enter(IPawnTask currentPawnTask, IPawnTask lastPawnTask)
    {
        base.Enter(currentPawnTask, lastPawnTask);
        m_PawnTask = (PawnTaskDefend)currentPawnTask;

        m_DefendRepositionBehavior.m_PawnPosition = m_PawnTask.m_PawnPosition;
        m_DefendRepositionBehavior.m_TeamDefendCenter = m_PawnTask.m_TeamDefendCenter;
        m_DefendRepositionBehavior.m_TeamDefendDir = m_PawnTask.m_TeamDefendDir;
        m_DefendRepositionBehavior.m_DefendRadius = m_PawnTask.m_TeamDefendRadius;

        m_DefendUseSkillBehavior.m_DefendCenter = m_PawnTask.m_TeamDefendCenter;
        m_DefendUseSkillBehavior.m_DefendRadius = m_PawnTask.m_TeamDefendRadius;

        if (m_AI.GetUnitCore().GetBasicSystem().CanMove() && (m_AI.GetAIData().m_bAllowGrid || m_AI.GetAIData().m_bAllowSpot))
        {
            StartExecute(m_DefendRepositionBehavior);
        }
        else
        {
            StartExecute(m_DefendUseSkillBehavior);
        }
    }

    public override void UpdateParameters(IPawnTask currentPawnTask)
    {
        m_PawnTask = (PawnTaskDefend)currentPawnTask;
        m_DefendRepositionBehavior.m_PawnPosition = m_PawnTask.m_PawnPosition;
        m_DefendRepositionBehavior.m_TeamDefendCenter = m_PawnTask.m_TeamDefendCenter;
        m_DefendRepositionBehavior.m_TeamDefendDir = m_PawnTask.m_TeamDefendDir;
        m_DefendRepositionBehavior.m_DefendRadius = m_PawnTask.m_TeamDefendRadius;

        m_DefendUseSkillBehavior.m_DefendCenter = m_PawnTask.m_TeamDefendCenter;
        m_DefendUseSkillBehavior.m_DefendRadius = m_PawnTask.m_TeamDefendRadius;
    }

    public override void Execute()
    {
        Debug.Assert(m_CurExecuting != null);
        if (m_CurExecuting != null)
        {
            if (m_CurExecuting.Execute() && m_CurExecuting.CanExit())
            {
                if (m_CurExecuting == m_WanderBehavior)
                {
                    StartExecute(m_DefendRepositionBehavior);
                }
                //Reposition finish
                else if(m_CurExecuting == m_DefendRepositionBehavior)
                {
                    if (m_AI.GetRepositionPos(out Vector3 pos))
                    {
                        //Debug.Log($"{m_AI.m_UnitCore.name} MoveTo " + pos);
                        m_MoveToBehavior.m_MoveToDest = pos;
                        StartExecute(m_MoveToBehavior);
                    }
                    else
                    {
                        //No valid pos to repos
                        //Debug.LogWarning($"{m_AI.GetUnitCore().name}No valid pos to repos");
                        m_DefendUseSkillBehavior.m_DefendDir = m_PawnTask.m_TeamDefendDir;
                        StartExecute(m_DefendUseSkillBehavior);
                    }
                }
                //Move finish
                else if (m_CurExecuting == m_MoveToBehavior)
                {
                    //Debug.Log("UseSkill ");
                    m_DefendUseSkillBehavior.m_DefendDir = m_PawnTask.m_TeamDefendDir;
                    StartExecute(m_DefendUseSkillBehavior);
                }
                else if (m_CurExecuting == m_DefendUseSkillBehavior)
                {
                    float r = Random.value;
                    if(m_AI.GetCurTarget() == null)
                    {
                        StartExecute(m_WanderBehavior);
                    }
                    if (m_AI.GetUnitCore().GetBasicSystem().CanMove() && (m_DefendUseSkillBehavior.GetForceRepos() || r < m_AI.GetAIData().m_DefendRepositionRate) && (m_AI.GetAIData().m_bAllowGrid || m_AI.GetAIData().m_bAllowSpot))
                    {
                        StartExecute(m_DefendRepositionBehavior);
                    }
                    else
                    {
                        StartExecute(m_DefendUseSkillBehavior);
                    }
                }
                else if(m_CurExecuting == m_IdleBehavior)
                {
                    if (m_AI.GetUnitCore().GetBasicSystem().CanMove() && (m_AI.GetAIData().m_bAllowGrid || m_AI.GetAIData().m_bAllowSpot))
                    {
                        StartExecute(m_DefendRepositionBehavior);
                    }
                    else
                    {
                        StartExecute(m_DefendUseSkillBehavior);
                    }
                }
            }
        }
    }
    public override void Exit()
    {
        base.Exit();
        m_AI.FreeCurSpot();
    }
    public override PawnTaskType GetPawnTaskType()
    {
        return PawnTaskType.Defend;
    }
    public override void OnAIRoleTeamMessage(TeamMessage message)
    {
        if (message.m_MessageType == TeamMessageEnum.NoTarget)
        {
            if(!(m_AI.GetUnitCore().GetBasicSystem().CanMove() && (m_AI.GetAIData().m_bAllowGrid || m_AI.GetAIData().m_bAllowSpot)))
            {
                if (m_CurExecuting != m_DefendIdleBehavior)
                {
                    StartExecute(m_DefendIdleBehavior);
                }
            }
        }
        if (message.m_MessageType == TeamMessageEnum.FirstTargetDetected)
        {
            if (!(m_AI.GetUnitCore().GetBasicSystem().CanMove() && (m_AI.GetAIData().m_bAllowGrid || m_AI.GetAIData().m_bAllowSpot)))
            {
                if (m_CurExecuting != m_DefendUseSkillBehavior)
                {
                    StartExecute(m_DefendUseSkillBehavior);
                }
            }
        }
    }

    public override void GoToIdle(float timeMin, float timeMax)
    {
        m_IdleBehavior.SetTime(timeMin, timeMax);
        StartExecute(m_IdleBehavior);
    }
}
