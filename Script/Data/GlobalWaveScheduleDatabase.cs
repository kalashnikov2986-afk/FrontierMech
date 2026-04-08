//-----------------------------------
// GlobalWaveScheduleDatabase
//-----------------------------------
using UnityEngine;

[CreateAssetMenu( fileName = "GlobalWaveScheduleDatabase", menuName = "ScriptableObjects/Global/GlobalWaveScheduleDatabase")]
public class GlobalWaveScheduleDatabase : DatabaseBase<DataAssetWaveSchedule>
{
    protected override string GetGuid(DataAssetWaveSchedule data)
    {
        return data.AssetGuid;
    }
}
