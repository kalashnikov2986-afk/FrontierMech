using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// 保护型目标完成器：所有目标死亡才算失败
//-----------------------------------
public class ObjectiveFinisherSurvive : ObjectiveFinisherBase
{
    private bool m_TrainDead = false;
    public void SetFinisherParameter()
    {

    }
    public override void OnFinished(ObjectiveFinisherState state)
    {
        base.OnFinished(state);
    }
    private void Start()
    {
        // 注册监听
        if (LevelUnitManager.Instance != null)
        {
            LevelUnitManager.Instance.m_OnUnitDead += OnUnitDead;
        }
    }

    private void OnDestroy()
    {
        // 注销，避免内存泄漏
        if (LevelUnitManager.Instance != null)
        {
            LevelUnitManager.Instance.m_OnUnitDead -= OnUnitDead;
        }
    }

    //-----------------------------------
    // 当目标死亡时，更新列表
    //-----------------------------------
    protected void OnUnitDead(UnitCore unit)
    {
        if(unit == LevelUnitManager.Instance.GetHoverTrain())
        {
            m_TrainDead = true;
        }
    }

    public override ObjectiveFinisherState GetStatus()
    {
        if (!m_TrainDead)
        {
            return ObjectiveFinisherState.WaitingSuccess;
        }
        return ObjectiveFinisherState.Failed;
    }

    public override ObjectiveFinisherType GetFinisherType()
    {
        return ObjectiveFinisherType.Survive;
    }

    public override void ResetFinisher()
    {
        m_TrainDead = false;
    }
    public override void SetObjectiveRuntime(ObjectiveRuntime objectiveRuntime, MapChunk chunkToCreate)
    {
        base.SetObjectiveRuntime(objectiveRuntime, chunkToCreate);
    }
    public override void OnStarterTriggerEnter()
    {
        base.OnStarterTriggerEnter();
    }
    public override bool ShouldShowWaypoint()
    {
        return false;
    }
}
