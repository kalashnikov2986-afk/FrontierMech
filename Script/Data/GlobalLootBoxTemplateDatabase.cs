using System.Collections.Generic;
using System;
using UnityEngine;
//-----------------------------------
// LootBoxTemplateKeyAttribute
//-----------------------------------
public class LootBoxTemplateKeyAttribute : PropertyAttribute
{
}

[CreateAssetMenu(fileName = "GlobalLootBoxTemplateDatabase", menuName = "ScriptableObjects/Global/GlobalLootBoxTemplateDatabase")]
public class GlobalLootBoxTemplateDatabase : DatabaseBase<DataAssetLootBoxTemplate>
{
    protected override string GetGuid(DataAssetLootBoxTemplate data)
    {
        return data.AssetGuid;
    }
}