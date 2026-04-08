using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// RecipeStaticDatabase
//-----------------------------------
[CreateAssetMenu(fileName = "GlobalRecipeDatabase", menuName = "ScriptableObjects/Global/GlobalRecipeDatabase")]
public class GlobalRecipeDatabase : DatabaseBase<DataAssetRecipe>
{
    protected override string GetGuid(DataAssetRecipe data)
    {
        return data.AssetGuid;
    }
}
