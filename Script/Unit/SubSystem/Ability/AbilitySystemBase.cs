using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------------
//  差异化能力类
//-----------------------------------------
public class AbilitySystemBase : UnitSystemBase
{
    protected override void OnInitialize()
    {

    }
    protected override void OnUninitialize()
    {

    }
    // 初始化方法
    protected override void OnUnitSystemAwake()
    {
        base.OnUnitSystemAwake();
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.ControllerInputEvent, OnControllerInput);
        //m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.EnterVehicleEvent, OnEnterVehicle);
    }
    // 反初始化方法
    protected override void OnUnitSystemDestroy()
    {
        base.OnUnitSystemDestroy();
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.ControllerInputEvent, OnControllerInput);
        //m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.EnterVehicleEvent, OnEnterVehicle);
    }
    /*
    private void OnEnterVehicle(CustomEventData arg)
    {
        EnterVehicleEventData evt = (EnterVehicleEventData)arg;
        if (!evt.m_Enter)
        {
            PawnAISystem ai = m_UnitCore.GetPawnAISystem();
            if (ai != null && ai.GetTeam().m_Leader == ai)
            {
                TeamLongTermTaskBase.CreateTeamLongTermTaskParam task = TeamLongTermTaskBase.CreateTeamLongTermTaskParam.CreateDefendTask(
                        m_UnitCore.GetPosition(), Vector3.forward, 150.0f);
                if (task != null)
                    ai.GetTeam().ImmeidiateAssignTeamTask(TeamLongTermTaskBase.CreateTeamLongTermTaskWithParams(task));
            }
        }
        EnableSubSystem(!evt.m_Enter);
    }
    */

    protected virtual void OnControllerInput(CustomEventData eventData) { }
}
