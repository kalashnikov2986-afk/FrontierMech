using System.Collections.Generic;
using UnityEditor.Localization.Plugins.XLIFF.V12;
using UnityEngine;

//-----------------------------------
// MechSystem
//-----------------------------------
public class MechSystem : UnitSystemBase
{
    private TacticalSlot m_Slot;

    protected override void OnInitialize()
    {
    }

    protected override void OnUninitialize()
    {

    }

    protected override void OnPostUnitSystemAwake()
    {
        base.OnPostUnitSystemAwake();
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.DownedEvent, OnDown);
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.ReviveEvent, OnRevive);
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.EnterVehicleEvent, OnEnterVehicle);
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.DamageEvent, OnDamage);
    }

    protected override void OnUnitSystemDestroy()
    {
        base.OnUnitSystemDestroy();
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.ReviveEvent, OnRevive);
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.DownedEvent, OnDown);
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.EnterVehicleEvent, OnEnterVehicle);
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.DamageEvent, OnDamage);
    }

    protected override void OnUnitSystemUpdate()
    {
        base.OnUnitSystemUpdate();
    }

    //-----------------------------------
    // Down 时也统一走召回倒计时
    //-----------------------------------
    public void OnDown(CustomEventData eventData)
    {
        SkillRuntime recall = m_UnitCore.GetSkillSystem().GetSkill("MechRecall");
        if(recall != null)
            m_UnitCore.GetSkillSystem().UseSkill(recall, null, null, m_UnitCore.GetPosition());
        if (m_UnitCore == LevelUnitManager.Instance.GetWanderMech())
        {
            DownedEventData evt = (DownedEventData)eventData;
            LevelUnitManager.Instance.OnMechDown();
        }
        //LevelCombatLevelManager.Instance.m_LevelCombatRevive.StartRecallCountdown(m_UnitCore, m_ReviveRemaining);
    }
    private void OnDamage(CustomEventData eventData)
    {
        DamageEventData evt = (DamageEventData)eventData;
        if (m_UnitCore == LevelUnitManager.Instance.GetWanderMech())
        {
            LevelUnitManager.Instance.OnMechDamage(evt.m_DmgInfo, evt.m_DmgToHP, evt.m_DmgToShield);
        }
    }
    //-----------------------------------
    // 主动召回
    //-----------------------------------
    public bool StartManualRecall(float recallTime)
    {
        return LevelCombatLevelManager.Instance.m_LevelCombatRevive.StartRecallCountdown(m_UnitCore, recallTime);
    }

    public void OnRevive(CustomEventData eventData)
    {

    }

    public void SetSlot(TacticalSlot slot)
    {
        m_Slot = slot;
    }

    public TacticalSlot GetSlot()
    {
        return m_Slot;
    }

    private void OnEnterVehicle(CustomEventData arg)
    {
        EnterVehicleEventData evt = (EnterVehicleEventData)arg;
    }
}