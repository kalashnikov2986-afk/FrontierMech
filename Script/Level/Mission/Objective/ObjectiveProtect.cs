using System.Collections.Generic;
using UnityEngine;
public class ObjectiveProtect : ObjectiveRuntime
{
    protected ObjectiveFinisherProtect m_Protect;
    protected ObjectiveFinisherSurvive m_Survive;
    protected ObjectiveFinisherTimered m_Timered;
    public ObjectiveProtect(ObjectiveData data, ObjectiveRuntimeCreationContext ctx)
    : base(data, ctx)
    {

    }
    public override void StartObjective()
    {
        base.StartObjective();
        SetStatus(ObjectiveState.Running);
        StartTimer();
        m_Mission?.m_PushUIHint?.Invoke($"(保护单位)"); // 文案可替换
    }
    public override void SetupFinishers(List<ObjectiveFinisherBase> finishers)
    {
        base.SetupFinishers(finishers);
        for (int i = 0; i < finishers.Count; i++)
        {
            if (finishers[i] == null) continue;
            if (finishers[i].GetFinisherType() == ObjectiveFinisherBase.ObjectiveFinisherType.Protect)
            {
                m_Protect = (ObjectiveFinisherProtect)finishers[i];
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
    //protected override void OnTick()
    //{
    //    if (m_Data.m_TimeLimit > 0)
    //   {
    //       m_ObjectiveUIItem.UpdateProgress(m_Timered.GetTimePass(), m_Data.m_TimeLimit);
    //    }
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