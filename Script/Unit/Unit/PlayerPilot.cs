using System.Collections.Generic;
using UnityEngine;

public class PlayerPilot : UnitCore
{
    public override GameConstants.UnitCoreType GetUnitCoreType()
    {
        return GameConstants.UnitCoreType.UnitCorePilot;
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

        //Debug
        if (GameConstants.Instance.m_UnitDebugUI)
            AddSystem<DebugSystem>();
        //逻辑
        AddSystem<PilotSystem>();
        //玩家动画
        AddSystem<LootBindSystem>();
        AddSystem<PlayerControlLocoAnimatorSystem>().EnableSubSystem(true);
        //玩家控制
        AddSystem<PlayerControlMovementSystem>().EnableSubSystem(true);
        //AddSystem<PilotMovementSystem>().EnableSubSystem(true);
        AddSystem<PlayerInteractionSystem>().EnableSubSystem(true);
        AddSystem<ChargeSystem>();
        AddSystem<SlotWeaponSystem>().EnableSubSystem(true);
        AddSystem<InputControllerSystem>().EnableSubSystem(true);
        AddSystem<UISystem>().EnableSubSystem(true);
        
        //特殊能力
        AddSystem<AbilitySystemPilot>().EnableSubSystem(true);

        LevelUnitManager.Instance.SetPlayerPilot(this);
        //LevelUnitManager.Instance.SetCurrentControl(this);
    }
    public override void OnUnitCoreDestroyed()
    {
        
    }
}