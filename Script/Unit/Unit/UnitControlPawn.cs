using System;
using System.Collections.Generic;
using UnityEngine;
[RequireComponent(typeof(GenericObjectHandle))]
public class UnitControlPawn : UnitCore
{
    public override GameConstants.UnitCoreType GetUnitCoreType()
    {
        return GameConstants.UnitCoreType.UnitCoreTypeControllable;
    }
    public override void OnUnitCoreAwake()
    {
        //基础
        AddSystem<UnitEventSystem>();
        AddSystem<BasicSystem>();
        AddSystem<ActionAbilitySystem>();
        AddSystem<CombatSystem>();
        AddSystem<UnitVisualSystem>();
        AddSystem<BuffSystem>();
        AddSystem<SkillSystem>();
        AddSystem<FeedbackSystem>();
        //动画
        if (GetUnitData().m_LocomotionType == UnitLocomotionType.FullLoco)
            AddSystem<FullLocoAnimatorSystem>();
        else if (GetUnitData().m_LocomotionType == UnitLocomotionType.PartialLoco)
            AddSystem<PartialLocoAnimatorSystem>();
        else if (GetUnitData().m_LocomotionType == UnitLocomotionType.NonLoco)
            AddSystem<NonLocoAnimatorSystem>();
        else if (GetUnitData().m_LocomotionType == UnitLocomotionType.NoAnim)
            AddSystem<AIAnimatorSystem>();
        //移动
        if (GetUnitData().m_MovementType == UnitMovementType.Biped
            || GetUnitData().m_MovementType == UnitMovementType.Fly)
            AddSystem<NavMeshMovementSystem>();
        else if (GetUnitData().m_MovementType == UnitMovementType.Vehicle)
            AddSystem<VehicleNavMovementSystem>();
        else if (GetUnitData().m_MovementType == UnitMovementType.Stationary)
            AddSystem<StationaryMovementSystem>();
        //Debug
        if (GameConstants.Instance.m_UnitDebugUI)
            AddSystem<DebugSystem>();
        //逻辑
        AddSystem<MechSystem>();
        AddSystem<PawnAISystem>();
        //玩家控制
        AddSystem<LootBindSystem>();
        AddSystem<MountSystem>();
        AddSystem<VehicleSystem>().EnableSubSystem(false);
        AddSystem<PlayerControlMovementSystem>().EnableSubSystem(false);
        AddSystem<PlayerInteractionSystem>().EnableSubSystem(false);
        AddSystem<PlayerControlLocoAnimatorSystem>().EnableSubSystem(false);
        AddSystem<ChargeSystem>();
        AddSystem<SlotWeaponSystem>().EnableSubSystem(false);
        AddSystem<InputControllerSystem>().EnableSubSystem(false);
        AddSystem<UISystem>().EnableSubSystem(false);
    }
    public override void OnUnitCoreDestroyed()
    {

    }
}