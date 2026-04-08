//-----------------------------------
// GlobalPlayerWeaponDatabase
//-----------------------------------
using UnityEngine;

[CreateAssetMenu(fileName = "GlobalPlayerWeaponDatabase", menuName = "ScriptableObjects/Global/GlobalPlayerWeaponDatabase")]
public class GlobalPlayerWeaponDatabase : DatabaseBase<DataAssetPlayerWeapon>
{
    protected override string GetGuid(DataAssetPlayerWeapon data)
    {
        return data.AssetGuid;
    }
}
