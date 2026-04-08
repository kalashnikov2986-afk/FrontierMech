//-----------------------------------
// GlobalInventoryDatabase
//-----------------------------------
using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "GlobalInventoryDatabase", menuName = "ScriptableObjects/Global/GlobalInventoryDatabase")]
public class GlobalInventoryDatabase : DatabaseBase<DataAssetInventory>
{
    protected override string GetGuid(DataAssetInventory data)
    {
        return data.AssetGuid;
    }
}
