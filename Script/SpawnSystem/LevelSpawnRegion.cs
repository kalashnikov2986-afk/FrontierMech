using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// LevelSpawnRegion (MonoBehaviour)
// 场景里的敌人刷怪区域 + 若干 Spawn 点
//-----------------------------------
public class LevelSpawnRegion : MonoBehaviour
{
    [Header("Region Identity")]
    [SerializeField] private int m_RegionId = 0;
    [SerializeField] private List<DataAssetWaveSchedule> m_PreferedSchedualeDatas;
    [SerializeField] private bool m_bUsePreferedScheduleData;
    [SerializeField] private LevelSpawnRegionTrigger m_Trigger;
    private bool m_bTriggered = false;

    [Header("Fixed Points")]
    [SerializeField] private List<TeamSpawner> m_Spawners;
    // 运行时预分配结果（不序列化到资源）
    [NonSerialized] private DataAssetWaveSchedule m_AssignedSchedule;
    // 对外访问
    public int RegionId { get { return m_RegionId; } }
    public bool UsePreferedScheduleData { get { return m_bUsePreferedScheduleData; } }
    public List<DataAssetWaveSchedule> GetPreferedSchedualeDatas { get { return m_PreferedSchedualeDatas; } }
    public List<TeamSpawner> Spawners => m_Spawners;
    public DataAssetWaveSchedule AssignedSchedule => m_AssignedSchedule;
    public void SetAssignedSchedule(DataAssetWaveSchedule schedule)
    {
        m_AssignedSchedule = schedule;
        if (m_Trigger)
            m_Trigger.ActiveTrigger();
    }
    public bool Triggered
    {
        get { return m_bTriggered; }
        set { m_bTriggered = value; }
    }
}
