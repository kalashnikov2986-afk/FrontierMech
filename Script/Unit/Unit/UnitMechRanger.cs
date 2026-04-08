using System;
using System.Collections.Generic;
using UnityEngine;

public class UnitMechRanger : UnitControlPawn
{
    public override void OnUnitCoreAwake()
    {
        base.OnUnitCoreAwake();
        AddSystem<AbilitySystemRanger>();
    }
}