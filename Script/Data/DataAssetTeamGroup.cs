//-----------------------------------
// DataAssetTeamGroup
//-----------------------------------
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "DataAssetTeamGroup_", menuName = "ScriptableObjects/TeamGroup/DataAssetTeamGroup")]
public class DataAssetTeamGroup : GuidAssetBase
{
    public List<DataAssetTeam> m_Teams;
}