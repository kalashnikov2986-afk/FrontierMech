using System;
using System.Collections.Generic;
using UnityEngine;
public class TowerSystem : UnitSystemBase
{
    protected DataAssetUnit m_Config;
    protected TacticalSlot m_Slot;
    protected GameConstants.PlayerUnitType m_StaticData;

    protected override void OnInitialize()
    {
    }
    protected override void OnUninitialize()
    {
    }

    protected override void OnPostUnitSystemAwake()
    {
        base.OnPostUnitSystemAwake();
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.ReviveEvent, OnTacticalRevive);
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.EnterVehicleEvent, OnEnterVehicle);
    }

    protected override void OnUnitSystemDestroy()
    {
        base.OnUnitSystemDestroy();
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.ReviveEvent, OnTacticalRevive);
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.EnterVehicleEvent, OnEnterVehicle);
    }


    public void SetSlot(TacticalSlot slot)
    {
        m_Slot = slot;
    }
    public TacticalSlot GetSlot()
    {
        return m_Slot;
    }
    protected virtual void OnTacticalRevive(CustomEventData arg0)
    {
        TacticalPhaseRevive evt = (TacticalPhaseRevive)arg0;
    }
    private void OnEnterVehicle(CustomEventData arg)
    {
        EnterVehicleEventData evt = (EnterVehicleEventData)arg;
        if(evt.m_Enter)
        {
            List<WeaponSlotEntryTrans> slotsMy = m_UnitCore.GetAttachment().m_WeaponSlots;
            WeaponSlotEntryTrans sloyMy = null;
            for (int i = 0; i < slotsMy.Count; i++)
            {
                if (slotsMy[i].m_Slot == GameConstants.BodyPartIndex.PrimarySlot)
                {
                    sloyMy = slotsMy[i]; 
                    break;
                }
            }

            List<WeaponSlotEntryTrans> slots = LevelUnitManager.Instance.GetHoverTrain().GetAttachment().m_WeaponSlots;
            for (int i = 0; i < slots.Count; i++)
            {
                if(slots[i].m_Slot == GameConstants.BodyPartIndex.PrimarySlot)
                {
                    slots[i].m_MuzzleTransform = sloyMy.m_MuzzleTransform;
                    slots[i].m_Slot = sloyMy.m_Slot;
                }
            }
        }
    }
}
