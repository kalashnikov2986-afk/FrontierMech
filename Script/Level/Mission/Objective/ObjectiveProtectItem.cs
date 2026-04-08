using System.Collections.Generic;
public class ObjectiveProtectItem : ObjectiveRuntime
{
    protected ObjectiveFinisherProtectItem m_Protect;
    protected ObjectiveFinisherSurvive m_Survive;
    protected ObjectiveFinisherTimered m_Timered;
    public ObjectiveProtectItem(ObjectiveData data, ObjectiveRuntimeCreationContext createCtx) : base(data, createCtx) { }

    public override void StartObjective()
    {
        base.StartObjective();
        SetStatus(ObjectiveState.Running);
        StartTimer();
        m_Mission?.m_PushUIHint?.Invoke("(保护物体)");
    }
    public override void SetupFinishers(List<ObjectiveFinisherBase> finishers)
    {
        base.SetupFinishers(finishers);
        for (int i = 0; i < finishers.Count; i++)
        {
            if (finishers[i] == null) continue;
            if (finishers[i].GetFinisherType() == ObjectiveFinisherBase.ObjectiveFinisherType.ProtectItem)
            {
                m_Protect = (ObjectiveFinisherProtectItem)finishers[i];
            }
            else if (finishers[i].GetFinisherType() == ObjectiveFinisherBase.ObjectiveFinisherType.Survive)
            {
                m_Survive = (ObjectiveFinisherSurvive)finishers[i];
            }
            else if (finishers[i].GetFinisherType() == ObjectiveFinisherBase.ObjectiveFinisherType.Timered)
            {
                m_Timered = (ObjectiveFinisherTimered)finishers[i];
            }
        }
    }
    //public override void SetupObjectiveUI(ObjectiveUIItem item)
    //{
    //    base.SetupObjectiveUI(item);
    //    if (m_Data.m_TimeLimit > 0)
    //    {
    //        item.UpdateProgress(m_Data.m_TimeLimit, m_Data.m_TimeLimit);
    //        m_ObjectiveUIItem.SetProgressTitle("坚守时间:");
    //    }
    //}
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
        /*
        snap.category = "保护物体";

        if (m_Timered != null)
        {
            snap.hasTimer = true;
            snap.curTime = m_Timered.GetTimePass();
            snap.maxTime = m_Data.m_TimeLimit;
        }
        */
        return snap;
    }
    //protected override void OnTick()
    //{
    //    if (m_Data.m_TimeLimit > 0)
    //    {
    //        m_ObjectiveUIItem.UpdateProgress(m_Timered.GetTimePass(), m_Data.m_TimeLimit);
    //     }
    // }
}