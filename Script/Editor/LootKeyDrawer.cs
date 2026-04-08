//-----------------------------------
// LootGroupKeyDrawer
//-----------------------------------
#if UNITY_EDITOR
using UnityEditor;

[CustomPropertyDrawer(typeof(LootKeyAttribute))]
public class LootKeyDrawer : DatabaseKeyDrawerBase<GlobalLootDatabase, DataAssetLoot>
{
    protected override string DefaultDatabasePath
    {
        get { return "Assets/ScriptableObjects/GlobalDatabase/GlobalLootDatabase.asset"; }
    }

    protected override string GetKey(DataAssetLoot data)
    {
        return data.AssetGuid;
    }
}
#endif