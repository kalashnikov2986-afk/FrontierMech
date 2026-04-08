using UnityEngine;

public class AIRoleIdle : AIRoleBase
{
    public class PawnTaskIdle : IPawnTask
    {
        public PawnTaskType GetPawnTaskType()
        {
            return PawnTaskType.Idle;
        }
    }
    private AIBehaviorIdle m_IdleBehavior;
    private PawnTaskIdle m_PawnTask = null;
    public AIRoleIdle(PawnAISystem ai) : base(ai)
    {
        m_IdleBehavior = new AIBehaviorIdle(ai, this);
        m_IdleBehavior.m_bInfinite = true;
    }
    public override void Enter(IPawnTask currentPawnTask, IPawnTask lastPawnTask)
    {
        base.Enter(currentPawnTask, lastPawnTask);
        m_PawnTask = (PawnTaskIdle)currentPawnTask;
        StartExecute(m_IdleBehavior);
    }

    public override void Execute()
    {
        if (m_CurExecuting != null)
        {
            if (m_CurExecuting.Execute())
            {
                if (m_CurExecuting == m_IdleBehavior)
                {
                    StartExecute(m_IdleBehavior);
                }
            }
        }
    }
    public override PawnTaskType GetPawnTaskType()
    {
        return PawnTaskType.Idle;
    }

    public override void GoToIdle(float timeMin, float timeMax)
    {
    }
}
