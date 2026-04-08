using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// 合并版：主线(串行) + 子线(并行) + 可突变
//-----------------------------------
public class MissionRuntime
{
    private LevelMissionManager m_MissionMgr;
    private MissionRuntimeContext m_Ctx;
    private DataAssetTask m_MissionData;
    // —— 主线（串行） ——
    private List<ObjectiveRuntime> m_MainChain = new List<ObjectiveRuntime>();
    private int m_MainIndex = 0;
    private MissionPhase m_Phase = MissionPhase.NotStarted;
    private float m_MissionStartTime;
    // —— 子线（并行） ——
    private List<ObjectiveRuntime> m_SideTasks = new List<ObjectiveRuntime>();
    private List<ObjectiveRuntime> m_ProgressTasks = new List<ObjectiveRuntime>();
    
    private Dictionary<int, int> m_ChunkCrystalSeederKeepCount = new Dictionary<int, int>();
    private MapChunk m_CurrentMainRoadFallbackChunk;
    public MissionRuntime(LevelMissionManager missionMgr)
    {
        m_MissionMgr = missionMgr;
    }

    // 初始化：注入上下文 + 生成主目标链 + 子线规则生效
    public void Initialize()
    {
        m_Ctx = m_MissionMgr.m_Ctx;
        m_MissionData = m_MissionMgr.m_ActiveMainMissionData;
        m_MainChain.Clear();
        m_SideTasks.Clear();
        m_ProgressTasks.Clear();

        BuildChunkCrystalSeederRuntimeData();
    }

    public List<ObjectiveRuntime> GetMainChain() { return m_MainChain; }
    public List<ObjectiveRuntime> GetProgressTasks() { return m_ProgressTasks; }
    public List<ObjectiveRuntime> GetSideTasks() { return m_SideTasks; }
    public List<ObjectiveData> GetMainObjectives() { return m_MissionData.m_MainObjectives; }
    public DataAssetTask GetMissionData() { return m_MissionData; }
    public MissionRuntimeContext GetContext() { return m_Ctx; }
    

    //-----------------------------------
    // 开始运行：初始化主线所有目标 + 进入第一个；子线进入 Running
    //-----------------------------------
    public void StartMission()
    {
        m_MissionStartTime = Time.time;
        m_Phase = MissionPhase.Running;
        if (m_MainChain.Count > 0)
        {
            for (int i = 0; i < m_MainChain.Count; i++)
                m_MainChain[i].Initialize();
            GameMain.Instance.StartDelayedTimeCall(1.0f, ()=> { StartMainObjective(m_MainChain[0]); });
            
            //MissionEventBus.RaiseObjectiveStarted(m_MainChain[0]);
        }
        else
        {
            Debug.LogWarning($"[Mission] {m_MissionData?.AssetGuid} 没有任何主目标，直接判定完成。");
            CompleteMission();
        }
    }

    public void Tick(float dt)
    {
        if (m_Phase != MissionPhase.Running) return;

        //列车击败失败优先
        if (LevelUnitManager.Instance.GetHoverTrain().GetBasicSystem().IsDowned())
        {
            LevelMissionManager.Instance.FailMainObjective();
            return;
        }
        // —— 主线推进（失败优先） —— 
        if (m_MainChain.Count > 0 && m_MainIndex < m_MainChain.Count)
        {
            ObjectiveRuntime cur = m_MainChain[m_MainIndex];
            cur.Tick(dt);

            if (cur.GetStatus() == ObjectiveRuntime.ObjectiveState.Failed)
            {
                HideAllObjectiveWaypoints(cur);
                //等对话播完再判失败
                if (cur.IsWaitingConversationEnd())
                {
                    return;
                }
                FailMission();
                MissionEventBus.RaiseObjectiveFailed(cur); // 广播失败
                return;
            }

            if (cur.GetStatus() == ObjectiveRuntime.ObjectiveState.Completed)
            {
                HideAllObjectiveWaypoints(cur);
                //等对话播完再推进下一目标/结束任务
                if (cur.IsWaitingConversationEnd())
                {
                    return;
                }
                cur.Cleanup();
                m_MainIndex++;
                if (m_MainIndex >= m_MainChain.Count)
                {
                    CompleteMission();
                    MissionEventBus.RaiseObjectiveCompleted(cur); // 广播完成
                }
                else
                {
                    StartMainObjective(m_MainChain[m_MainIndex]);
                    //.StartObjective();
                    //MissionEventBus.RaiseObjectiveStarted(m_MainChain[m_MainIndex]); // 开始新的目标
                    //UpdateIndicator();
                }
            }
        }
        // —— 阶段推进（完成/过期/失败） —— 
        foreach (ObjectiveRuntime obj in m_ProgressTasks)
        {
            if (obj.GetStatus() != ObjectiveRuntime.ObjectiveState.Running)
                continue;
            obj.Tick(dt);
            if (obj.GetStatus() == ObjectiveRuntime.ObjectiveState.Failed)
            {
                HideAllObjectiveWaypoints(obj);

                MissionEventBus.RaiseObjectiveFailed(obj); // 广播失败
                m_Ctx.m_PushUIHint?.Invoke("子任务失败");
                continue;
            }
            if (obj.GetStatus() == ObjectiveRuntime.ObjectiveState.Completed)
            {
                HideAllObjectiveWaypoints(obj);

                MissionEventBus.RaiseObjectiveCompleted(obj); // 广播完成
                m_Ctx.m_PushUIHint?.Invoke("子任务完成");
                continue;
            }
        }
        // —— 子线推进（完成/过期/失败） —— 
        foreach (ObjectiveRuntime obj in m_SideTasks)
        {
            if (obj.GetStatus() != ObjectiveRuntime.ObjectiveState.Running)
                continue;
            obj.Tick(dt);
            if (obj.GetStatus() == ObjectiveRuntime.ObjectiveState.Failed)
            {
                HideAllObjectiveWaypoints(obj);

                MissionEventBus.RaiseObjectiveFailed(obj); // 广播失败
                m_Ctx.m_PushUIHint?.Invoke("子任务失败");
                continue;
            }
            if (obj.GetStatus() == ObjectiveRuntime.ObjectiveState.Completed)
            {
                HideAllObjectiveWaypoints(obj);

                MissionEventBus.RaiseObjectiveCompleted(obj); // 广播完成
                m_Ctx.m_PushUIHint?.Invoke("子任务完成");
                continue;
            }
        }

        RefreshMainRoadEndWaypoint();
    }
    public void MainObjectiveStarterTriggerEnter(ObjectiveRuntime obj)
    {
        HideObjectiveStarterWaypoint(obj);
        ShowObjectiveFinisherWaypoints(obj);

        ObjectiveStarterBase starter = obj.GetObjectiveStarter();
        starter.OnStarterTriggerEnter();

        obj.OnTriggerEnter();
        m_Ctx.m_PushUIHint?.Invoke("开始主任务");

        List<ObjectiveFinisherBase> finishers = obj.GetFinishers();
        for (int i = 0; i < finishers.Count; ++i)
        {
            finishers[i].OnStarterTriggerEnter();
        }
         obj.OnStarterTriggeredByTrain();
    }
    public void ProgSideObjectiveStarterTriggerEnter(ObjectiveRuntime obj)
    {
        if (obj == null)
        {
            return;
        }

        if (obj.GetObjectiveKind() == ChunkPointKind.ProgressObjective)
        {
            ProgressObjectiveStarterTriggerEnter(obj);
            return;
        }

        HideObjectiveStarterWaypoint(obj);
        ShowObjectiveFinisherWaypoints(obj);

        obj.StartObjective();
        obj.OnTriggerEnter();
        MissionEventBus.RaiseObjectiveStarted(obj);
        m_Ctx.m_PushUIHint?.Invoke("开始子/阶段任务");

        ObjectiveStarterBase starter = obj.GetObjectiveStarter();
        starter.OnStarterTriggerEnter();

        List<ObjectiveFinisherBase> finishers = obj.GetFinishers();
        for (int i = 0; i < finishers.Count; ++i)
        {
            finishers[i].OnStarterTriggerEnter();
        }

        obj.OnStarterTriggeredByTrain();
    }
    
    public void StartMainObjective(ObjectiveRuntime obj)
    {
        obj.StartObjective();
        //ShowObjectiveStarterWaypoint(obj);
        MissionEventBus.RaiseObjectiveStarted(obj);
        m_Ctx.m_PushUIHint?.Invoke("主任务开始");
    }
    /*
    public void StartObjective(ObjectiveRuntime obj)
    {
        obj.StartObjective();
        MissionEventBus.RaiseObjectiveStarted(obj);
        m_Ctx.m_PushUIHint?.Invoke("开始子/阶段任务");

        ObjectiveStarterBase starter = obj.GetObjectiveStarter();
        starter.OnStarterTriggerEnter();

        List<ObjectiveFinisherBase> finishers = obj.GetFinishers();
        for (int i = 0; i < finishers.Count; ++i)
        {
            finishers[i].OnStarterTriggerEnter();
        }

    }
    */
    //-----------------------------------
    // 任务完成/失败
    //-----------------------------------
    private void CompleteMission()
    {
        m_Phase = MissionPhase.Completed;
        HideCurrentMainRoadFallback();
        ClearAllObjectiveWaypoints();

        m_Ctx?.m_PushUIHint?.Invoke("任务完成");
        m_Ctx?.m_TrackStat?.Invoke($"MissionComplete:{m_MissionData?.AssetGuid}");
    }
    private void FailMission()
    {
        m_Phase = MissionPhase.Failed;

        HideCurrentMainRoadFallback();

        ClearAllObjectiveWaypoints();

        m_Ctx?.m_PushUIHint?.Invoke("任务失败");
        m_Ctx?.m_TrackStat?.Invoke($"MissionFail:{m_MissionData?.AssetGuid}");
    }

    public MissionPhase GetPhase() => m_Phase;

    public List<ObjectiveRuntime> GetMain() => m_MainChain;
    public List<ObjectiveRuntime> GetSide() => m_SideTasks;
    public List<ObjectiveRuntime> GetProgress() => m_ProgressTasks;
    
    public void SetupFromPlanPoints(MissionChunkPlanner missionChunkPlanner)
    {
        // —— 主线构建（修正了原 MainMissionRuntime 的循环） ——
        List<ChunkPlanerResultData> ChunkResults = missionChunkPlanner.GetGeneratedPathInfo();
        for (int i = 0; i < ChunkResults.Count; i++)
        {
            ChunkPlanerResultData chunkResult = ChunkResults[i];
            for (int j = 0; j < chunkResult.m_SelectedChunkPointData.Count; j++)
            {
                ChunkPointDataPlanResult pointResult = chunkResult.m_SelectedChunkPointData[j];

                if (pointResult.m_ChunkPointData.m_PointKind == ChunkPointKind.MainObjective)
                {
                    ObjectiveRuntimeCreationContext ctx = new ObjectiveRuntimeCreationContext
                    {
                        m_MissionMgr = m_MissionMgr,
                        m_MainSide = ObjectiveMainSide.Main
                    };
                    ObjectiveRuntime obj = pointResult.m_ObjectiveData.CreateObjectiveInstance(ctx);
                    obj.Initialize();
                    obj.SetObjectiveKind(ChunkPointKind.MainObjective);
                    obj.SetupChunkPointDataPlanResult(pointResult);
                    pointResult.m_ObjectiveRuntime = obj;
                    m_MainChain.Add(obj);
                    MissionEventBus.RaiseObjectiveCreated(obj);
                }
                else if (pointResult.m_ChunkPointData.m_PointKind == ChunkPointKind.ProgressObjective)
                {
                    ObjectiveRuntimeCreationContext ctx = new ObjectiveRuntimeCreationContext
                    {
                        m_MissionMgr = m_MissionMgr,
                        m_MainSide = ObjectiveMainSide.Progress
                    };
                    ObjectiveRuntime obj = pointResult.m_ObjectiveData.CreateObjectiveInstance(ctx);
                    obj.Initialize();
                    obj.SetObjectiveKind(ChunkPointKind.ProgressObjective);
                    obj.SetupChunkPointDataPlanResult(pointResult);
                    pointResult.m_ObjectiveRuntime = obj;
                    m_ProgressTasks.Add(obj);
                    MissionEventBus.RaiseObjectiveCreated(obj);
                }
                else if (pointResult.m_ChunkPointData.m_PointKind == ChunkPointKind.SideObjective)
                {
                    ObjectiveRuntimeCreationContext ctx = new ObjectiveRuntimeCreationContext
                    {
                        m_MissionMgr = m_MissionMgr,
                        m_MainSide = ObjectiveMainSide.Side
                    };
                    ObjectiveRuntime obj = pointResult.m_ObjectiveData.CreateObjectiveInstance(ctx);
                    obj.Initialize();
                    obj.SetObjectiveKind(ChunkPointKind.SideObjective);
                    obj.SetupChunkPointDataPlanResult(pointResult);
                    pointResult.m_ObjectiveRuntime = obj;
                    m_SideTasks.Add(obj);
                    MissionEventBus.RaiseObjectiveCreated(obj);
                }
            }
        }

        if (m_MainChain.Count > 0)
        {
            m_MainChain[m_MainChain.Count - 1].m_LastMain = true;
        }

    }
    //-----------------------------------
    // 捷径：无参完成/失败当前主目标
    // - 只做“设置状态”，后续推进仍由 Tick 里既有逻辑负责
    //-----------------------------------
    public void FailCurrentMainObjective()
    {
        if (m_MainChain == null || m_MainChain.Count == 0) return;
        if (m_MainIndex < 0 || m_MainIndex >= m_MainChain.Count) return;

        ObjectiveRuntime cur = m_MainChain[m_MainIndex];
        if (cur == null) return;

        cur.ForceFail();
    }

    public void CompleteCurrentMainObjective()
    {
        if (m_MainChain == null || m_MainChain.Count == 0) return;
        if (m_MainIndex < 0 || m_MainIndex >= m_MainChain.Count) return;

        ObjectiveRuntime cur = m_MainChain[m_MainIndex];
        if (cur == null) return;

        cur.ForceComplete();
    }


    //-----------------------------------
    // 路点实例获取：你自己实现
    //-----------------------------------
    public EntityIndicator AcquireObjectiveWaypoint(
        ObjectiveRuntime obj,
        Vector3 pos,
        Quaternion rot,
        Transform parent)
    {
        // TODO:
        // 这里你自己补：
        // 1. 根据 obj.GetObjectiveKind() 选择 Main / Progress / Side 的 prefab
        // 2. 生成或从对象池 取出 EntityIndicator
        // 3. 设置位置/旋转/父节点
        // 4. return 对应 EntityIndicator
        GameObject prefab = PrefabManager.Instance.GetPrefab(PrefabGroup.Common, "TaskWaypointMain");
        if (obj.GetObjectiveKind() == ChunkPointKind.MainObjective)
        {
            prefab = PrefabManager.Instance.GetPrefab(PrefabGroup.Common, "TaskWaypointMain");
        }
        else if (obj.GetObjectiveKind() == ChunkPointKind.ProgressObjective)
        {
            prefab = PrefabManager.Instance.GetPrefab(PrefabGroup.Common, "TaskWaypointProg");
        }
        else if (obj.GetObjectiveKind() == ChunkPointKind.SideObjective)
        {
            prefab = PrefabManager.Instance.GetPrefab(PrefabGroup.Common, "TaskWaypointSide");
        }
        GameObject Indicator = GameObject.Instantiate(prefab, parent.position, Quaternion.identity, parent);
        return Indicator.GetComponent<EntityIndicator>();
    }
    private void HideObjectiveStarterWaypoint(ObjectiveRuntime obj)
    {
        if (obj == null)
            return;

        ObjectiveStarterBase starter = obj.GetObjectiveStarter();
        if (starter == null)
            return;

        starter.HideWaypoint();
    }

    private void ShowObjectiveFinisherWaypoints(ObjectiveRuntime obj)
    {
        if (obj == null)
            return;

        List<ObjectiveFinisherBase> finishers = obj.GetFinishers();
        if (finishers == null)
            return;

        for (int i = 0; i < finishers.Count; ++i)
        {
            if (finishers[i] == null)
                continue;

            if (!finishers[i].ShouldShowWaypoint())
                continue;

            finishers[i].ShowWaypoint();
            break;
        }
    }

    private void HideObjectiveFinisherWaypoints(ObjectiveRuntime obj)
    {
        if (obj == null)
            return;

        List<ObjectiveFinisherBase> finishers = obj.GetFinishers();
        if (finishers == null)
            return;

        for (int i = 0; i < finishers.Count; ++i)
        {
            if (finishers[i] != null)
            {
                finishers[i].HideWaypoint();
            }
        }
    }

    private void HideAllObjectiveWaypoints(ObjectiveRuntime obj)
    {
        HideObjectiveStarterWaypoint(obj);
        HideObjectiveFinisherWaypoints(obj);
    }

    private void ClearAllObjectiveWaypoints()
    {
        for (int i = 0; i < m_MainChain.Count; ++i)
        {
            HideAllObjectiveWaypoints(m_MainChain[i]);
        }

        for (int i = 0; i < m_ProgressTasks.Count; ++i)
        {
            HideAllObjectiveWaypoints(m_ProgressTasks[i]);
        }

        for (int i = 0; i < m_SideTasks.Count; ++i)
        {
            HideAllObjectiveWaypoints(m_SideTasks[i]);
        }
    }
    public void StartProgressObjectiveOnChunkLoaded(ObjectiveRuntime obj)
    {
        if (obj == null)
        {
            return;
        }

        if (obj.GetObjectiveKind() != ChunkPointKind.ProgressObjective)
        {
            return;
        }

        if (obj.IsFinished())
        {
            return;
        }

        bool startedNow = obj.StartObjectiveIfNeeded();

        // Progress 的玩法逻辑在 chunk 加载绑定完成后立刻激活
        obj.ActivateObjectiveLogicAfterStart();

        if (startedNow)
        {
            MissionEventBus.RaiseObjectiveStarted(obj);

            // 这里我建议不要弹“开始子/阶段任务”
            // 因为 chunk 预加载时弹提示很吵，也容易时机不对
            // m_Ctx.m_PushUIHint?.Invoke("阶段任务开始");
        }
    }
    public void ProgressObjectiveStarterTriggerEnter(ObjectiveRuntime obj)
    {
        if (obj == null)
        {
            return;
        }

        if (obj.GetObjectiveKind() != ChunkPointKind.ProgressObjective)
        {
            return;
        }

        // 理论上 Progress 应该已经在 chunk load 时 start 了，
        // 这里做个保险
        if (obj.GetStatus() != ObjectiveRuntime.ObjectiveState.Running)
        {
            return;
        }

        if (!obj.TriggerEnterOnlyOnce())
        {
            return;
        }

        m_Ctx.m_PushUIHint?.Invoke("触发阶段任务");
    }

    private bool HasRemainingMainObjective()
    {
        return m_MainIndex >= 0 && m_MainIndex < m_MainChain.Count;
    }

    private bool ChunkHasUnfinishedMainObjective(MapChunk chunk)
    {
        if (chunk == null)
        {
            return false;
        }

        for (int i = 0; i < m_MainChain.Count; ++i)
        {
            ObjectiveRuntime obj = m_MainChain[i];
            if (obj == null)
            {
                continue;
            }

            if (obj.GetOwnerChunk() != chunk)
            {
                continue;
            }

            if (!obj.IsFinished())
            {
                return true;
            }
        }

        return false;
    }

    private void HideCurrentMainRoadFallback()
    {
        if (m_CurrentMainRoadFallbackChunk != null)
        {
            m_CurrentMainRoadFallbackChunk.SetMainRoadEndWaypointVisible(false);
            m_CurrentMainRoadFallbackChunk = null;
        }
    }

    private void RefreshMainRoadEndWaypoint()
    {
        HideCurrentMainRoadFallback();

        if (m_Phase != MissionPhase.Running)
        {
            return;
        }

        if (!HasRemainingMainObjective())
        {
            return;
        }

        if (LevelChunkManager.Instance == null || LevelUnitManager.Instance == null)
        {
            return;
        }

        UnitCore train = LevelUnitManager.Instance.GetHoverTrain();
        if (train == null)
        {
            return;
        }
        MapChunk currentChunk = LevelChunkManager.Instance.GetCurChunk();

        if (currentChunk == null)
        {
            return;
        }

        // 当前 chunk 里只要还有未完成主目标，就不显示路线兜底
        if (ChunkHasUnfinishedMainObjective(currentChunk))
        {
            return;
        }

        currentChunk.SetMainRoadEndWaypointVisible(true);
        m_CurrentMainRoadFallbackChunk = currentChunk;
    }

    public void BuildChunkCrystalSeederRuntimeData()
    {
        m_ChunkCrystalSeederKeepCount.Clear();

        if (m_MissionData == null || m_MissionData.m_ChunkSlots == null)
        {
            return;
        }

        for (int i = 0; i < m_MissionData.m_ChunkSlots.Count; i++)
        {
            DataAssetTask.ChunkSlotConfig slot = m_MissionData.m_ChunkSlots[i];
            if (slot == null)
            {
                m_ChunkCrystalSeederKeepCount[i] = 0;
                continue;
            }

            int min = Mathf.Max(0, slot.m_CrystalSeederKeepCount.m_Min);
            int max = Mathf.Max(min, slot.m_CrystalSeederKeepCount.m_Max);

            int keepCount = UnityEngine.Random.Range(min, max + 1);
            m_ChunkCrystalSeederKeepCount[i] = keepCount;
        }
    }

    public int GetCrystalSeederKeepCountByChunkIndex(int chunkIndex)
    {
        int value;
        if (m_ChunkCrystalSeederKeepCount.TryGetValue(chunkIndex, out value))
        {
            return value;
        }

        return 0;
    }
}
