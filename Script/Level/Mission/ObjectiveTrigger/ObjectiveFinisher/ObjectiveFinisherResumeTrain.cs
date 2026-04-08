using UnityEngine;

public class ObjectiveFinisherResumeTrain : ObjectiveFinisherBase
{

    public override void OnFinished(ObjectiveFinisherState state)
    {
        base.OnFinished(state);
    }
    public override ObjectiveFinisherState GetStatus()
    { 
        return ObjectiveFinisherState.WaitingSuccess;
    }
    public override void ResetFinisher()
    {

    }

    public override ObjectiveFinisherType GetFinisherType()
    {
        return ObjectiveFinisherType.ResumeTrain;
    }
    public override void SetObjectiveRuntime(ObjectiveRuntime objectiveRuntime, MapChunk chunkToCreate)
    {
        base.SetObjectiveRuntime(objectiveRuntime, chunkToCreate);
    }
    public override void OnStarterTriggerEnter()
    {
        base.OnStarterTriggerEnter();
    }
}
