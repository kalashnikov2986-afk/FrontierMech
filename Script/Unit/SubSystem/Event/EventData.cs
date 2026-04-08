using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public abstract class CustomEventData
{
    public enum EventType
    {
        None,
        DownedEvent,
        BreakEvent,
        ReviveEvent,
        DeadEvent,
        SpeedChangeEvent,
        BuffEvent,
        DamageEvent,
        ControllerInputEvent,
        ChangeWeaponEvent,
        FireEvent,
        ReloadEvent,
        UseSkillEvent,
        TacticalPhaseRevive,
        BarrierEvent,
        ActionAbilityEvent,
        EnterVehicleEvent,
        InventroyChangeEvent,

        TrainUIStateEvent,
        CombatFeedEvent,
    }
    public CustomEventData()
    {

    }
    public abstract EventType GetEventType();
}

[System.Serializable]
public class DownedEventData : CustomEventData
{
    public override EventType GetEventType() { return EventType.DownedEvent; }
}
[System.Serializable]
public class BreakEventData : CustomEventData
{
    public bool m_bBreak;
    public override EventType GetEventType() { return EventType.BreakEvent; }
}
[System.Serializable]
public class ReviveEventData : CustomEventData
{
    public float m_HPRate;
    public float m_ShieldRate;
    public override EventType GetEventType() { return EventType.ReviveEvent; }
}


[System.Serializable]
public class DeadEventData : CustomEventData
{
    public enum Phase
    {
        PreDead,
        PostDead,
    }
    public Phase m_Phase;
    public override EventType GetEventType() { return EventType.DeadEvent; }
}

[System.Serializable]
public class SpeedChangeData : CustomEventData
{
    public float m_Value;
    public override EventType GetEventType() { return EventType.SpeedChangeEvent; }
}
[System.Serializable]
public class BuffEvent : CustomEventData
{
    public enum BuffOpType
    {
        Start,
        Apply,
        End,
    }
    public BuffOpType m_OpType;
    public BuffRuntimeBase m_Buff;
    public UnitCore m_Caster;
    public UnitCore m_Receiver;
    public override EventType GetEventType() { return EventType.BuffEvent; }
}

[System.Serializable]
public class DamageEventData : CustomEventData
{
    public DamageInfo m_DmgInfo;
    public float m_DmgToShield;
    public float m_DmgToHP;
    public bool m_bHit;
    public bool m_bBreak;
    public override EventType GetEventType() { return EventType.DamageEvent; }
}

[System.Serializable]
public class ControllerInputEventData : CustomEventData
{
    public GlobalInputManager.CtrlButton primaryButton;
    public int bDown;
    public ControllerInputEventData(GlobalInputManager.CtrlButton primaryButton, int bDown)
    {
        this.primaryButton = primaryButton;
        this.bDown = bDown;
    }
    public override EventType GetEventType() { return EventType.ControllerInputEvent; }
}
public class ChangeWeaponEventData : CustomEventData
{
    public GameConstants.BodyPartIndex m_Slot;
    public override EventType GetEventType() { return EventType.ChangeWeaponEvent; }
}

[System.Serializable]
public class FireEventData : CustomEventData
{
    public UnitCore m_TargetUnit = null;
    public bool m_bFireToCoverage = false;
    public bool m_bFireToShield = false;
    public bool m_bFireToDamage = false;
    public bool m_bFireToDead = false;
    public override EventType GetEventType() { return EventType.FireEvent; }
}
[System.Serializable]
public class ReloadEventData : CustomEventData
{
    public bool m_bFullReload = false;
    public override EventType GetEventType() { return EventType.ReloadEvent; }
}

[System.Serializable]
public class UseSkillEventData : CustomEventData
{
    public enum SkillState
    {
        SkillStart,
        SkillFire,
        SkillEnd,
    }
    public UnitCore m_TargetUnit = null;
    public int m_Value;
    public SkillRuntime m_Skill;
    public SkillState m_SkillState; // 0 start , 1-fire,  2 end
    public override EventType GetEventType() { return EventType.UseSkillEvent; }
}

[System.Serializable]
public class TacticalPhaseRevive : CustomEventData
{
    public float m_Value;
    public override EventType GetEventType() { return EventType.TacticalPhaseRevive; }
}
[System.Serializable]
public class BarrierEvent : CustomEventData
{
    public override EventType GetEventType() { return EventType.BarrierEvent; }
}
[System.Serializable]
public class ActionAbilityEventData : CustomEventData
{
    public ActionAbilitySystem.AbilityAction m_Action;
    public bool m_bBlock;
    public override EventType GetEventType() { return EventType.ActionAbilityEvent; }
}
[System.Serializable]
public class EnterVehicleEventData : CustomEventData
{
    public bool m_Enter;
    public UnitCore m_Pilot;
    public UnitCore m_Vehicle;
    public bool m_bInitialEnter = false;
    public override EventType GetEventType() { return EventType.EnterVehicleEvent; }
}
[System.Serializable]
public class InventroyChangeEventData : CustomEventData
{
    public InventoryDataInstance m_SrcLootInstance;
    public InventoryDataInstance m_DestLootInstance;
    public override EventType GetEventType() { return EventType.InventroyChangeEvent; }
}

[System.Serializable]
public class TrainUIStateEventData : CustomEventData
{
    public UnitCore m_TrainUnit;
    public TrainUIRuntimeSnapshot m_Snapshot;
    public override EventType GetEventType()
    {
        return EventType.TrainUIStateEvent;
    }
}

[System.Serializable]
public class CombatFeedEventData : CustomEventData
{
    public CombatFeedType m_FeedType;
    public UnitCore m_TargetUnit = null;
    public int m_Amount = 0;
    public override EventType GetEventType() { return EventType.CombatFeedEvent; }
}
