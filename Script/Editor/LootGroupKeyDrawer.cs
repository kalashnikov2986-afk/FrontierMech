//-----------------------------------
// LootGroupKeyDrawer
//-----------------------------------
#if UNITY_EDITOR
using UnityEditor;

[CustomPropertyDrawer(typeof(LootGroupKeyAttribute))]
public class LootGroupKeyDrawer : DatabaseKeyDrawerBase<GlobalLootGroupDatabase, DataAssetLootGroup>
{
    protected override string DefaultDatabasePath
    {
        get { return "Assets/ScriptableObjects/GlobalDatabase/GlobalLootGroupDatabase.asset"; }
    }

    protected override string GetKey(DataAssetLootGroup data)
    {
        return data.AssetGuid;
    }
}
#endif