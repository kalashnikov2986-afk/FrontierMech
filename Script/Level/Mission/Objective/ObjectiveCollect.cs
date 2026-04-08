using System.Collections.Generic;
using UnityEngine;

public class ObjectiveCollect : ObjectiveRuntime
{
    protected ObjectiveFinisherCollect m_Collect;
    protected ObjectiveFinisherSurvive m_Survive;
    protected ObjectiveFinisherTimered m_Timered;
    public ObjectiveCollect(ObjectiveData data, ObjectiveRuntimeCreationContext ctx)
        :base(data, ctx)
    {

    }
    public override void Initialize()
    {
        m_Mission = m_CreateCtx.m_MissionMgr.m_Ctx;
    }
    public override void StartObjective()
    {
        base.StartObjective();
        SetStatus(ObjectiveState.Running);
        StartTimer();
        m_Mission?.m_PushUIHint?.Invoke("开始采集");
    }
    public override void SetupFinishers(List<ObjectiveFinisherBase> finishers)
    {
        base.SetupFinishers(finishers);
        for (int i = 0; i < finishers.Count; i++)
        {
            if (finishers[i] == null) continue;
            if (finishers[i].GetFinisherType() == ObjectiveFinisherBase.ObjectiveFinisherType.Activate)
            {
                m_Collect = (ObjectiveFinisherCollect)finishers[i];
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
    //public override void SetupObjectiveUI(ObjectiveUIItem item)
    //{
    //    base.SetupObjectiveUI(item);
    //    m_ObjectiveUIItem.SetProgressTitle("采集数量:");
    //}
    public override ObjectiveUISnapshot BuildUISnapshot()
    {
        var snap = base.BuildUISnapshot();
        /* 
        if (m_Collect != null)
        {
            snap.hasTimer = false;

            bool status = m_Collect.GetStatus() == ObjectiveFinisherBase.ObjectiveFinisherState.WaitingSuccess;
            snap.desc = $"采集物品 {status}";
        }
        */
        return snap;
    }
}