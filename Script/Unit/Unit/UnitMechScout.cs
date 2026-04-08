using System;
using System.Collections.Generic;
using UnityEngine;

public class UnitMechScout : UnitControlPawn
{
    public override void OnUnitCoreAwake()
    {
        base.OnUnitCoreAwake();
        AddSystem<AbilitySystemScout>();
    }
}