using System;
using System.Collections.Generic;
using UnityEngine;

public class UnitMechCharger : UnitControlPawn
{
    public override void OnUnitCoreAwake()
    {
        base.OnUnitCoreAwake();
        AddSystem<UnitAbilityCharger>();
        AddSystem<SoftTargetSelectionSystem>();
    }
}