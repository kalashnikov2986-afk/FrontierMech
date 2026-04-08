//-----------------------------------
// GlobalTeamDatabase
//-----------------------------------
using UnityEngine;

[CreateAssetMenu(fileName = "GlobalTeamDatabase", menuName = "ScriptableObjects/Global/GlobalTeamDatabase")]
public class GlobalTeamDatabase : DatabaseBase<DataAssetTeam>
{
    protected override string GetGuid(DataAssetTeam data)
    {
        return data.AssetGuid;
    }
}
