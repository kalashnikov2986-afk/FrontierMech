using System.Collections.Generic;
using UnityEngine;

public class ObjectiveFinisherTrainArrival : ObjectiveFinisherBase
{
    private bool m_bEnter = false;

    public override void OnFinished(ObjectiveFinisherState state)
    {
        base.OnFinished(state);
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
    }

    public override ObjectiveFinisherType GetFinisherType()
    {
        return ObjectiveFinisherType.TrainArrival;
    }
    public override void SetObjectiveRuntime(ObjectiveRuntime objectiveRuntime, MapChunk chunkToCreate)
    {
        base.SetObjectiveRuntime(objectiveRuntime, chunkToCreate);
    }
    public override void OnStarterTriggerEnter()
    {
        base.OnStarterTriggerEnter();
        m_bEnter = true;
    }
}
