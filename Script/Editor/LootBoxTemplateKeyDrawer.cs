//-----------------------------------
// LootGroupKeyDrawer
//-----------------------------------
#if UNITY_EDITOR
using UnityEditor;

[CustomPropertyDrawer(typeof(LootBoxTemplateKeyAttribute))]
public class LootBoxTemplateKeyDrawer : DatabaseKeyDrawerBase<GlobalLootBoxTemplateDatabase, DataAssetLootBoxTemplate>
{
    protected override string DefaultDatabasePath
    {
        get { return "Assets/ScriptableObjects/GlobalDatabase/GlobalLootBoxTemplateDatabase.asset"; }
    }

    protected override string GetKey(DataAssetLootBoxTemplate data)
    {
        return data.AssetGuid;
    }
}
#endif