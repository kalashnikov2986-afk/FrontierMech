using System;
using UnityEngine;

public class TrainMovementSystem : AIMovementSystem
{
   /*
    protected override void OnUnitSystemAwake()
    {
        base.OnUnitSystemAwake();
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.DeadEvent, OnDead);
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.DownedEvent, OnDowned);
    }

    protected override void OnUnitSystemDestroy()
    {
        base.OnUnitSystemDestroy();
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.DeadEvent, OnDead);
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.DownedEvent, OnDowned);
    }
 
    private void OnDead(CustomEventData arg)
    {
        DeadEventData evt = (DeadEventData)arg;
        if (evt.m_Phase == DeadEventData.Phase.PreDead)
        {
            
        }
    }
    private void OnDowned(CustomEventData arg)
    {
        DownedEventData evt = (DownedEventData)arg;
        
    }
  */
}
