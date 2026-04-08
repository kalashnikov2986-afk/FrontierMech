using System;
using System.Collections.Generic;
using UnityEngine;
public class UnitProtection : UnitCore
{
    public override GameConstants.UnitCoreType GetUnitCoreType()
    {
        return GameConstants.UnitCoreType.UnitCoreProtection;
    }
     
    public override void OnUnitCoreAwake()
    {
        AddSystem<UnitEventSystem>();
        AddSystem<BasicSystem>();
        AddSystem<ActionAbilitySystem>();
        AddSystem<CombatSystem>();
        AddSystem<UnitVisualSystem>();
        AddSystem<BuffSystem>();
        AddSystem<SkillSystem>();
        AddSystem<FeedbackSystem>();
        //¶¯»­
        AddSystem<AIAnimatorSystem>();
        //ÒÆ¶¯
        AddSystem<StationaryMovementSystem>();
        //Debug
        if (GameConstants.Instance.m_UnitDebugUI)
            AddSystem<DebugSystem>();
        //Âß¼­
        AddSystem<PawnAISystem>();
    }

    public override void OnUnitCoreDestroyed()
    {
        
    }
}