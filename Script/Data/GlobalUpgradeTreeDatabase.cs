using UnityEngine;
//-----------------------------------
// UpgradeTreeDatabase
//-----------------------------------
[CreateAssetMenu(fileName = "GlobalUpgradeTreeDatabase", menuName = "ScriptableObjects/Global/GlobalUpgradeTreeDatabase")]
public class GlobalUpgradeTreeDatabase : DatabaseBase<DataAssetUpgradeTree>
{
    protected override string GetGuid(DataAssetUpgradeTree data)
    {
        return data.AssetGuid;
    }
}
