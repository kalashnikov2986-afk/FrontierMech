using System.Collections.Generic;
using System;
using UnityEngine;
//-----------------------------------
// LootGroupKeyAttribute
//-----------------------------------
public class LootGroupKeyAttribute : PropertyAttribute
{
}

[CreateAssetMenu(fileName = "GlobalLootGroupDatabase", menuName = "ScriptableObjects/Global/GlobalLootGroupDatabase")]
public class GlobalLootGroupDatabase : DatabaseBase<DataAssetLootGroup>
{
    protected override string GetGuid(DataAssetLootGroup data)
    {
        return data.AssetGuid;
    }
}