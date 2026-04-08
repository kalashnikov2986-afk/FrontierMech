using System;
using System.Collections.Generic;
using UnityEngine;
public class DecoyBeacon : UnitProtection
{
    public override GameConstants.UnitCoreType GetUnitCoreType()
    {
        return GameConstants.UnitCoreType.UnitCoreTypePawn;
    }

    public override void OnUnitCoreAwake()
    {
        base.OnUnitCoreAwake();
        AddSystem<DecoyBeaconSystem>();
    }

    public override void OnUnitCoreDestroyed()
    {
        
    }
}