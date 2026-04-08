//-----------------------------------
// GlobalBuffDatabase
//-----------------------------------
using System;
using UnityEngine;

[CreateAssetMenu(fileName = "GlobalBuffDatabase", menuName = "ScriptableObjects/Global/GlobalBuffDatabase", order = 1)]
public class GlobalBuffDatabase : DatabaseBase<DataAssetBuff>
{
    protected override string GetGuid(DataAssetBuff data)
    {
        return data.AssetGuid;
    }
}
