using System;
using System.Collections.Generic;
using UnityEngine;
public class UnitTowerPawn : UnitControlUpgradePawn
{
    public override void OnUnitCoreAwake()
    {
        base.OnUnitCoreAwake();
        AddSystem<TowerSystem>();
        AddSystem<AbilitySystemTower>();
    }
}