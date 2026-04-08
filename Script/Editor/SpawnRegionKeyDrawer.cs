//-----------------------------------
// SpawnRegionKeyDrawer
//-----------------------------------
#if UNITY_EDITOR
using UnityEditor;

[CustomPropertyDrawer(typeof(SpawnRegionKeyAttribute))]
public class SpawnRegionKeyDrawer : DatabaseKeyDrawerBase<GlobalSpawnRegionDatabase, DataAssetSpawnRegion>
{
    protected override string DefaultDatabasePath
    {
        get { return "Assets/ScriptableObjects/GlobalDatabase/GlobalSpawnRegionDatabase.asset"; }
    }

    protected override string GetKey(DataAssetSpawnRegion data)
    {
        return data.AssetGuid;
    }
}
#endif