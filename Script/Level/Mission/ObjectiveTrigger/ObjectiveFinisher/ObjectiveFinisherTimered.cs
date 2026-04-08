using UnityEngine;

public class ObjectiveFinisherTimered : ObjectiveFinisherBase
{
    private float m_StartTime;
    //private float m_Duration;
    private float m_TimeLimit;
    private bool m_bInverse = false;

    public void SetFinisherParameter(float t)
    {
        m_StartTime = Time.time;
        //m_Duration = t;
        m_TimeLimit = t;
    }
    public override void OnMainStart()
    {
        m_StartTime = Time.time;
    }
    public override void OnFinished(ObjectiveFinisherState state)
    {
        base.OnFinished(state);
    }
    public override ObjectiveFinisherState GetStatus()
    {
        if(!m_bInverse)
        {
            if (Time.time - m_StartTime > m_TimeLimit) // m_Duration)
            {
                return ObjectiveFinisherState.WaitingSuccess;
            }
            return ObjectiveFinisherState.Running;
        }
        else
        {
            if (Time.time - m_StartTime > m_TimeLimit)//m_Duration)
            {
                return ObjectiveFinisherState.Failed;
            }
            return ObjectiveFinisherState.WaitingSuccess;
        }
        
    }

    public float GetTimePass()
    {
        return Mathf.Max(0, Time.time - m_StartTime);
    }
    public float GetTimeLeft()
    {
        return Mathf.Max(0, m_TimeLimit - Time.time + m_StartTime);
        //return Mathf.Max(0, m_Duration - Time.time + m_StartTime);
    }

    public void SetInverse(bool b)
    {
        m_bInverse = b;
    }
    public override void ResetFinisher()
    {
        //m_Duration = float.PositiveInfinity;
        m_StartTime = Time.time;
    }

    public override ObjectiveFinisherType GetFinisherType()
    {
        return ObjectiveFinisherType.Timered;
    }
    public override void SetObjectiveRuntime(ObjectiveRuntime objectiveRuntime, MapChunk chunkToCreate)
    {
        base.SetObjectiveRuntime(objectiveRuntime, chunkToCreate);
        m_TimeLimit = objectiveRuntime.GetObjectiveData().m_TimeLimit;
    }
    public override void OnStarterTriggerEnter()
    {
        base.OnStarterTriggerEnter();
        SetFinisherParameter(m_TimeLimit);
    }
    public override bool ShouldShowWaypoint()
    {
        return false;
    }
}
