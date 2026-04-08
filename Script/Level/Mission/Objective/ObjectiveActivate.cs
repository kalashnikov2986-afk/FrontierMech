using System.Collections.Generic;
using UnityEngine;
public class ObjectiveActivate : ObjectiveRuntime
{
    protected List<ObjectiveFinisherActivate> m_Activates = new List<ObjectiveFinisherActivate>();
    protected ObjectiveFinisherSurvive m_Survive;
    protected ObjectiveFinisherTimered m_Timered;
    public ObjectiveActivate(ObjectiveData data, ObjectiveRuntimeCreationContext createCtx) : base(data, createCtx) { }

    public override void StartObjective()
    {
        base.StartObjective();
        SetStatus(ObjectiveState.Running);
        StartTimer();
        m_Mission?.m_PushUIHint?.Invoke($"激活装置({m_Activates.Count})");
    }

    public override void SetupFinishers(List<ObjectiveFinisherBase> finishers)
    {
        base.SetupFinishers(finishers);
        for (int i = 0; i < finishers.Count; i++)
        {
            if (finishers[i] == null) continue;
            if (finishers[i].GetFinisherType() == ObjectiveFinisherBase.ObjectiveFinisherType.Activate)
            {
                m_Activates.Add((ObjectiveFinisherActivate)finishers[i]);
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
        //     if (m_Data.m_TimeLimit > 0)
        //    {
        //        m_ObjectiveUIItem.UpdateProgress(m_Timered.GetTimePass(), m_Data.m_TimeLimit);
        //    }
    }
    public override ObjectiveUISnapshot BuildUISnapshot()
    {
        var snap = base.BuildUISnapshot();

        // 激活数量进度
        /* 
        if (m_Activates != null && m_Activates.Count > 0)
        {
            int done = 0;
            foreach (var a in m_Activates)
                if (a != null && a.GetStatus() == ObjectiveFinisherBase.ObjectiveFinisherState.WaitingSuccess) done++;

            snap.desc = $"激活装置 {done}/{m_Activates.Count}，{BuildFinisherDesc()}";
        }
        */
        return snap;
    }
}
