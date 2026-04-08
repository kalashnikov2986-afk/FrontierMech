//-----------------------------------
// GlobalUnitDatabase
//-----------------------------------
using UnityEngine;

[CreateAssetMenu(fileName = "GlobalUnitDatabase", menuName = "ScriptableObjects/Global/GlobalUnitDatabase")]
public class GlobalUnitDatabase : DatabaseBase<DataAssetUnit>
{
    protected override string GetGuid(DataAssetUnit data)
    {
        return data.AssetGuid;
    }
}
