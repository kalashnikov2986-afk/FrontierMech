using System;
using System.Collections.Generic;
using UnityEngine;

public class UnitHoverTrain : UnitCore
{
    public override GameConstants.UnitCoreType GetUnitCoreType()
    {
        return GameConstants.UnitCoreType.UnitHoverTrain;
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
        AddSystem<PartialLocoAnimatorSystem>();
        //移动
        AddSystem<TrainMovementSystem>();
        
        //Debug
        if (GameConstants.Instance.m_UnitDebugUI)
            AddSystem<DebugSystem>();
        //逻辑
        AddSystem<HoverTrainSubSystem>();
        AddSystem<HoverTrainUISystem>();
        
        //玩家控制
        AddSystem<LootBindSystem>();
        AddSystem<PlayerInteractionSystem>().EnableSubSystem(true);
        //AddSystem<InputControllerSystem>();
        //AddSystem<UISystem>();
    }

    public override void OnUnitCoreDestroyed()
    {
        
    }
}