using System.Collections.Generic;
using System;
using UnityEngine;
//-----------------------------------
// SpawnRegionKeyAttribute
//-----------------------------------
public class SpawnRegionKeyAttribute : PropertyAttribute
{
}

[CreateAssetMenu(fileName = "GlobalSpawnRegionDatabase", menuName = "ScriptableObjects/Global/GlobalSpawnRegionDatabase")]
public class GlobalSpawnRegionDatabase : DatabaseBase<DataAssetSpawnRegion>
{
    protected override string GetGuid(DataAssetSpawnRegion data)
    {
        return data.AssetGuid;
    }
}