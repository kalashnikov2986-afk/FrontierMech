//-----------------------------------
// LootGroupKeyDrawer
//-----------------------------------
#if UNITY_EDITOR
using UnityEditor;

[CustomPropertyDrawer(typeof(RewardGroupKeyAttribute))]
public class RewardGroupKeyDrawer : DatabaseKeyDrawerBase<GlobalRewardGroupDatabase, DataAssetRewardGroup>
{
    protected override string DefaultDatabasePath
    {
        get { return "Assets/ScriptableObjects/GlobalDatabase/GlobalRewardGroupDatabase.asset"; }
    }

    protected override string GetKey(DataAssetRewardGroup data)
    {
        return data.AssetGuid;
    }
}
#endif