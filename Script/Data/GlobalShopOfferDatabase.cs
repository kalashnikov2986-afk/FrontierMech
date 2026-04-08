using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// GlobalShopOfferDatabase
//-----------------------------------
[CreateAssetMenu(fileName = "GlobalShopOfferDatabase", menuName = "ScriptableObjects/Global/GlobalShopOfferDatabase")]
public class GlobalShopOfferDatabase : DatabaseBase<DataAssetShopOffer>
{
    protected override string GetGuid(DataAssetShopOffer data)
    {
        return data.AssetGuid;
    }
}
