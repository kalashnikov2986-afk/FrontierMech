using UnityEngine;
using System.Collections.Generic;

public class ObjectiveReach : ObjectiveRuntime
{
    protected ObjectiveFinisherReach m_Reach;
    protected ObjectiveFinisherSurvive m_Survive;
    protected ObjectiveFinisherTimered m_Timered;
    public ObjectiveReach(ObjectiveData data, ObjectiveRuntimeCreationContext createCtx) : base(data, createCtx) { }

    public override void StartObjective()
    {
        base.StartObjective();
        SetStatus(ObjectiveState.Running);
        StartTimer();
        m_Mission?.m_PushUIHint?.Invoke($"(前往目标点)"); // 文案可替换
    }

    public override void SetupFinishers(List<ObjectiveFinisherBase> finishers)
    {
        base.SetupFinishers(finishers);
        for (int i = 0; i < finishers.Count; i++)
        {
            if (finishers[i] == null) continue;
            if (finishers[i].GetFinisherType() == ObjectiveFinisherBase.ObjectiveFinisherType.Reach)
            {
                m_Reach = (ObjectiveFinisherReach)finishers[i];
            }
            else if (finishers[i].GetFinisherType() == ObjectiveFinisherBase.ObjectiveFinisherType.Survive)
            {
                m_Survive = (ObjectiveFinisherSurvive)finishers[i];
            }
            else if (finishers[i].GetFinisherType() == ObjectiveFinisherBase.ObjectiveFinisherType.Timered)
            {
                m_Timered = (ObjectiveFinisherTimered)finishers[i];
                m_Timered.SetInverse(true);
            }
        }
    }

    protected override void OnTick()
    {
        //if (需要刷新进度)
        {
            NotifyUIUpdate();
        }
    }

    public override ObjectiveUISnapshot BuildUISnapshot()
    {
        ObjectiveUISnapshot snap = base.BuildUISnapshot();

        return snap;
    }
}