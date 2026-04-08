using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// 任务管理器(胶水) — 合并版：主线+子线由 MissionRuntime 统一管理
//-----------------------------------
public class LevelMissionManager : MonoBehaviour
{
    public static LevelMissionManager Instance;

    // —— 运行期上下文 ——
    public MissionRuntimeContext m_Ctx;

    // —— 合并后的任务运行体（主线串行 + 子线并行 + 可突变） ——
    private MissionRuntime m_MissionRuntime;

    private float m_LevelStartTime;
    private bool m_Initialized;

    // 当前使用的任务静态数据
    public DataAssetTask m_ActiveMainMissionData;
    public Transform m_Root;

    // 突变任务控制器
    //private MissionMutationController m_MutationCtrl;
    //随机源与默认参数
    public System.Random m_Rng;                // 随机数（可注入种子用于可复现）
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

    protected void Initialize()
    {
        if (m_Initialized) return;

        m_LevelStartTime = Time.time;
        m_Rng = new System.Random(GameConstants.Seed);
        BuildRuntimeContext();
        m_Initialized = true;
    }

    public void LoadMission(DataAssetTask data)
    {
        if (data == null)
        {
            Debug.LogError("[Mission] StartMission failed: MissionData is null.");
            return;
        }
        m_ActiveMainMissionData = data;
        if (!m_Initialized)
            Initialize();
        // 若已有运行体，先停止并清理
        StopMission();
        // 创建并启动运行体
        m_MissionRuntime = new MissionRuntime(this);
        m_MissionRuntime.Initialize();
    }
    //-----------------------------------
    // 显式用指定数据开始
    //-----------------------------------
    public void StartMission(DataAssetTask data)
    {
        m_MissionRuntime.StartMission();                 // 正式开跑:contentReference[oaicite:4]{index=4}
        m_LevelStartTime = Time.time; // 重置关卡时间基准// 构建主线/子线规则:contentReference[oaicite:3]{index=3}
    }
    //-----------------------------------
    // 停止当前任务（清理运行体与突变控制器）
    //-----------------------------------
    public void StopMission()
    {
        if (m_MissionRuntime != null)
        {
            // 清理主线与子线的目标（逐一 Cleanup）
            List<ObjectiveRuntime> mains = m_MissionRuntime.GetMain();
            if (mains != null)
            {
                for (int i = 0; i < mains.Count; i++)
                {
                    if (mains[i] != null) mains[i].Cleanup();
                }
            }
            mains.Clear();
            List<ObjectiveRuntime> sides = m_MissionRuntime.GetSide();
            if (sides != null)
            {
                for (int i = 0; i < sides.Count; i++)
                {
                    if (sides[i] != null) sides[i].Cleanup();
                }
            }
            sides.Clear();
            List<ObjectiveRuntime> progress = m_MissionRuntime.GetProgress();
            if (sides != null)
            {
                for (int i = 0; i < progress.Count; i++)
                {
                    if (progress[i] != null) progress[i].Cleanup();
                }
            }
            progress.Clear();
        }
        m_MissionRuntime = null;
    }
    public void FailMainObjective()
    {
        m_MissionRuntime.FailCurrentMainObjective();

    }
    public void CompleteMainObjective()
    {
        m_MissionRuntime.CompleteCurrentMainObjective();
    }
    /*
    private void TryCreateMutationController()
    {
        if (m_ActiveMainMissionData != null &&
            m_ActiveMainMissionData.m_EnableMutation &&
            m_ActiveMainMissionData.m_MutationFactory != null)
        {
            m_MutationCtrl = new MissionMutationController(m_MissionRuntime, m_Ctx, this);
            m_MutationCtrl.SetObjectiveFactory(m_ActiveMainMissionData.m_MutationFactory);
            m_MutationCtrl.SetRules(m_ActiveMainMissionData.m_MutationRules);
        }
        else
        {
            m_MutationCtrl = null;
        }
    }
    */
    private void Update()
    {
        float dt = Time.deltaTime;

        // 主线(串行) + 子线(并行) 统一驱动
        m_MissionRuntime?.Tick(dt);

        // 突变
        //m_MutationCtrl?.Tick(dt);
    }

    private void BuildRuntimeContext()
    {
        m_Ctx = new MissionRuntimeContext
        (
            // train: ...,
            // mech:  ...,
            // destination: ...,
            getLevelTime: () => Time.time - m_LevelStartTime
        );

        // 回调注入（此处填占位，实际请接你项目系统）
        // m_Ctx.m_GrantReward = GrantRewardInternal;  // 如需发奖请解注并实现
        m_Ctx.m_PushUIHint = PushUIHintInternal;
        m_Ctx.m_PlayVO = PlayVOInternal;
        m_Ctx.m_TriggerCutscene = TriggerCutsceneInternal;
        m_Ctx.m_TrackStat = TrackStatInternal;

        // 失败判定回调（如需全局限时失败，可在这里实现）
        m_Ctx.m_IsTrainDestroyed = IsTrainDestroyedInternal;
        m_Ctx.m_IsEscortAlive = IsEscortAliveInternal;
        m_Ctx.m_HasTimerExpired = HasTimerExpiredInternal;
        m_Ctx.m_GetCivilianDeaths = GetCivilianDeathsInternal;

        // 默认限时
        m_Ctx.m_DefaultTimeLimit = 60f;
    }

    private void PushUIHintInternal(string hint)
    {
        // TODO: 对接任务UI系统（顶部提示/目标列表/小地图标记）
        //Debug.Log($"[MissionUI] {hint}");
    }

    private void PlayVOInternal(string voId)
    {
        // TODO: 对接语音/旁白系统
        if (!string.IsNullOrEmpty(voId))
            Debug.Log($"[VO] play {voId}");
    }

    private void TriggerCutsceneInternal(string cutsceneId)
    {
        // TODO: 对接过场系统
        if (!string.IsNullOrEmpty(cutsceneId))
            Debug.Log($"[Cutscene] {cutsceneId}");
    }

    private void TrackStatInternal(string key)
    {
        // TODO: 对接统计/埋点系统
        if (!string.IsNullOrEmpty(key))
            Debug.Log($"[Stat] {key}");
    }

    private bool IsTrainDestroyedInternal()
    {
        // TODO: 接列车生命系统
        return false;
    }

    private bool IsEscortAliveInternal()
    {
        // TODO: 接护送目标生命系统（或由场景触发器注入）
        return true;
    }

    private bool HasTimerExpiredInternal()
    {
        // TODO: 如果主任务采用“全局限时失败”，在这里返回 true
        return false;
    }

    private int GetCivilianDeathsInternal()
    {
        // TODO: 对接平民死亡统计
        return 0;
    }

    public MissionRuntime GetCurMissionRuntime()
    {
        return m_MissionRuntime;
    }

    public int RandomRange(int minInclusive, int maxExclusive)
    {
        return m_Rng.Next(minInclusive, maxExclusive);
    }
    public float RandomRange(float min, float max)
    {
        return min + (float)m_Rng.NextDouble() * (max - min);
    }
}