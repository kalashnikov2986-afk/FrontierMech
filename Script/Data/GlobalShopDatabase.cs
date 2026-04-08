using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// GlobalShopDatabase
//-----------------------------------
[CreateAssetMenu(fileName = "GlobalShopDatabase", menuName = "ScriptableObjects/Global/GlobalShopDatabase")]
public class GlobalShopDatabase : DatabaseBase<DataAssetShop>
{
    protected override string GetGuid(DataAssetShop data)
    {
        return data.AssetGuid;
    }
}
