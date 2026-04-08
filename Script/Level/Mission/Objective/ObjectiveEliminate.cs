using System.Collections.Generic;
public class ObjectiveEliminate : ObjectiveRuntime
{
    protected ObjectiveFinisherEliminate m_Eliminate;
    protected ObjectiveFinisherSurvive m_Survive;
    protected ObjectiveFinisherTimered m_Timered;
    public ObjectiveEliminate(ObjectiveData data, ObjectiveRuntimeCreationContext createCtx) : base(data, createCtx) { }

    public override void StartObjective()
    {
        base.StartObjective();
        SetStatus(ObjectiveState.Running);
        StartTimer();
        m_Mission?.m_PushUIHint?.Invoke("(歼灭目标)");
    }
    public override void SetupFinishers(List<ObjectiveFinisherBase> finishers)
    {
        base.SetupFinishers(finishers);
        for (int i = 0; i < finishers.Count; i++)
        {
            if (finishers[i] == null) continue;
            if (finishers[i].GetFinisherType() == ObjectiveFinisherBase.ObjectiveFinisherType.Eliminate)
            {
                m_Eliminate = (ObjectiveFinisherEliminate)finishers[i];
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
    //public override void SetupObjectiveUI(ObjectiveUIItem item)
    //{
    //    base.SetupObjectiveUI(item);
    //    if (m_Data.m_TimeLimit > 0)
    //    {
    //       item.UpdateProgress(m_Data.m_TimeLimit, m_Data.m_TimeLimit);
    //       m_ObjectiveUIItem.SetProgressTitle("时间剩余:");
    //   }

    //}
    protected override void OnTick()
    {
        //if (需要刷新进度)
        {
            NotifyUIUpdate();
        }
    }
    //protected override void OnTick()
    //{
    //if (m_Data.m_TimeLimit > 0)
    //{
    //    m_ObjectiveUIItem.UpdateProgress(m_Timered.GetTimePass(), m_Data.m_TimeLimit);
    //}
    //}
    public override ObjectiveUISnapshot BuildUISnapshot()
    {
        var snap = base.BuildUISnapshot();
        /* 
        if (m_Destroy != null)
        {
            snap.desc = "摧毁目标";
        }
        */
        return snap;
    }
}