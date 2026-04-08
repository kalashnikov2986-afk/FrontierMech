//-----------------------------------
// RewardDatabase
//-----------------------------------
using UnityEngine;

[CreateAssetMenu(fileName = "GlobalRewardDatabase", menuName = "ScriptableObjects/Global/GlobalRewardDatabase", order = 10)]
public class GlobalRewardDatabase : DatabaseBase<DataAssetReward>
{
    protected override string GetGuid(DataAssetReward data)
    {
        return data.AssetGuid;
    }
}