using System;
using System.Collections.Generic;
using UnityEngine;
[RequireComponent(typeof(GenericObjectHandle))]
public class UnitPawn : UnitCore
{
    public override GameConstants.UnitCoreType GetUnitCoreType()
    {
        return GameConstants.UnitCoreType.UnitCoreTypePawn;
    }

    public override void OnUnitCoreAwake()
    {
        //»ù´¡
        AddSystem<UnitEventSystem>();
        AddSystem<BasicSystem>();
        AddSystem<ActionAbilitySystem>();
        AddSystem<CombatSystem>();
        AddSystem<UnitVisualSystem>();
        AddSystem<BuffSystem>();
        AddSystem<SkillSystem>();
        AddSystem<FeedbackSystem>();
        //¶¯»­
        if (GetUnitData().m_LocomotionType == UnitLocomotionType.FullLoco)
            AddSystem<FullLocoAnimatorSystem>();
        else if (GetUnitData().m_LocomotionType == UnitLocomotionType.PartialLoco)
            AddSystem<PartialLocoAnimatorSystem>();
        else if (GetUnitData().m_LocomotionType == UnitLocomotionType.NonLoco)
            AddSystem<NonLocoAnimatorSystem>();
        else if (GetUnitData().m_LocomotionType == UnitLocomotionType.NoAnim)
            AddSystem<AIAnimatorSystem>();
        //ÒÆ¶¯
        if (GetUnitData().m_MovementType == UnitMovementType.Biped 
            || GetUnitData().m_MovementType == UnitMovementType.Fly)
            AddSystem<NavMeshMovementSystem>();
        else if(GetUnitData().m_MovementType == UnitMovementType.Vehicle)
            AddSystem<VehicleNavMovementSystem>();
        else if (GetUnitData().m_MovementType == UnitMovementType.Stationary)
            AddSystem<StationaryMovementSystem>();
        else if (GetUnitData().m_MovementType == UnitMovementType.Spline)
            AddSystem<SplineMovementSystem>();
        //Debug
        if (GameConstants.Instance.m_UnitDebugUI)
            AddSystem<DebugSystem>();
        //Âß¼­
        AddSystem<PawnAISystem>();
        if (GetUnitData().m_MovementType != UnitMovementType.Stationary)
            AddSystem<KnockbackSystem>();
    }

    public override void OnUnitCoreDestroyed()
    {
        
    }
}