using UnityEngine;

public class ObjectiveFinisherSearch : ObjectiveFinisherBase
{
    public UnitCore m_ReachUnit;
    private bool m_bEnter = false;
    public void SetFinisherParameter(UnitCore unit)
    {
        m_ReachUnit = unit;
    }
    public override void OnFinished(ObjectiveFinisherState state)
    {
        base.OnFinished(state);
    }
    protected void OnTriggerEnter(Collider other)
    {
        if (m_bEnter)
            return;
        InteractorTrigger interactor = other.GetComponent<InteractorTrigger>();
        if (interactor)
        {
            if (interactor.GetUnitCore() == m_ReachUnit)
            {
                m_bEnter = true;
            }
        }
    }
    protected void OnTriggerExit(Collider other)
    {
        if (m_bEnter)
            return;
        InteractorTrigger interactor = other.GetComponent<InteractorTrigger>();
        if (interactor)
        {
            if (interactor.GetUnitCore() == m_ReachUnit)
            {
                m_bEnter = false;
            }
        }
    }
    public override ObjectiveFinisherState GetStatus()
    {
        if (m_bEnter)
        {
            return ObjectiveFinisherState.WaitingSuccess;
        }
        return ObjectiveFinisherState.Running;
    }
    public override void ResetFinisher()
    {
        m_bEnter = false;
        m_ReachUnit = null;
    }

    public override ObjectiveFinisherType GetFinisherType()
    {
        return ObjectiveFinisherType.Reach;
    }
    public override void SetObjectiveRuntime(ObjectiveRuntime objectiveRuntime, MapChunk chunkToCreate)
    {
        base.SetObjectiveRuntime(objectiveRuntime, chunkToCreate);
        ObjectiveData data = objectiveRuntime.GetObjectiveData();
        if (data.m_ObjectiveTargetNames != null && data.m_ObjectiveTargetNames.Count > 0)
        {
            if (data.m_ObjectiveTargetNames[0] == "train")
            {
                SetFinisherParameter(LevelUnitManager.Instance.GetHoverTrain());
            }
        }
        SetFinisherParameter(LevelUnitManager.Instance.GetWanderMech());
    }
    public override void OnStarterTriggerEnter()
    {
        base.OnStarterTriggerEnter();
    }
}
