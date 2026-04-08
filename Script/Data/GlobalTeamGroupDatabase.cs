//-----------------------------------
// GlobalTeamGroupDatabase
//-----------------------------------
using UnityEngine;

[CreateAssetMenu(fileName = "GlobalTeamGroupDatabase", menuName = "ScriptableObjects/Global/GlobalTeamGroupDatabase")]
public class GlobalTeamGroupDatabase : DatabaseBase<DataAssetTeamGroup>
{
    protected override string GetGuid(DataAssetTeamGroup data)
    {
        return data.AssetGuid;
    }
}
