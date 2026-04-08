using UnityEngine;

public class AIRoleEngage : AIRoleBase
{
    public class PawnTaskEngage : IPawnTask
    {
        public PawnTaskType GetPawnTaskType()
        {
            return PawnTaskType.Engage;
        }
    }

    public AIBehaviorEngageCloseToTarget m_CloseToTargetBehavior;
    public AIBehaviorEngageUseSkill m_EngageUseSkillBehavior;
    public AIBehaviorEngageReposition m_EngageRepositionBehavior;
    private AIBehaviorIdle m_IdleBehavior;
    private AIBehaviorWander m_WanderBehavior;
    //private float m_ReposRate = 0.3f;

    private PawnTaskEngage m_PawnTask = null;
    public AIRoleEngage(PawnAISystem ai) : base(ai)
    {
        m_CloseToTargetBehavior = new AIBehaviorEngageCloseToTarget(ai, this);
        m_EngageUseSkillBehavior = new AIBehaviorEngageUseSkill(ai, this);
        m_EngageRepositionBehavior = new AIBehaviorEngageReposition(ai, this);
        m_IdleBehavior = new AIBehaviorIdle(ai, this);
        m_WanderBehavior = new AIBehaviorWander(ai, this);
    }
    public override PawnTaskType GetPawnTaskType()
    {
        return PawnTaskType.Engage;
    }

    public override void Enter(IPawnTask currentPawnTask, IPawnTask lastPawnTask)
    {
        base.Enter(currentPawnTask, lastPawnTask);
        m_PawnTask = (PawnTaskEngage)currentPawnTask;

        StartExecute(m_CloseToTargetBehavior);
    }

    public override void Execute()
    {
        Debug.Assert(m_CurExecuting != null);
        if (m_CurExecuting != null)
        {
            if (m_CurExecuting.Execute())
            {
                if (m_CurExecuting == m_WanderBehavior)
                {
                    StartExecute(m_CloseToTargetBehavior);
                }
                else if(m_CurExecuting == m_CloseToTargetBehavior)
                {
                    //Debug.Log("m_EngageRepositionBehavior");
                    StartExecute(m_EngageRepositionBehavior);
                }
                else if(m_CurExecuting == m_EngageRepositionBehavior)
                {
                    //Debug.Log("m_EngageUseSkillBehavior");
                    StartExecute(m_EngageUseSkillBehavior);
                }
                else if (m_CurExecuting == m_EngageUseSkillBehavior)
                {
                    if (m_AI.GetCurTarget() == null)
                    {
                        StartExecute(m_WanderBehavior);
                    }
                    else
                    {
                        StartExecute(m_CloseToTargetBehavior);
                    }
                        
                    //StartExecute(m_CloseToTargetBehavior);
                }
                else if (m_CurExecuting == m_IdleBehavior)
                {
                    //Debug.Log("m_CloseToTargetBehavior");
                    StartExecute(m_CloseToTargetBehavior);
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
