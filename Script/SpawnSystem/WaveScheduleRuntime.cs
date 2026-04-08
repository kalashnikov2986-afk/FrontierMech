using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// WaveScheduleRuntime
//-----------------------------------
public class WaveScheduleRuntime : IDisposable
{
    //-----------------------------------
    // 单波运行时数据
    //-----------------------------------
    public class WaveScheduleItemRuntime
    {
        public WaveScheduleDataItem m_ItemData;

        public float m_Delay;
        public bool m_DelayStarted;
        public float m_DelayStartTime;

        public bool m_SpawnRequested;
        public bool m_SpawnCompleted;

        public TeamSpawner m_Spawner;
        public List<UnitCore> m_AliveUnits = new List<UnitCore>();
    }

    public enum SpawnState
    {
        NotBegin,
        Running,
        Finish,
    }

    private SpawnState m_Status = SpawnState.NotBegin;

    private DataAssetWaveSchedule m_ScheduleData;
    private List<WaveScheduleItemRuntime> m_ScheduleItems = new List<WaveScheduleItemRuntime>();

    private int m_CurrentWaveIndex = 0;
    private float m_CurTime = 0f;
    private int m_CurrentKillCount = 0;
    private int m_WaitingSpawnCount = 0;

    private float m_LoopBaseTime = 0f;
    private float m_LoopIntervalTime = 0f;

    private List<TeamSpawner> m_Spawners;

    //-----------------------------------
    // 构造 / 事件订阅
    //-----------------------------------
    public WaveScheduleRuntime()
    {
        LevelUnitManager.Instance.m_OnUnitDead += OnUnitDead;
    }

    //-----------------------------------
    // 敌人死亡回调
    //-----------------------------------
    private void OnUnitDead(UnitCore core)
    {
        if (core == null)
        {
            return;
        }

        if (m_ScheduleItems == null)
        {
            return;
        }

        for (int i = 0; i < m_ScheduleItems.Count; i++)
        {
            WaveScheduleItemRuntime runtimeItem = m_ScheduleItems[i];
            if (runtimeItem.m_AliveUnits.Remove(core))
            {
                m_CurrentKillCount++;

                //if (LevelSpawnManager.Instance != null &&
                //    LevelSpawnManager.Instance.GetPerception() != null)
                //{
                //    LevelSpawnManager.Instance.GetPerception().OnEnemyDied(1);
                //}

                break;
            }
        }
    }

    //-----------------------------------
    // 全场当前存活敌人数（本 runtime）
    //-----------------------------------
    private int GetTotalAliveOnField()
    {
        if (m_ScheduleItems == null)
        {
            return 0;
        }

        int total = 0;
        for (int i = 0; i < m_ScheduleItems.Count; i++)
        {
            total += m_ScheduleItems[i].m_AliveUnits.Count;
        }

        return total;
    }

    //-----------------------------------
    // 是否场上清空
    //-----------------------------------
    private bool IsAllDeadOnField()
    {
        if (m_WaitingSpawnCount > 0)
        {
            return false;
        }

        return (GetTotalAliveOnField() == 0);
    }

    //-----------------------------------
    // 启动一个 WaveSchedule
    //-----------------------------------
    public void StartSpawn(DataAssetWaveSchedule scheduleData, List<TeamSpawner> spawners)
    {
        m_Spawners = spawners;
        m_ScheduleData = scheduleData;

        m_Status = SpawnState.Running;
        m_CurrentKillCount = 0;
        m_CurTime = 0f;
        m_CurrentWaveIndex = 0;
        m_WaitingSpawnCount = 0;

        m_LoopBaseTime = 0f;
        m_LoopIntervalTime = 0f;

        m_ScheduleItems = new List<WaveScheduleItemRuntime>();

        if (scheduleData == null || scheduleData.m_List == null)
        {
            Debug.LogWarning("[WaveScheduleRuntime] StartSpawn: scheduleData or m_List is null.");
            return;
        }

        for (int i = 0; i < scheduleData.m_List.Count; i++)
        {
            WaveScheduleDataItem dataItem = scheduleData.m_List[i];
            if (!dataItem.m_bEnable)
            {
                continue;
            }

            WaveScheduleItemRuntime runtimeItem = new WaveScheduleItemRuntime();
            runtimeItem.m_ItemData = dataItem;

            runtimeItem.m_Delay = UnityEngine.Random.Range(
                dataItem.m_TimeRange.x,
                dataItem.m_TimeRange.y
            );

            runtimeItem.m_DelayStarted = false;
            runtimeItem.m_DelayStartTime = 0f;
            runtimeItem.m_SpawnRequested = false;
            runtimeItem.m_SpawnCompleted = false;
            runtimeItem.m_Spawner = null;
            runtimeItem.m_AliveUnits = new List<UnitCore>();

            m_ScheduleItems.Add(runtimeItem);
        }

        if (m_ScheduleItems.Count > 0)
        {
            WaveScheduleItemRuntime first = m_ScheduleItems[0];
            first.m_DelayStarted = true;
            first.m_DelayStartTime = 0f;
        }
        else
        {
            m_Status = SpawnState.Finish;
        }
    }

    //-----------------------------------
    // 每帧更新
    //-----------------------------------
    public void UpdateSpawner()
    {
        if (m_Status != SpawnState.Running)
        {
            return;
        }

        if (LevelCombatLevelManager.Instance.m_LevelCombatPhaseSwitcher.GetCurPhaseEnum()
            != CombatLevelPhase.Phase.GamePlayPhase)
        {
            return;
        }

        float dt = Time.deltaTime;
        m_CurTime += dt;

        if (m_CurrentWaveIndex >= m_ScheduleItems.Count)
        {
            if (m_ScheduleData != null && m_ScheduleData.m_bLoop)
            {
                if (IsAllDeadOnField())
                {
                    RebuildScheduleForNextLoop();
                }
            }
            else
            {
                m_Status = SpawnState.Finish;
            }

            return;
        }

        WaveScheduleItemRuntime current = m_ScheduleItems[m_CurrentWaveIndex];

        if (!current.m_SpawnRequested)
        {
            if (!current.m_DelayStarted)
            {
                bool gateOk = false;

                if (m_CurrentWaveIndex == 0)
                {
                    gateOk = true;
                }
                else
                {
                    WaveScheduleItemRuntime prev = m_ScheduleItems[m_CurrentWaveIndex - 1];

                    if (prev.m_SpawnCompleted)
                    {
                        int totalAlive = GetTotalAliveOnField();
                        int gateRemain = prev.m_ItemData.m_KillGateRemainCount;

                        if (totalAlive <= gateRemain)
                        {
                            gateOk = true;
                        }
                    }
                }

                if (gateOk)
                {
                    current.m_DelayStarted = true;
                    current.m_DelayStartTime = m_CurTime;
                }
            }

            if (current.m_DelayStarted)
            {
                float elapsed = m_CurTime - current.m_DelayStartTime;
                if (elapsed >= current.m_Delay)
                {
                    RequestSpawn(current);
                }
            }
        }
    }

    //-----------------------------------
    // 发起这一波的实际 Spawn
    //-----------------------------------
    private void RequestSpawn(WaveScheduleItemRuntime runtimeItem)
    {
        if (runtimeItem == null)
        {
            return;
        }

        if (runtimeItem.m_SpawnRequested)
        {
            return;
        }

        if (m_Spawners == null || m_Spawners.Count == 0)
        {
            Debug.LogWarning("[WaveScheduleRuntime] RequestSpawn aborted: Spawner list is empty.");
            return;
        }

        WaveScheduleDataItem dataItem = runtimeItem.m_ItemData;

        DataAssetTeamGroup tdg =
            GlobalStaticDataManager.Instance.m_GlobalTeamGroupDatabase.GetByGuid(dataItem.m_TeamDataGroupID);

        if (tdg == null || tdg.m_Teams == null || tdg.m_Teams.Count == 0)
        {
            Debug.LogWarning("[WaveScheduleRuntime] RequestSpawn aborted: TeamDataGroup is null or empty.");
            return;
        }

        DataAssetTeam selectedTeam = tdg.m_Teams[UnityEngine.Random.Range(0, tdg.m_Teams.Count)];
        TeamSpawner selectedSpawner = m_Spawners[UnityEngine.Random.Range(0, m_Spawners.Count)];

        if (selectedSpawner == null || selectedTeam == null)
        {
            Debug.LogWarning("[WaveScheduleRuntime] RequestSpawn aborted: Spawner or TeamData is null.");
            return;
        }

        runtimeItem.m_Spawner = selectedSpawner;
        runtimeItem.m_SpawnRequested = true;

        int requestedMemberCount = selectedTeam.GetMaxNumber();
        m_WaitingSpawnCount += requestedMemberCount;

        GameMain.Instance.StartDelayedTimeCall_P2(
            GameConstants.m_WarningDuration,
            (selectedTeam_p, runtimeItem_p) =>
            {
                selectedSpawner.Spawn(
                    selectedTeam_p,
                    runtimeItem_p.m_ItemData.m_DropPodObj,
                    (aiTeam) =>
                    {
                        int actualMemberCount = 0;

                        if (aiTeam != null)
                        {
                            actualMemberCount = aiTeam.m_Members.Count;

                            for (int i = 0; i < actualMemberCount; i++)
                            {
                                if (aiTeam.m_Members[i] != null)
                                {
                                    UnitCore core = aiTeam.m_Members[i].GetUnitCore();
                                    if (core != null)
                                    {
                                        runtimeItem_p.m_AliveUnits.Add(core);
                                    }
                                }
                            }

                            AssignTeamTask(runtimeItem_p, aiTeam);

                            //if (LevelSpawnManager.Instance != null &&
                            //    LevelSpawnManager.Instance.GetPerception() != null)
                            //{
                            //    LevelSpawnManager.Instance.GetPerception().OnEnemySpawned(actualMemberCount);
                            //}

                            //if (LevelSpawnManager.Instance != null)
                            //{
                            //    LevelSpawnManager.Instance.NotifyCombatHot();
                            //}
                        }

                        m_WaitingSpawnCount -= requestedMemberCount;
                        if (m_WaitingSpawnCount < 0)
                        {
                            m_WaitingSpawnCount = 0;
                        }

                        runtimeItem_p.m_SpawnCompleted = true;

                        if (m_CurrentWaveIndex < m_ScheduleItems.Count &&
                            runtimeItem_p == m_ScheduleItems[m_CurrentWaveIndex])
                        {
                            m_CurrentWaveIndex++;

                            if (m_CurrentWaveIndex >= m_ScheduleItems.Count &&
                                (m_ScheduleData == null || !m_ScheduleData.m_bLoop))
                            {
                                m_Status = SpawnState.Finish;
                            }
                        }
                    },
                    true
                );
            },
            selectedTeam,
            runtimeItem
        );
    }

    //-----------------------------------
    // 给整队赋长期行为
    //-----------------------------------
    private void AssignTeamTask(WaveScheduleItemRuntime runtimeItem, AITeam aiTeam)
    {
        TeamLongTermTaskBase.CreateTeamLongTermTaskParam taskCreator = null;

        if (runtimeItem.m_ItemData.m_BehaviourType == GameConstants.BehaviourType.MoveEngagePlayer)
        {
            UnitCore player = LevelUnitManager.Instance.GetWanderMech();
            taskCreator = TeamLongTermTaskBase.CreateTeamLongTermTaskParam.CreateEngageTask(
                player.transform.position,
                runtimeItem.m_Spawner.transform.forward,
                GameConstants.m_PatrolDefendRadius
            );
        }
        else if (runtimeItem.m_ItemData.m_BehaviourType == GameConstants.BehaviourType.MoveEngageTrain)
        {
            UnitCore player = LevelUnitManager.Instance.GetHoverTrain();
            taskCreator = TeamLongTermTaskBase.CreateTeamLongTermTaskParam.CreateEngageTask(
                player.transform.position,
                runtimeItem.m_Spawner.transform.forward,
                GameConstants.m_PatrolDefendRadius
            );
        }
        else if (runtimeItem.m_ItemData.m_BehaviourType == GameConstants.BehaviourType.MoveEngagePos)
        {
            taskCreator = TeamLongTermTaskBase.CreateTeamLongTermTaskParam.CreateEngageTask(
                runtimeItem.m_Spawner.transform.position,
                runtimeItem.m_Spawner.transform.forward,
                GameConstants.m_PatrolDefendRadius
            );
        }
        else if (runtimeItem.m_ItemData.m_BehaviourType == GameConstants.BehaviourType.MoveDefendPos)
        {
            taskCreator = TeamLongTermTaskBase.CreateTeamLongTermTaskParam.CreateDefendTask(
                runtimeItem.m_Spawner.transform.position,
                runtimeItem.m_Spawner.transform.forward,
                GameConstants.m_PatrolDefendRadius
            );
        }
        else if (runtimeItem.m_ItemData.m_BehaviourType == GameConstants.BehaviourType.Patrol)
        {
            LightWeightPath path = runtimeItem.m_Spawner.m_Path;
            taskCreator = TeamLongTermTaskBase.CreateTeamLongTermTaskParam.CreatePatrolTask(
                path,
                GameConstants.m_PatrolDefendRadius,
                true
            );
        }

        if (taskCreator != null)
        {
            aiTeam.ImmeidiateAssignTeamTask(
                TeamLongTermTaskBase.CreateTeamLongTermTaskWithParams(taskCreator));
        }
    }

    //-----------------------------------
    // 外部查询：击杀数
    //-----------------------------------
    public int GetKillCount()
    {
        return m_CurrentKillCount;
    }

    //-----------------------------------
    // 外部：更新可用 Spawner
    //-----------------------------------
    public void UpdateTeamSpawners(List<TeamSpawner> candidateTeamSpawners)
    {
        m_Spawners = candidateTeamSpawners;
    }

    //-----------------------------------
    // 是否已经结束且场上清空
    //-----------------------------------
    public bool IsFinished()
    {
        return (m_Status == SpawnState.Finish && IsAllDeadOnField());
    }

    //-----------------------------------
    // 循环刷新
    //-----------------------------------
    private void RebuildScheduleForNextLoop()
    {
        if (m_ScheduleData == null)
        {
            return;
        }

        m_LoopIntervalTime = UnityEngine.Random.Range(
            m_ScheduleData.m_LoopIntervalTimeRange.x,
            m_ScheduleData.m_LoopIntervalTimeRange.y
        );

        m_LoopBaseTime = m_CurTime + m_LoopIntervalTime;
        m_CurTime = m_LoopBaseTime;

        for (int i = 0; i < m_ScheduleItems.Count; i++)
        {
            WaveScheduleItemRuntime runtimeItem = m_ScheduleItems[i];
            WaveScheduleDataItem dataItem = runtimeItem.m_ItemData;

            runtimeItem.m_Delay = UnityEngine.Random.Range(
                dataItem.m_TimeRange.x,
                dataItem.m_TimeRange.y
            );

            runtimeItem.m_DelayStarted = false;
            runtimeItem.m_DelayStartTime = 0f;
            runtimeItem.m_SpawnRequested = false;
            runtimeItem.m_SpawnCompleted = false;
            runtimeItem.m_Spawner = null;
        }

        if (m_ScheduleItems.Count > 0)
        {
            WaveScheduleItemRuntime first = m_ScheduleItems[0];
            first.m_DelayStarted = true;
            first.m_DelayStartTime = m_CurTime;
        }

        m_CurrentWaveIndex = 0;
        m_Status = SpawnState.Running;
    }

    //-----------------------------------
    // 状态
    //-----------------------------------
    public SpawnState GetStatus()
    {
        return m_Status;
    }

    //-----------------------------------
    // 强制停止
    //-----------------------------------
    public void StopSpawn()
    {
        if (m_Status == SpawnState.Finish)
        {
            return;
        }

        m_Status = SpawnState.Finish;
        m_CurrentWaveIndex = (m_ScheduleItems != null) ? m_ScheduleItems.Count : 0;
        m_WaitingSpawnCount = 0;
    }

    //-----------------------------------
    // 释放
    //-----------------------------------
    public void Dispose()
    {
        LevelUnitManager.Instance.m_OnUnitDead -= OnUnitDead;
    }
}