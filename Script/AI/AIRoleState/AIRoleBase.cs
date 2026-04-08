using UnityEngine;

public abstract class AIRoleBase
{
    protected PawnAISystem m_AI;
    protected AIBehaviorBase m_CurExecuting;
    protected IPawnTask m_IPawnTask;

    public AIRoleBase(PawnAISystem ai)
    {
        m_AI = ai;
    }
    public virtual void Enter(IPawnTask currentPawnTask, IPawnTask lastPawnTask)
    {
        m_IPawnTask = currentPawnTask;
        //Debug.Log("AIRole Start:<color=#229954>" + this.GetType().Name + "</color>");
    }
    public virtual void UpdateParameters(IPawnTask currentPawnTask) { }
    public abstract void Execute();
    public virtual void Exit() 
    {
        if(m_CurExecuting != null)
        {
            m_CurExecuting.End();
        }
        //Debug.Log("AIRole Exit:<color=#1e8449>" + this.GetType().Name + "</color>");
    }
//    public abstract void Update();
    public abstract PawnTaskType GetPawnTaskType();

    public virtual bool CanExit()
    {
        if (m_CurExecuting != null)
            return m_CurExecuting.CanExit();
        return true;
    }

    //Common behave
    public virtual void OnRoleEvt(CustomEventData eventData)
    {
        if(m_CurExecuting != null)
        {
            m_CurExecuting.OnRoleEvt(eventData);
        }
    }

    protected void StartExecute(AIBehaviorBase behavior)
    {
        //Debug.Log("StartExecute " + behavior.GetBehaviorType().ToString());
        if (m_CurExecuting != null)
            m_CurExecuting.End();
        m_CurExecuting = behavior;
        m_CurExecuting.Start(this);
    }
    public virtual void OnAIRoleTeamMessage(TeamMessage message){}

    public virtual void ForceReset() 
    {
        Enter(m_IPawnTask, m_IPawnTask);
    }

    public abstract void GoToIdle(float timeMin, float timeMax);
}
