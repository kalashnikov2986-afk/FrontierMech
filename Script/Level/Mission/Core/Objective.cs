using System;
using System.Collections.Generic;
using UnityEngine;

//------------------------------------
// 任务目标静态数据
//------------------------------------
[CreateAssetMenu(menuName = "ScriptableObjects/Level/Mission/ObjectiveData")]
public class ObjectiveData : ScriptableObject
{
    [Header("类型")]
    public ObjectiveType m_ObjectiveType;

    [Header("时间限制（可被 Timered / Survive 用于 UI & 逻辑）")]
    public float m_TimeLimit;

    [Header("字符串类型参数（如：目标名、特殊关键字等）")]
    public List<string> m_ObjectiveTargetNames;

    [Header("数值类型参数（如：数量、等级等）")]
    public List<int> m_IntValues;

    [Header("抽取权重")]
    public int m_Weight = 10;

    [Header("需要生成的 Prefab（Destroy/ProtectItem 等用）")]
    public GameObject m_Prefab;

    [Header("目标出现时生成队伍")]
    public string m_StarterTriggerWaveScheduleID;
    public string m_StarterTriggerWaveTeamGroupID;

    [Header("目标队伍")]
    public string m_ObjectiveTargetWaveTeamGroupID;

    [Header("机甲进入完成区域时生成队伍")]
    public string m_MechTriggerWaveScheduleID;
    public string m_MechTriggerWaveTeamGroupID;

    [Header("本地化 Key（或纯文本）")]
    public string m_DescriptionShortKey;
    public string m_DescriptionCompleteShortKey;
    public string m_DescriptionFailShortKey;

    [Header("是否显示 UI List")]
    public bool m_bShowOnUI = true;

    [Header("Start：目标开始/出现时")]
    public string m_StartConversationKey;          // 用 ConversationAsset 的文件名/asset.name

    [Header("TriggerEnter：机甲进入完成区域时")]
    public string m_TriggerEnterConversationKey;   // 用 ConversationAsset 的文件名/asset.name

    [Header("Finish：目标结束时（成功/失败可分开）")]
    public string m_FinishSuccessConversationKey;  // 可空
    public string m_FinishFailConversationKey;     // 可空
    public ObjectiveRuntime CreateObjectiveInstance(ObjectiveRuntimeCreationContext ctx)
    {
        switch (m_ObjectiveType)
        {
            case ObjectiveType.Reach: return new ObjectiveReach(this, ctx);
            case ObjectiveType.Eliminate: return new ObjectiveEliminate(this, ctx);
            case ObjectiveType.Activate: return new ObjectiveActivate(this, ctx);
            case ObjectiveType.Search: return new ObjectiveSearch(this, ctx);
            case ObjectiveType.Protect: return new ObjectiveProtect(this, ctx);
            case ObjectiveType.Collect: return new ObjectiveCollect(this, ctx);
            case ObjectiveType.Survive: return new ObjectiveSurvive(this, ctx);
            case ObjectiveType.DestroyItem: return new ObjectiveDestroyItem(this, ctx);
            case ObjectiveType.ProtectItem: return new ObjectiveProtectItem(this, ctx);
            case ObjectiveType.TrainArrival: return new ObjectiveTrainArrival(this, ctx);
            case ObjectiveType.ResumeTrain: return new ObjectiveResumeTrain(this, ctx);
            default:
                throw new NotImplementedException($"未实现的目标类型: {m_ObjectiveType}");
        }
    }
}

public class ObjectiveRuntimeCreationContext
{
    public ObjectiveMainSide m_MainSide;
    public LevelMissionManager m_MissionMgr;
}

//------------------------------------
// 目标运行时上下文（如果你后面要加奖励等）
//------------------------------------
public class ObjectiveRuntimeContext
{
    [Header("目标类型")]
    public ObjectiveMainSide m_ObjectiveMainSide;

    [Header("目标静态数据")]
    public ObjectiveData m_ObjectiveData;

    [Header("任务运行时上下文")]
    public MissionRuntimeContext m_MissionCtx;

    public LevelMissionManager m_MissionMgr;

    [Header("任务完成等级 奖励（可选）")]
    public string m_RewardID_None;
    public string m_RewardID_C;
    public string m_RewardID_B;
    public string m_RewardID_A;
    public string m_RewardID_S;
}

//------------------------------------
// UI 快照数据结构
//------------------------------------
public struct ObjectiveUISnapshot
{
    public string title;        // 任务名称（key 或 plain）
    public string desc;         // finisher 描述拼接（你要的）
    public string category;     // 可选

    // 主进度（⚠你字段名叫 hasTimer，但实际用于“主进度条是否显示”）
    public bool hasTimer;
    public float curTime;
    public float maxTime;

    public ObjectiveRuntime.ObjectiveState state;

    // 多个 finisher 的计时信息（你要显示每个 finisher 的计时）
    public List<FinisherTimerSnapshot> finisherTimers;
}

public struct FinisherTimerSnapshot
{
    public ObjectiveFinisherBase.ObjectiveFinisherType type;
    public string label;      // UI 显示名（可本地化 key 或 plain）
    public float cur;
    public float max;
    public bool inverse;      // true = 倒计时（显示剩余），false = 正计时（显示已过）
}

//------------------------------------
// 目标运行时（基类）
//------------------------------------
public abstract class ObjectiveRuntime
{
    public enum ObjectiveState
    {
        NotStarted,
        Running,
        Completed,
        Failed,
        Aborted
    }

    protected ObjectiveData m_Data;
    protected ObjectiveRuntimeCreationContext m_CreateCtx;
    protected MissionRuntimeContext m_Mission;
    protected ObjectiveRuntimeContext m_Ctx;

    protected List<ObjectiveFinisherBase> m_ObjectiveFinishers = new List<ObjectiveFinisherBase>();
    protected ObjectiveStarterBase m_ObjectiveStarter;
    protected ChunkPointDataPlanResult m_ChunkPointDataPlanResult;

    protected float m_StartTime;     // Objective 自己的开始时间（用于 Survive fallback）
    protected ObjectiveState m_Status;

    private ChunkPointKind m_ObjectiveKind;

    //public EntityIndicator m_Indicator;
    public bool m_LastMain;

    // 对话触发保护（只播一次）
    public bool m_PlayedConvStart = false;
    public bool m_PlayedConvTriggerEnter = false;
    public bool m_PlayedConvFinish = false;

    // 等待“结束对话播完”（由外部调度器决定是否要等）
    private bool m_WaitConversationEnd = false;

    // ObjectiveRuntime 内新增字段
    private bool m_PendingFinishPhase = false;
    private bool m_PendingFinishPhaseSuccess = false;
    private float m_PendingFadeOut = 0.5f;
    private float m_PendingFadeIn = 0.5f;

    private bool m_StarterTriggeredByTrain = false;
    private bool m_HasTriggerEntered = false;

    protected MapChunk m_OwnerChunk;
    public ObjectiveRuntime(ObjectiveData data, ObjectiveRuntimeCreationContext createCtx)
    {
        m_Data = data;
        m_CreateCtx = createCtx;
        m_Status = ObjectiveState.NotStarted;
    }

    public ObjectiveData GetObjectiveData() => m_Data;
    public ObjectiveRuntimeContext GetObjectiveContext() => m_Ctx;

    public ChunkPointMarker GetChunkPointMarker()
    {
        if (m_ChunkPointDataPlanResult != null)
            return m_ChunkPointDataPlanResult.m_Marker;
        return null;
    }

    public virtual void Initialize()
    {
        m_Ctx = new ObjectiveRuntimeContext
        {
            m_ObjectiveMainSide = m_CreateCtx.m_MainSide,
            m_ObjectiveData = m_Data,
            m_MissionCtx = m_CreateCtx.m_MissionMgr.m_Ctx,
            m_MissionMgr = m_CreateCtx.m_MissionMgr,
        };
        m_Mission = m_Ctx.m_MissionCtx;

        // 防止复用时残留
        m_WaitConversationEnd = false;
        m_PlayedConvStart = false;
        m_PlayedConvTriggerEnter = false;
        m_PlayedConvFinish = false;

        m_StarterTriggeredByTrain = false;
        m_HasTriggerEntered = false;
    }

    protected void StartTimer() => m_StartTime = Time.time;

    public virtual void SetupStarter(ObjectiveStarterBase starter)
    {
        if (m_ObjectiveStarter != null)
        {
            m_ObjectiveStarter.DestroyWaypoint();
        }

        m_ObjectiveStarter = starter;

        if (m_ObjectiveStarter == null)
        {
            return;
        }

        if (IsFinishedState())
        {
            return;
        }

        if (NeedStarterWaypoint())
        {
            EntityIndicator waypoint = CreateWaypointUnder(m_ObjectiveStarter.transform);
            m_ObjectiveStarter.SetupWaypoint(waypoint);
        }

        RefreshWaypointVisualState();
    }
    public virtual void SetupChunkPointDataPlanResult(ChunkPointDataPlanResult result) => m_ChunkPointDataPlanResult = result;
    public virtual void SetupFinishers(List<ObjectiveFinisherBase> finishers)
    {
        if (m_ObjectiveFinishers != null)
        {
            for (int i = 0; i < m_ObjectiveFinishers.Count; ++i)
            {
                if (m_ObjectiveFinishers[i] != null)
                {
                    m_ObjectiveFinishers[i].DestroyWaypoint();
                }
            }
        }

        m_ObjectiveFinishers = finishers ?? new List<ObjectiveFinisherBase>();

        if (IsFinishedState())
        {
            return;
        }

        ObjectiveFinisherBase waypointFinisher = FindWaypointFinisher(m_ObjectiveFinishers);
        if (waypointFinisher != null)
        {
            EntityIndicator waypoint = CreateWaypointUnder(waypointFinisher.transform);
            waypointFinisher.SetupWaypoint(waypoint);
        }

        RefreshWaypointVisualState();
    }

    public ObjectiveStarterBase GetObjectiveStarter() => m_ObjectiveStarter;
    public List<ObjectiveFinisherBase> GetFinishers() => m_ObjectiveFinishers;

    public ObjectiveState GetStatus() => m_Status;

    protected void SetStatus(ObjectiveState status) => m_Status = status;

    public void SetObjectiveKind(ChunkPointKind kind) => m_ObjectiveKind = kind;
    public ChunkPointKind GetObjectiveKind() => m_ObjectiveKind;
    public void ForceFail()
    {
        DebugForceResolve(false);
    }

    public void ForceComplete()
    {
        DebugForceResolve(true);
    }
    public bool DebugForceResolve(bool success)
    {
#if !UNITY_EDITOR && !DEVELOPMENT_BUILD
        return false;
#else
        // 1) 已经结束了就不重复结算
        if (m_Status == ObjectiveState.Completed || m_Status == ObjectiveState.Failed || m_Status == ObjectiveState.Aborted)
            return false;

        // 2) 如果还没开始，给它启动一下（保证对话/计时/状态合理）
        if (m_Status == ObjectiveState.NotStarted)
        {
            StartObjective(); // 置 Running + StartTimer + Start对话（有的话）
        }

        // 3) 强制结算：按 Tick 的口径来
        if (success)
        {
            SetStatus(ObjectiveState.Completed);

            // Tick 原本成功时会调用 starter.Complete()，否则阻挡器/刷怪可能残留
            if (m_ObjectiveStarter != null)
            {
                m_ObjectiveStarter.Complete();
            }

            OnFinish(ObjectiveFinisherBase.ObjectiveFinisherState.WaitingSuccess);
        }
        else
        {
            SetStatus(ObjectiveState.Failed);
            OnFinish(ObjectiveFinisherBase.ObjectiveFinisherState.Failed);
        }

        // 4) 可选：立刻刷新一次 UI
        NotifyUIUpdate();

        return true;
#endif
    }
    //-----------------------------------
    // 外部可查询：是否在等待“结束对话播完”
    // （注意：你需要确保 LevelConversationManager.m_OnConversationEnded
    //  真的是“整段对话结束”才触发，而不是每行触发）
    //-----------------------------------
    public bool IsWaitingConversationEnd()
    {
        return m_WaitConversationEnd;
    }

    //-----------------------------------
    // Start：目标开始（这里把状态置 Running）
    //-----------------------------------
    public virtual void StartObjective()
    {
        if (m_Status != ObjectiveState.NotStarted)
            return;
        SetStatus(ObjectiveState.Running);
        StartTimer();
        for (int i = 0; i < m_ObjectiveFinishers.Count; ++i)
        {
            m_ObjectiveFinishers[i].OnMainStart();
        }

        RefreshWaypointVisualState();

        if (m_PlayedConvStart) return;
        m_PlayedConvStart = true;

        if (m_Data == null) return;
        if (LevelConversationManager.Instance == null) return;

        string key = m_Data.m_StartConversationKey;
        if (string.IsNullOrEmpty(key)) return;

        GameMain.Instance.StartDelayedTimeCall(GameConstants.m_ConversationObjectiveStartDelay, () =>
        {
            if (LevelConversationManager.Instance == null) return;
            LevelConversationManager.Instance.StartConversationByKey(key);
        });
    }

    //-----------------------------------
    // TriggerEnter：机甲进入完成区域
    //-----------------------------------
    public virtual void OnTriggerEnter()
    {
        if (m_PlayedConvTriggerEnter) return;
        m_PlayedConvTriggerEnter = true;

        if (m_Data == null) return;
        if (LevelConversationManager.Instance == null) return;
        OnStarterTriggeredByTrain();
        string key = m_Data.m_TriggerEnterConversationKey;
        if (string.IsNullOrEmpty(key)) return;
        Debug.Log($"OnTriggerEnter");
        GameMain.Instance.StartDelayedTimeCall(GameConstants.m_ConversationObjectiveTriggerDelay, () =>
        {
            if (LevelConversationManager.Instance == null) return;
            LevelConversationManager.Instance.StartConversationByKey(key);
        });
    }

    //-----------------------------------
    // 对话结束回调（内部）
    //-----------------------------------
    private void OnConversationEnded_Internal()
    {
        if (LevelConversationManager.Instance != null)
        {
            LevelConversationManager.Instance.m_OnConversationEnded -= OnConversationEnded_Internal;
        }
        m_WaitConversationEnd = false;

        // ✅对白结束后再真正触发胜败阶段切换/面板
        if (m_PendingFinishPhase)
        {
            m_PendingFinishPhase = false;
            if (LevelCombatLevelManager.Instance != null)
            {
                LevelCombatLevelManager.Instance.m_LevelCombatPhaseSwitcher
                    .RequestFinishPhase(m_PendingFinishPhaseSuccess, m_PendingFadeOut, m_PendingFadeIn);
            }
        }
    }

    //-----------------------------------
    // Tick
    //-----------------------------------
    public virtual void Tick(float dt)
    {
        if (m_Status != ObjectiveState.Running)
            return;

        if (m_ObjectiveStarter == null || m_ObjectiveFinishers == null || m_ObjectiveFinishers.Count == 0)
            return;

        bool anyFailed = false;
        bool allSuccess = true;

        for (int i = 0; i < m_ObjectiveFinishers.Count; ++i)
        {
            CheckFinisher(m_ObjectiveFinishers[i], ref anyFailed, ref allSuccess);
        }

        if (anyFailed)
        {
            SetStatus(ObjectiveState.Failed);
            OnFinish(ObjectiveFinisherBase.ObjectiveFinisherState.Failed);
        }
        else if (allSuccess)
        {
            SetStatus(ObjectiveState.Completed);
            m_ObjectiveStarter.Complete();
            OnFinish(ObjectiveFinisherBase.ObjectiveFinisherState.WaitingSuccess);
        }

        OnTick();
    }

    protected virtual void OnTick()
    {
        // 子类按需 NotifyUIUpdate()
    }

    public virtual void Cleanup()
    {
        // 防止泄漏
        if (LevelConversationManager.Instance != null)
        {
            LevelConversationManager.Instance.m_OnConversationEnded -= OnConversationEnded_Internal;
        }
        m_WaitConversationEnd = false;
        DestroyAllWaypoints();
    }

    //-----------------------------------
    // 通用检查函数
    //-----------------------------------
    protected void CheckFinisher(ObjectiveFinisherBase finisher, ref bool anyFailed, ref bool allSuccess)
    {
        if (finisher == null) return;

        ObjectiveFinisherBase.ObjectiveFinisherState st = finisher.GetStatus();

        if (st == ObjectiveFinisherBase.ObjectiveFinisherState.Failed)
        {
            anyFailed = true;
        }
        else if (st != ObjectiveFinisherBase.ObjectiveFinisherState.WaitingSuccess)
        {
            allSuccess = false;
        }
    }

    //-----------------------------------
    // Finish：只安排一次结束对话，并且只有“真正开始成功”才进入等待态
    //-----------------------------------
    public virtual void OnFinish(ObjectiveFinisherBase.ObjectiveFinisherState st)
    {
        // 1) finisher/starter finished（你的原逻辑）
        if (m_ObjectiveFinishers != null)
        {
            for (int i = 0; i < m_ObjectiveFinishers.Count; ++i)
            {
                if (m_ObjectiveFinishers[i] != null)
                    m_ObjectiveFinishers[i].OnFinished(st);
            }
        }

        if (m_ObjectiveStarter != null)
            m_ObjectiveStarter.OnFinished(st);

        DestroyAllWaypoints();

        // 2) 结束对话（关键修正）
        if (!m_PlayedConvFinish && m_Data != null)
        {
            string key = null;
            float delay = 0f;

            if (st == ObjectiveFinisherBase.ObjectiveFinisherState.WaitingSuccess)
            {
                key = m_Data.m_FinishSuccessConversationKey;
                delay = GameConstants.m_ConversationObjectiveFinishSuccessDelay;
            }            else if (st == ObjectiveFinisherBase.ObjectiveFinisherState.Failed)
            {

                key = m_Data.m_FinishFailConversationKey;
                delay = GameConstants.m_ConversationObjectiveFinishFailDelay;
            }

            if (!string.IsNullOrEmpty(key) && LevelConversationManager.Instance != null)
            {
                m_PlayedConvFinish = true;

                // ✅ 只要决定播结束对白：立刻进入等待态
                BeginWaitConversationEnd();

                GameMain.Instance.StartDelayedTimeCall(delay, () =>
                {
                    if (LevelConversationManager.Instance == null)
                    {
                        CancelWaitConversationEnd();
                        return;
                    }

                    bool started = LevelConversationManager.Instance.StartConversationByKey(key);

                    // ✅ 如果没播起来，不能一直等
                    if (!started)
                    {
                        CancelWaitConversationEnd();
                    }
                });
            }
        }

        // 3) 主线结束处理（改：若在等对白则延迟）
        if (st == ObjectiveFinisherBase.ObjectiveFinisherState.WaitingSuccess &&
            m_ObjectiveKind == ChunkPointKind.MainObjective && m_LastMain)
        {
            RequestFinishPhase_OrDelay(true, 0.5f, 0.5f);
        }
        else if (st == ObjectiveFinisherBase.ObjectiveFinisherState.Failed &&
                 m_ObjectiveKind == ChunkPointKind.MainObjective)
        {
            RequestFinishPhase_OrDelay(false, 0.5f, 0.5f);
        }
    }

    //-----------------------------------
    protected void NotifyUIUpdate()
    {
        MissionEventBus.RaiseObjectiveUpdate(this);
    }

    //-----------------------------------
    // UI Snapshot（统一入口）
    //-----------------------------------
    public virtual ObjectiveUISnapshot BuildUISnapshot()
    {
        ObjectiveUISnapshot snap = new ObjectiveUISnapshot
        {
            title = m_Data != null ? m_Data.m_DescriptionShortKey : string.Empty,
            state = m_Status,
            category = string.Empty,
            desc = string.Empty,
            hasTimer = false,
            curTime = 0f,
            maxTime = 0f,
            finisherTimers = null
        };

        // 1) 描述：列出所有 finisher（你要“，”分割）
        snap.desc = BuildFinisherDesc_All();

        // 2) 各个 Finisher 的计时（你要“显示各个 finisher 的计时时间”）
        BuildFinisherTimers(ref snap);

        // 3) 主进度（给进度条用）：Timered > Count > Survive fallback
        BuildMainProgress(ref snap);

        return snap;
    }

    //-----------------------------------
    // 1) 描述：把所有 finisher 拼成 "激活装置，限时，保持存活"
    //-----------------------------------
    protected virtual string BuildFinisherDesc_All()
    {
        if (m_ObjectiveFinishers == null || m_ObjectiveFinishers.Count == 0)
            return string.Empty;

        List<string> parts = new List<string>(8);

        for (int i = 0; i < m_ObjectiveFinishers.Count; i++)
        {
            ObjectiveFinisherBase f = m_ObjectiveFinishers[i];
            if (f == null) continue;

            switch (f.GetFinisherType())
            {
                case ObjectiveFinisherBase.ObjectiveFinisherType.Activate: parts.Add("激活装置"); break;
                case ObjectiveFinisherBase.ObjectiveFinisherType.Collect: parts.Add("提交物品"); break;
                case ObjectiveFinisherBase.ObjectiveFinisherType.Eliminate: parts.Add("歼灭敌人"); break;
                case ObjectiveFinisherBase.ObjectiveFinisherType.DestroyItem: parts.Add("摧毁目标"); break;
                case ObjectiveFinisherBase.ObjectiveFinisherType.Reach: parts.Add("前往目标点"); break;
                case ObjectiveFinisherBase.ObjectiveFinisherType.Search: parts.Add("搜索区域"); break;
                case ObjectiveFinisherBase.ObjectiveFinisherType.Protect: parts.Add("保护单位"); break;
                case ObjectiveFinisherBase.ObjectiveFinisherType.ProtectItem: parts.Add("保护目标"); break;
                case ObjectiveFinisherBase.ObjectiveFinisherType.Survive: parts.Add("保持存活"); break;
                case ObjectiveFinisherBase.ObjectiveFinisherType.Timered: parts.Add("限时"); break;
                default: parts.Add(f.GetFinisherType().ToString()); break;
            }
        }

        return string.Join("，", parts);
    }

    //-----------------------------------
    // 2) FinisherTimers：输出所有 Timered 的当前计时（可多个）
    //-----------------------------------
    protected virtual void BuildFinisherTimers(ref ObjectiveUISnapshot snap)
    {
        if (m_ObjectiveFinishers == null || m_ObjectiveFinishers.Count == 0)
            return;

        List<ObjectiveFinisherTimered> timers = GetFinishers<ObjectiveFinisherTimered>();
        if (timers == null || timers.Count == 0)
            return;

        if (snap.finisherTimers == null)
            snap.finisherTimers = new List<FinisherTimerSnapshot>(timers.Count);

        float max = (m_Data != null) ? Mathf.Max(0f, m_Data.m_TimeLimit) : 0f;

        for (int i = 0; i < timers.Count; i++)
        {
            ObjectiveFinisherTimered t = timers[i];
            if (t == null) continue;

            bool inverse = IsInverseTimer(t);

            snap.finisherTimers.Add(new FinisherTimerSnapshot
            {
                type = ObjectiveFinisherBase.ObjectiveFinisherType.Timered,
                label = GetTimerLabel(t),
                cur = inverse ? t.GetTimeLeft() : t.GetTimePass(),
                max = max,
                inverse = inverse
            });
        }
    }

    //-----------------------------------
    // 3) 主进度：给 UI 主进度条用（只选一个最重要的）
    //-----------------------------------
    protected virtual void BuildMainProgress(ref ObjectiveUISnapshot snap)
    {
        // 规则：Timered > Count(Activate/Collect 等) > Survive(无Timered且有TimeLimit) > none

        // 3.1 Timered（优先）
        ObjectiveFinisherTimered timer = GetFinisher<ObjectiveFinisherTimered>();
        if (timer != null && m_Data != null && m_Data.m_TimeLimit > 0f)
        {
            BuildTimerMainProgress(ref snap, timer);
            return;
        }

        // 3.2 数量型（以 Activate 为例；你后面可扩展 Collect/Destroy 等）
        if (TryBuildActivateCountProgress(ref snap))
            return;

        // 3.3 Survive fallback（没有 Timered 的 survive，且配置 TimeLimit 才显示）
        ObjectiveFinisherSurvive survive = GetFinisher<ObjectiveFinisherSurvive>();
        if (survive != null && m_Data != null && m_Data.m_TimeLimit > 0f)
        {
            BuildSurviveMainProgress(ref snap);
            return;
        }

        snap.hasTimer = false;
        snap.curTime = 0f;
        snap.maxTime = 0f;
    }

    protected void BuildTimerMainProgress(ref ObjectiveUISnapshot snap, ObjectiveFinisherTimered timer)
    {
        snap.hasTimer = true;
        snap.maxTime = Mathf.Max(0f, m_Data.m_TimeLimit);

        bool inverse = IsInverseTimer(timer);
        snap.curTime = inverse ? timer.GetTimeLeft() : timer.GetTimePass();
    }

    protected bool TryBuildActivateCountProgress(ref ObjectiveUISnapshot snap)
    {
        List<ObjectiveFinisherActivate> activates = GetFinishers<ObjectiveFinisherActivate>();
        if (activates == null || activates.Count == 0)
            return false;

        int done = 0;
        for (int i = 0; i < activates.Count; i++)
        {
            ObjectiveFinisherActivate a = activates[i];
            if (a != null && a.GetStatus() == ObjectiveFinisherBase.ObjectiveFinisherState.WaitingSuccess)
                done++;
        }

        // ⚠字段名 hasTimer 误导：这里实际是“有主进度”
        snap.hasTimer = true;
        snap.curTime = done;
        snap.maxTime = activates.Count;
        return true;
    }

    protected void BuildSurviveMainProgress(ref ObjectiveUISnapshot snap)
    {
        snap.hasTimer = true;
        snap.maxTime = Mathf.Max(0f, m_Data.m_TimeLimit);

        float elapsed = Mathf.Max(0f, Time.time - m_StartTime);
        snap.curTime = Mathf.Clamp(elapsed, 0f, snap.maxTime);
    }

    //-----------------------------------
    // Finisher 查询工具
    //-----------------------------------
    protected T GetFinisher<T>() where T : ObjectiveFinisherBase
    {
        if (m_ObjectiveFinishers == null) return null;

        for (int i = 0; i < m_ObjectiveFinishers.Count; i++)
        {
            T t = m_ObjectiveFinishers[i] as T;
            if (t != null) return t;
        }
        return null;
    }

    protected List<T> GetFinishers<T>() where T : ObjectiveFinisherBase
    {
        List<T> list = new List<T>();
        if (m_ObjectiveFinishers == null) return list;

        for (int i = 0; i < m_ObjectiveFinishers.Count; i++)
        {
            T t = m_ObjectiveFinishers[i] as T;
            if (t != null) list.Add(t);
        }
        return list;
    }

    //-----------------------------------
    // Timer 配置（这里给你一个“最稳”的方式）
    //-----------------------------------
    protected virtual bool IsInverseTimer(ObjectiveFinisherTimered timer)
    {
        // ✅ 推荐：在 ObjectiveFinisherTimered 里加 public bool IsInverse() => m_bInverse;
        return true;
    }

    protected virtual string GetTimerLabel(ObjectiveFinisherTimered timer)
    {
        return "时间";
    }
    private void BeginWaitConversationEnd()
    {
        if (m_WaitConversationEnd) return;
        m_WaitConversationEnd = true;

        if (LevelConversationManager.Instance != null)
        {
            // 先退订再订阅，避免重复挂
            LevelConversationManager.Instance.m_OnConversationEnded -= OnConversationEnded_Internal;
            LevelConversationManager.Instance.m_OnConversationEnded += OnConversationEnded_Internal;
        }
    }

    private void CancelWaitConversationEnd()
    {
        if (LevelConversationManager.Instance != null)
        {
            LevelConversationManager.Instance.m_OnConversationEnded -= OnConversationEnded_Internal;
        }
        m_WaitConversationEnd = false;

        // ✅对白没播起来：直接放行 pending
        if (m_PendingFinishPhase)
        {
            m_PendingFinishPhase = false;
            if (LevelCombatLevelManager.Instance != null)
            {
                LevelCombatLevelManager.Instance.m_LevelCombatPhaseSwitcher
                    .RequestFinishPhase(m_PendingFinishPhaseSuccess, m_PendingFadeOut, m_PendingFadeIn);
            }
        }
    }

    private void RequestFinishPhase_OrDelay(bool success, float fadeOut, float fadeIn)
    {
        // 正在等对白：延迟到对白结束
        if (IsWaitingConversationEnd())
        {
            m_PendingFinishPhase = true;
            m_PendingFinishPhaseSuccess = success;
            m_PendingFadeOut = fadeOut;
            m_PendingFadeIn = fadeIn;
            return;
        }

        // 不在等：立刻执行
        if (LevelCombatLevelManager.Instance != null)
        {
            LevelCombatLevelManager.Instance.m_LevelCombatPhaseSwitcher
                .RequestFinishPhase(success, fadeOut, fadeIn);
        }
    }


    //-----------------------------------
    // Waypoint Helpers
    //-----------------------------------
    private bool IsFinishedState()
    {
        return m_Status == ObjectiveState.Completed
            || m_Status == ObjectiveState.Failed
            || m_Status == ObjectiveState.Aborted;
    }

    private ObjectiveMainSide GetObjectiveMainSide()
    {
        if (m_Ctx != null)
        {
            return m_Ctx.m_ObjectiveMainSide;
        }

        return m_CreateCtx.m_MainSide;
    }

    private bool IsMainObjective()
    {
        return (GetObjectiveMainSide() & ObjectiveMainSide.Main) != 0;
    }

    private bool NeedStarterWaypoint()
    {
        return IsMainObjective() && !m_StarterTriggeredByTrain;
    }

    private bool NeedFinisherWaypoint(ObjectiveFinisherBase finisher)
    {
        if (finisher == null)
        {
            return false;
        }

        ObjectiveFinisherBase.ObjectiveFinisherType type = finisher.GetFinisherType();

        if (type == ObjectiveFinisherBase.ObjectiveFinisherType.Timered)
        {
            return false;
        }

        if (type == ObjectiveFinisherBase.ObjectiveFinisherType.Survive)
        {
            return false;
        }

        if (type == ObjectiveFinisherBase.ObjectiveFinisherType.None)
        {
            return false;
        }

        return true;
    }

    private ObjectiveFinisherBase FindWaypointFinisher(List<ObjectiveFinisherBase> finishers)
    {
        if (finishers == null)
        {
            return null;
        }

        for (int i = 0; i < finishers.Count; ++i)
        {
            ObjectiveFinisherBase finisher = finishers[i];
            if (NeedFinisherWaypoint(finisher))
            {
                return finisher;
            }
        }

        return null;
    }

    private GameObject GetObjectiveWaypointPrefab()
    {
        ObjectiveMainSide mainSide = GetObjectiveMainSide();

        if ((mainSide & ObjectiveMainSide.Main) != 0)
        {
            return PrefabManager.Instance.GetPrefab(PrefabGroup.Common, "TaskWaypointMain");
        }

        if ((mainSide & ObjectiveMainSide.Progress) != 0)
        {
            return PrefabManager.Instance.GetPrefab(PrefabGroup.Common, "TaskWaypointProg");
        }

        if ((mainSide & ObjectiveMainSide.Side) != 0)
        {
            return PrefabManager.Instance.GetPrefab(PrefabGroup.Common, "TaskWaypointSide");
        }

        return null;
    }

    private EntityIndicator CreateWaypointUnder(Transform parent)
    {
        if (parent == null)
        {
            return null;
        }

        GameObject prefab = GetObjectiveWaypointPrefab();
        if (prefab == null)
        {
            return null;
        }

        GameObject waypoint = GameObject.Instantiate(prefab, parent);
        waypoint.transform.localPosition = Vector3.zero;
        waypoint.transform.localRotation = Quaternion.identity;
        waypoint.SetActive(false);
        return waypoint.GetComponent<EntityIndicator>();
    }

    private bool ShouldShowStarterWaypointNow()
    {
        if (!IsMainObjective())
        {
            return false;
        }

        if (m_Status != ObjectiveState.Running)
        {
            return false;
        }

        if (m_StarterTriggeredByTrain)
        {
            return false;
        }

        return true;
    }

    private bool ShouldShowFinisherWaypointNow()
    {
        if (m_Status != ObjectiveState.Running)
        {
            return false;
        }

        if (!m_StarterTriggeredByTrain)
        {
            return false;
        }

        return true;
    }

    private void RefreshWaypointVisualState()
    {
        if (m_ObjectiveStarter != null)
        {
            if (ShouldShowStarterWaypointNow())
            {
                m_ObjectiveStarter.ShowWaypoint();
            }
            else
            {
                m_ObjectiveStarter.HideWaypoint();
            }
        }

        if (m_ObjectiveFinishers != null)
        {
            for (int i = 0; i < m_ObjectiveFinishers.Count; ++i)
            {
                if (m_ObjectiveFinishers[i] != null)
                {
                    m_ObjectiveFinishers[i].HideWaypoint();
                }
            }

            if (ShouldShowFinisherWaypointNow())
            {
                ObjectiveFinisherBase finisher = FindWaypointFinisher(m_ObjectiveFinishers);
                if (finisher != null)
                {
                    finisher.ShowWaypoint();
                }
            }
        }
    }

    public void OnStarterTriggeredByTrain()
    {
        m_StarterTriggeredByTrain = true;

        if (m_ObjectiveStarter != null)
        {
            m_ObjectiveStarter.DestroyWaypoint();
        }

        RefreshWaypointVisualState();
    }

    public void DestroyAllWaypoints()
    {
        if (m_ObjectiveStarter != null)
        {
            m_ObjectiveStarter.DestroyWaypoint();
        }

        if (m_ObjectiveFinishers != null)
        {
            for (int i = 0; i < m_ObjectiveFinishers.Count; ++i)
            {
                if (m_ObjectiveFinishers[i] != null)
                {
                    m_ObjectiveFinishers[i].DestroyWaypoint();
                }
            }
        }
    }
    public bool HasTriggerEntered()
    {
        return m_HasTriggerEntered;
    }

    public bool IsFinished()
    {
        return m_Status == ObjectiveState.Completed
            || m_Status == ObjectiveState.Failed
            || m_Status == ObjectiveState.Aborted;
    }

    public bool StartObjectiveIfNeeded()
    {
        if (m_Status != ObjectiveState.NotStarted)
        {
            return false;
        }

        StartObjective();
        return true;
    }

    // 只做“玩法激活”——不播 Trigger 对话
    public void ActivateObjectiveLogicAfterStart()
    {
        if (m_ObjectiveStarter != null)
        {
            m_ObjectiveStarter.OnStarterTriggerEnter();
        }

        if (m_ObjectiveFinishers != null)
        {
            for (int i = 0; i < m_ObjectiveFinishers.Count; ++i)
            {
                if (m_ObjectiveFinishers[i] != null)
                {
                    m_ObjectiveFinishers[i].OnStarterTriggerEnter();
                }
            }
        }

        // 这里虽然名字叫 TriggeredByTrain，
        // 但对 Progress 来说表示“已经进入可完成阶段，切到 finisher waypoint”
        //OnStarterTriggeredByTrain();
    }

    // 只做 TriggerEnter，对话只播一次
    public bool TriggerEnterOnlyOnce()
    {
        if (m_HasTriggerEntered)
        {
            return false;
        }

        m_HasTriggerEntered = true;
        OnTriggerEnter();
        return true;
    }
    public void SetOwnerChunk(MapChunk ownerChunk)
    {
        m_OwnerChunk = ownerChunk;
    }

    public MapChunk GetOwnerChunk()
    {
        return m_OwnerChunk;
    }

}
