using System;
using System.Collections.Generic;
using UnityEngine;

public class UnitMechGuardian : UnitControlPawn
{
    public override void OnUnitCoreAwake()
    {
        base.OnUnitCoreAwake();
        AddSystem<AbilitySystemGuardian>();
    }
}