using UnityEngine;

public class StationaryMovementSystem : AIMovementSystem
{
    protected override void OnUnitSystemAwake()
    {
        base.OnUnitSystemAwake();
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.EnterVehicleEvent, OnEnterVehicle);
    }

    protected override void OnUnitSystemDestroy()
    {
        base.OnUnitSystemDestroy();
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.EnterVehicleEvent, OnEnterVehicle);
    }
    protected override void OnUnitSystemUpdate()
    {
        bool hasLookAt = HasLookAtPos();
        Vector3 lookAt = GetLookAtPos();
        if (hasLookAt)
        {
            RotateTowardsTarget(lookAt);
        }
    }
    private void OnEnterVehicle(CustomEventData arg)
    {
        EnterVehicleEventData evt = (EnterVehicleEventData)arg;
        EnableSubSystem(!evt.m_Enter);
        if (evt.m_Enter)
        {
            //Anchor(null);
        }
        else
        {

        }
    }
}
