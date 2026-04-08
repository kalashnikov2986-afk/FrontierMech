//-----------------------------------
// RewardDatabase
//-----------------------------------
using UnityEngine;

//-----------------------------------
// LootGroupKeyAttribute
//-----------------------------------
public class RewardGroupKeyAttribute : PropertyAttribute
{
}

[CreateAssetMenu(fileName = "GlobalRewardGroupDatabase", menuName = "ScriptableObjects/Global/GlobalRewardGroupDatabase", order = 10)]
public class GlobalRewardGroupDatabase : DatabaseBase<DataAssetRewardGroup>
{
    protected override string GetGuid(DataAssetRewardGroup data)
    {
        return data.AssetGuid;
    }
}