using UnityEngine;
public class ObjectiveStarterAlwaysPass : ObjectiveStarterBase
{
    public override bool IsPassable()
    {
        return true;
    }
    public override ObjectiveStarterType GetObjectiveStarterType()
    {
        return ObjectiveStarterType.AlwaysPass;
    }

    public override void Complete()
    {
        base.Complete();
    }

    public override void OnStarterTriggerEnter()
    {
        base.OnStarterTriggerEnter();
    }
    public override void OnFinished(ObjectiveFinisherBase.ObjectiveFinisherState st)
    {

    }
}
