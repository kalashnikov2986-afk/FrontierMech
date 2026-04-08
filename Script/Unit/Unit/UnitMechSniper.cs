using System;
using System.Collections.Generic;
using UnityEngine;

public class UnitMechSniper : UnitControlPawn
{
    public override void OnUnitCoreAwake()
    {
        base.OnUnitCoreAwake();
        AddSystem<AbilitySystemSniper>();
    }
}