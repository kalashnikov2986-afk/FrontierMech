using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// LevelSpawnManager
// - 波次执行入口
// - 感知层
// - 四阶段导演节奏层
//-----------------------------------
public class LevelSpawnManager : MonoBehaviour
{
    public static LevelSpawnManager Instance;

    [Header("Interval Tick (seconds)")]
    public float m_IntervalSec = 0.5f;

    [Header("Perception")]
    public LevelSpawnPerception m_Perception = new LevelSpawnPerception();

    [Header("Director Pacing")]
    public LevelSpawnDirectorPacing m_DirectorPacing = new LevelSpawnDirectorPacing();

    [Header("Debug Raid Seed")]
    public int m_DebugRaidSeed = 12345;

    private float m_IntervalAcc = 0f;
    private List<WaveScheduleRuntime> m_ActiveSpawners = new List<WaveScheduleRuntime>();

    //-----------------------------------
    // 单例
    //-----------------------------------
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            Initialize();
        }
        else
        {
            Instance.Initialize();
        }
    }

    //-----------------------------------
    // 初始化 / 反初始化
    //-----------------------------------
    public void Initialize()
    {
        if (m_Perception != null)
        {
            m_Perception.Reset();
        }

        if (m_DirectorPacing != null)
        {
            m_DirectorPacing.Reset();
        }

        m_ActiveSpawners.Clear();
        m_IntervalAcc = 0f;
    }

    public void Uninitalize()
    {
        for (int i = 0; i < m_ActiveSpawners.Count; ++i)
        {
            if (m_ActiveSpawners[i] != null)
            {
                m_ActiveSpawners[i].StopSpawn();
                m_ActiveSpawners[i].Dispose();
            }
        }

        m_ActiveSpawners.Clear();
    }

    //-----------------------------------
    // 每帧更新
    //-----------------------------------
    public void UpdateSpawn()
    {
        float dt = Time.deltaTime;

        if (m_Perception != null)
        {
            m_Perception.FrameTick(dt);
        }

        if (m_DirectorPacing != null && m_Perception != null)
        {
            m_DirectorPacing.FrameTick(dt, m_Perception);
        }

        m_IntervalAcc += dt;
        if (m_IntervalAcc >= m_IntervalSec)
        {
            float interval = m_IntervalAcc;
            m_IntervalAcc = 0f;

            if (m_Perception != null)
            {
                m_Perception.IntervalTick(interval);
            }

            if (m_DirectorPacing != null && m_Perception != null)
            {
                m_DirectorPacing.IntervalTick(interval, m_Perception);
            }
        }

        UpdateSpawners();
        UpdateDebugInfo();
    }

    //-----------------------------------
    // 外部访问：Perception / Director
    //-----------------------------------
    public LevelSpawnPerception GetPerception()
    {
        return m_Perception;
    }

    public LevelSpawnDirectorPacing GetDirectorPacing()
    {
        return m_DirectorPacing;
    }

    //-----------------------------------
    // 外部事件接口
    //-----------------------------------
    /*
    public void NotifyCombatHot()
    {
        if (m_Perception != null)
        {
            m_Perception.NotifyCombatHot();
        }
    }
    */
    /*
    public void AddPressureImpulse(float value)
    {
        if (m_Perception != null)
        {
            m_Perception.AddPressureImpulse(value);
        }
    }
    */
    public void RequestExpiringCalmWindow(
        float graceDuration,
        float totalDuration,
        float pressureCap)
    {
        if (m_DirectorPacing != null)
        {
            m_DirectorPacing.RequestExpiringCalmWindow(
                graceDuration,
                totalDuration,
                pressureCap);
        }
    }

    public void EndExpiringCalmWindowNow(bool enterBuildUp)
    {
        if (m_DirectorPacing != null)
        {
            m_DirectorPacing.EndForcedCalmNow(enterBuildUp);
        }
    }

    /*
    //-----------------------------------
    // 未来给动态导演刷怪器用
    //-----------------------------------
    public bool CanIssuePressureSpawnAttempt()
    {
        if (m_DirectorPacing == null)
        {
            return false;
        }

        return m_DirectorPacing.CanIssuePressureSpawnAttempt();
    }

    public void NotifyPressureSpawnAttempt(bool success)
    {
        if (m_DirectorPacing != null)
        {
            m_DirectorPacing.NotifyPressureSpawnAttempt(success);
        }

        if (success && m_Perception != null)
        {
            m_Perception.NotifyCombatHot();
        }
    }
    */
    //-----------------------------------
    // 调试
    //-----------------------------------

    private void UpdateDebugInfo()
    {
        if (GlobalDebugManager.Instance == null)
        {
            return;
        }

        LevelSpawnDirectorPacing pacing = m_DirectorPacing;
        LevelSpawnPerception perception = m_Perception;
        SpawnDirector director = SpawnDirector.Instance;

        //-----------------------------------
        // PACING
        //-----------------------------------
        GlobalDebugManager.Instance.SetInfo(GlobalDebugManager.Header("PACING"), "");

        GlobalDebugManager.Instance.SetInfo(
            "阶段",
            GlobalDebugManager.FormatPhaseText(director.GetPhase()));

        GlobalDebugManager.Instance.SetInfo(
            "压力",
            GlobalDebugManager.FormatPressureText(pacing.GetCurrentPressure()));

        GlobalDebugManager.Instance.SetInfo(
            "阶段用时",
            GlobalDebugManager.Info(pacing.GetPhaseElapsed().ToString("F1") + "s"));

        GlobalDebugManager.Instance.SetInfo(
            "强制平静",
            GlobalDebugManager.FormatForcedCalmText(pacing));

        //-----------------------------------
        // COMBAT
        //-----------------------------------
        GlobalDebugManager.Instance.SetInfo(GlobalDebugManager.Header("COMBAT"), "");

        GlobalDebugManager.Instance.SetInfo(
            "CombatHot",
            GlobalDebugManager.FormatCombatHotText(perception));

        GlobalDebugManager.Instance.SetInfo(
            "受伤(M/T)",
            "Mech " + GlobalDebugManager.FormatDamageText(perception.GetRecentDamageToMech())
            + "  |  Train " + GlobalDebugManager.FormatDamageText(perception.GetRecentDamageToTrain()));

        GlobalDebugManager.Instance.SetInfo(
            "近敌(M/T)",
            "Mech " + GlobalDebugManager.FormatCountText(perception.GetEnemiesNearMech(), 3, 6)
            + "  |  Train " + GlobalDebugManager.FormatCountText(perception.GetEnemiesNearTrain(), 3, 6));

        GlobalDebugManager.Instance.SetInfo(
            "总生成",
            GlobalDebugManager.Info(perception.GetTotalEnemySpawned().ToString()));

        //-----------------------------------
        // THREATS
        //-----------------------------------
        GlobalDebugManager.Instance.SetInfo(GlobalDebugManager.Header("THREATS"), "");

        GlobalDebugManager.Instance.SetInfo(
            GlobalDebugManager.Good("Wanderers"),
            GlobalDebugManager.FormatThreatLine(
                perception.GetCurrentAliveWandererTeams(),
                perception.GetCurrentAliveWandererEnemy(),
                4,
                8));

        GlobalDebugManager.Instance.SetInfo(
            GlobalDebugManager.Warn("Mobs"),
            GlobalDebugManager.FormatThreatLine(
                perception.GetCurrentAliveMobTeams(),
                perception.GetCurrentAliveMobEnemy(),
                6,
                12));

        GlobalDebugManager.Instance.SetInfo(
            GlobalDebugManager.Rich("Specials", "#FF8FAB"),
            GlobalDebugManager.FormatThreatLine(
                perception.GetCurrentAliveSpecialTeams(),
                perception.GetCurrentAliveSpecialEnemy(),
                2,
                4));

        //-----------------------------------
        // TIMERS
        //-----------------------------------
        GlobalDebugManager.Instance.SetInfo(GlobalDebugManager.Header("TIMERS"), "");

        GlobalDebugManager.Instance.SetInfo(
            "Mob Ready",
            GlobalDebugManager.FormatTimerText(director.GetRemainToNextMobSpawn()));

        int slotCount = director.GetEnabledSpecialSlotCount();

        GlobalDebugManager.Instance.SetInfo(
            "Special Slots",
            GlobalDebugManager.Info(slotCount.ToString()));

        for (int i = 0; i < 3; ++i)
        {
            string key = "Slot " + i;

            if (i < slotCount)
            {
                GlobalDebugManager.Instance.SetInfo(
                    key,
                    GlobalDebugManager.FormatTimerText(director.GetRemainToNextSpecialSlot(i)));
            }
            else
            {
                GlobalDebugManager.Instance.SetInfo(
                    key,
                    GlobalDebugManager.Dim("--"));
            }
        }
    }

    //-----------------------------------
    // Spawner Runtime 管理
    //-----------------------------------
    public void AddWaveScheduleRuntime(WaveScheduleRuntime spawn)
    {
        m_ActiveSpawners.Add(spawn);
    }

    public void RemoveWaveScheduleRuntime(WaveScheduleRuntime spawner)
    {
        if (m_ActiveSpawners.Contains(spawner))
        {
            spawner.Dispose();
            m_ActiveSpawners.Remove(spawner);
        }
    }

    private void UpdateSpawners()
    {
        for (int i = m_ActiveSpawners.Count - 1; i >= 0; --i)
        {
            WaveScheduleRuntime runtime = m_ActiveSpawners[i];
            if (runtime == null)
            {
                m_ActiveSpawners.RemoveAt(i);
                continue;
            }

            if (runtime.GetStatus() == WaveScheduleRuntime.SpawnState.Running)
            {
                runtime.UpdateSpawner();
            }

            if (runtime.IsFinished())
            {
                RemoveWaveScheduleRuntime(runtime);
            }
        }
    }

    //-----------------------------------
    // 由 RegionTrigger 调用
    //-----------------------------------
    public void OnRegionEntered(LevelSpawnRegion region)
    {
        if (region == null || region.Triggered)
        {
            return;
        }

        DataAssetWaveSchedule schedule = region.AssignedSchedule;
        if (schedule == null)
        {
            return;
        }

        if (region.Spawners.Count == 0)
        {
            Debug.LogWarning($"[LevelSpawnManager] Region {region.RegionId} has AssignedSchedule but no valid TeamSpawner.");
            return;
        }

        WaveScheduleRuntime runtime = new WaveScheduleRuntime();
        runtime.StartSpawn(schedule, region.Spawners);
        AddWaveScheduleRuntime(runtime);
    }

    //-----------------------------------
    // Region 预分配
    //-----------------------------------
    public void PreallocateRegionSchedules(int raidSeed, List<LevelSpawnRegion> regionsInChunk)
    {
        System.Random random = new System.Random(raidSeed);

        foreach (LevelSpawnRegion region in regionsInChunk)
        {
            if (region == null)
            {
                continue;
            }

            List<TeamSpawner> spawners = region.Spawners;
            if (spawners == null || spawners.Count == 0)
            {
                region.SetAssignedSchedule(null);
                continue;
            }

            DataAssetWaveSchedule scheduleData = null;
            if (!region.UsePreferedScheduleData || region.GetPreferedSchedualeDatas.Count == 0)
            {
                scheduleData = PickWaveScheduleIdForRegion(region, random);
            }
            else
            {
                scheduleData = PickPreferedScheduleIdForRegion(region, random);
            }

            if (!scheduleData)
            {
                region.SetAssignedSchedule(null);
                continue;
            }

            if (scheduleData == null)
            {
                Debug.LogWarning($"[LevelSpawnManager] Region {region.RegionId} picked null WaveScheduleData.");
                region.SetAssignedSchedule(null);
                continue;
            }

            region.SetAssignedSchedule(scheduleData);
        }
    }

    private DataAssetWaveSchedule PickPreferedScheduleIdForRegion(LevelSpawnRegion region, System.Random random)
    {
        List<DataAssetWaveSchedule> allSchedules = region.GetPreferedSchedualeDatas;
        if (allSchedules == null || allSchedules.Count == 0)
        {
            return null;
        }

        int index = random.Next(0, allSchedules.Count);
        return allSchedules[index];
    }

    private DataAssetWaveSchedule PickWaveScheduleIdForRegion(LevelSpawnRegion region, System.Random random)
    {
        List<DataAssetWaveSchedule> allSchedules =
            GlobalStaticDataManager.Instance.m_GlobalWaveScheduleDatabase.GetAll();

        if (allSchedules == null || allSchedules.Count == 0)
        {
            return null;
        }

        int index = random.Next(0, allSchedules.Count);
        return allSchedules[index];
    }
}