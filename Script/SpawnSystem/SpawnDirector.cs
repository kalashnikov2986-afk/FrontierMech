using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

//-----------------------------------
// SpawnDirector
// - 核心职责：
//   1. Wanderers：底噪补人口
//   2. Mob：独立 timer
//   3. Specials：N 个独立 slot timer
//   4. 在 threat 内部选意图（Front / Ambush / Flank）
//   5. 调用 SpawnPointManager 做 AAS-like 局部点选
//-----------------------------------
public class SpawnDirector : MonoBehaviour
{
    public static SpawnDirector Instance { get; private set; }

    [Header("Default Spawn Data")]
    [SerializeField] private DataAssetTeamGroup m_DefaultTeamDataGroup;
    [SerializeField] private GameObject m_DropPodObj;

    [Header("Startup")]
    [SerializeField]
    private bool m_AutoStart = true;

    [Header("Director Limits")]
    private int m_MaxAliveTeams = 4;

    [Header("Global Channel Arbitration")]
    private float m_MinSecondsBetweenAnySuccessfulSpawn = 0.35f;

    [Header("Local Threat Feedback")]
    private float m_MechLocalThreatRadius = 100.0f;
    private float m_TrainLocalThreatRadius = 100.0f;

    [Header("Query Shared")]
    private float m_EyeHeight = 1.6f;
    private float m_NavSampleDistance = 1.5f;
    [SerializeField] private LayerMask m_ObstacleMask;
    private int m_NavAreaMask = NavMesh.AllAreas;

    [Header("Wanderer Refill")]
    private float m_WandererRefillCheckIntervalMin = 1.5f;
    private float m_WandererRefillCheckIntervalMax = 1.5f;
    private float m_WandererFailRetryDelayMin = 2.0f;
    private float m_WandererFailRetryDelayMax = 2.0f;

    [Header("Spawn Point Cooldown")]
    [SerializeField] private float m_WanderSpawnPointCooldownSeconds = 200.0f;

    [Header("Far Recycle")]
    private bool m_EnableFarRecycle = true;
    private float m_FarRecycleGraceSeconds = 8.0f;

    private float m_WandererRecycleDistanceToMech = 220.0f;
    private float m_WandererRecycleDistanceToTrain = 260.0f;

    private float m_MobRecycleDistanceToMech = 260.0f;
    private float m_MobRecycleDistanceToTrain = 300.0f;

    private float m_SpecialRecycleDistanceToMech = 260.0f;
    private float m_SpecialRecycleDistanceToTrain = 300.0f;

    [Header("Mob Timer")]
    private SpawnIndependentTimerTuning m_MobTimer = new SpawnIndependentTimerTuning
    {
        m_InitialDelayRange = new Vector2(100.0f, 150.0f),
        m_IntervalRange = new Vector2(80.0f, 150.0f),
        m_FailRetryRange = new Vector2(8.0f, 16.0f),
    };

    [Header("Special Slots")]
    [Range(1, 3)] private int m_EnabledSpecialSlotCount = 1;
    private SpawnIndependentTimerTuning m_SpecialSlotTimer = new SpawnIndependentTimerTuning
    {
        m_InitialDelayRange = new Vector2(40.0f, 50.0f),
        m_IntervalRange = new Vector2(30.0f, 40.0f),
        m_FailRetryRange = new Vector2(3.5f, 7.0f),
    };

    [Header("Threat - Wanderers")]
    [SerializeField]
    private SpawnThreatRuntimeTuning m_Wanderers = new SpawnThreatRuntimeTuning
    {
        m_ThreatKind = SpawnThreatKind.Wanderers,
        m_Weight = 1.8f,
        m_MaxAliveTeams = 8,
        m_MinReuseDelaySeconds = 3.0f,
        m_PreferredPressureRange = new Vector2(0.0f, 55.0f),
        m_PressureFadeWidth = 20.0f,
        m_FrontIntentScale = 1.0f,
        m_AmbushIntentScale = 0.05f,
        m_FlankIntentScale = 0.25f,
        m_SpawnSuccessPressureImpulse = 0.5f,
    };

    [Header("Threat - Mobs")]
    [SerializeField]
    private SpawnThreatRuntimeTuning m_Mobs = new SpawnThreatRuntimeTuning
    {
        m_ThreatKind = SpawnThreatKind.Mobs,
        m_Weight = 0.25f,
        m_MaxAliveTeams = 3,
        m_MinReuseDelaySeconds = 35.0f,
        m_PreferredPressureRange = new Vector2(35.0f, 80.0f),
        m_PressureFadeWidth = 20.0f,
        m_FrontIntentScale = 1.0f,
        m_AmbushIntentScale = 0.15f,
        m_FlankIntentScale = 0.45f,
        m_SpawnSuccessPressureImpulse = 4.0f,
    };

    [Header("Threat - Specials")]
    [SerializeField]
    private SpawnThreatRuntimeTuning m_Specials = new SpawnThreatRuntimeTuning
    {
        m_ThreatKind = SpawnThreatKind.Specials,
        m_Weight = 0.45f,
        m_MaxAliveTeams = 1,
        m_MinReuseDelaySeconds = 18.0f,
        m_PreferredPressureRange = new Vector2(25.0f, 75.0f),
        m_PressureFadeWidth = 20.0f,
        m_FrontIntentScale = 0.25f,
        m_AmbushIntentScale = 0.90f,
        m_FlankIntentScale = 1.00f,
        m_SpawnSuccessPressureImpulse = 2.0f,
    };

    [Header("Front Pressure")]
    private SpawnIntentRuntimeTuning m_FrontPressure = new SpawnIntentRuntimeTuning
    {
        m_Intent = SpawnIntent.FrontPressure,
        m_Weight = 1.0f,
        m_TargetType = SpawnTargetType.Mech,
        m_CellRange = 2,
        m_ExpandCellRange = 4,
        m_WorldDistanceRange = new Vector2(25.0f, 180.0f),
        m_PathDistanceRange = new Vector2(30.0f, 200.0f),
        m_MaxDetourRatio = 2.4f,
        m_CooldownSeconds = 18.0f,
        m_RequireHidden = true,
    };

    [Header("Ambush")]
    private SpawnIntentRuntimeTuning m_Ambush = new SpawnIntentRuntimeTuning
    {
        m_Intent = SpawnIntent.Ambush,
        m_Weight = 0.65f,
        m_TargetType = SpawnTargetType.Mech,
        m_CellRange = 1,
        m_ExpandCellRange = 2,
        m_WorldDistanceRange = new Vector2(12.0f, 90.0f),
        m_PathDistanceRange = new Vector2(15.0f, 100.0f),
        m_MaxDetourRatio = 2.0f,
        m_CooldownSeconds = 16.0f,
        m_RequireHidden = true,
    };

    [Header("Flank")]
    private SpawnIntentRuntimeTuning m_Flank = new SpawnIntentRuntimeTuning
    {
        m_Intent = SpawnIntent.Flank,
        m_Weight = 0.85f,
        m_TargetType = SpawnTargetType.Mech,
        m_CellRange = 2,
        m_ExpandCellRange = 4,
        m_WorldDistanceRange = new Vector2(18.0f, 140.0f),
        m_PathDistanceRange = new Vector2(20.0f, 160.0f),
        m_MaxDetourRatio = 2.2f,
        m_CooldownSeconds = 18.0f,
        m_RequireHidden = true,
    };

    private readonly List<SpawnedThreatTeamRuntime> m_WandererTeams = new List<SpawnedThreatTeamRuntime>(16);
    private readonly List<SpawnedThreatTeamRuntime> m_MobTeams = new List<SpawnedThreatTeamRuntime>(8);
    private readonly List<SpawnedThreatTeamRuntime> m_SpecialTeams = new List<SpawnedThreatTeamRuntime>(8);

    private readonly List<SpecialSpawnSlotRuntime> m_SpecialSlots = new List<SpecialSpawnSlotRuntime>(3);
    private readonly List<UnitCore> m_TempAliveMembers = new List<UnitCore>(16);

    private bool m_IsRunning = false;
    private bool m_UnitDeadHookRegistered = false;

    private float m_LastWanderersSpawnTime = -999.0f;
    private float m_LastMobsSpawnTime = -999.0f;
    private float m_LastSpecialsSpawnTime = -999.0f;

    private float m_LastAnySpawnSuccessTime = -999.0f;
    private float m_NextWandererRefillTime = 0.0f;
    private float m_NextMobReadyTime = 0.0f;

    //-----------------------------------
    // Unity
    //-----------------------------------
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }

         m_FrontPressure = new SpawnIntentRuntimeTuning
    {
        m_Intent = SpawnIntent.FrontPressure,
        m_Weight = 1.0f,
        m_TargetType = SpawnTargetType.Mech,
        m_CellRange = 2,
        m_ExpandCellRange = 4,
        m_WorldDistanceRange = new Vector2(25.0f, 180.0f),
        m_PathDistanceRange = new Vector2(30.0f, 200.0f),
        m_MaxDetourRatio = 2.4f,
        m_CooldownSeconds = 18.0f,
        m_RequireHidden = true,
    };
    }

    private void OnDestroy()
    {
        ReleaseRuntimeHooks();
    }

    private void OnValidate()
    {
        m_Wanderers.m_ThreatKind = SpawnThreatKind.Wanderers;
        m_Mobs.m_ThreatKind = SpawnThreatKind.Mobs;
        m_Specials.m_ThreatKind = SpawnThreatKind.Specials;

        m_FrontPressure.m_Intent = SpawnIntent.FrontPressure;
        m_Ambush.m_Intent = SpawnIntent.Ambush;
        m_Flank.m_Intent = SpawnIntent.Flank;

        m_EnabledSpecialSlotCount = Mathf.Clamp(m_EnabledSpecialSlotCount, 1, 3);
    }

    private void Start()
    {
        if (m_AutoStart)
        {
            StartDirector();
        }
    }

    private void Update()
    {
        if (!m_IsRunning)
        {
            return;
        }

        EnsureRuntimeHooks();
        CleanupActiveTeams();
        RecycleFarThreatTeams();
        UpdatePerceptionThreatFeedback();

        if (!ShouldAllowSpawn())
        {
            return;
        }

        //-----------------------------------
        // 优先级：
        // 1. Specials
        // 2. Mobs
        // 3. Wanderers
        //-----------------------------------
        if (UpdateSpecialChannels())
        {
            return;
        }

        if (UpdateMobChannel())
        {
            return;
        }

        UpdateWandererChannel();
    }

    //-----------------------------------
    // 外部控制
    //-----------------------------------
    public void StartDirector()
    {
        m_IsRunning = true;

        float now = Time.time;

        m_LastWanderersSpawnTime = now - m_Wanderers.m_MinReuseDelaySeconds;
        m_LastMobsSpawnTime = now - m_Mobs.m_MinReuseDelaySeconds;
        m_LastSpecialsSpawnTime = now - m_Specials.m_MinReuseDelaySeconds;

        m_LastAnySpawnSuccessTime = now - m_MinSecondsBetweenAnySuccessfulSpawn;

        m_NextWandererRefillTime = now + 0.25f;
        m_NextMobReadyTime = now + Random.Range(
            m_MobTimer.m_InitialDelayRange.x,
            m_MobTimer.m_InitialDelayRange.y);

        RebuildSpecialSlots(now);
        EnsureRuntimeHooks();
    }

    public void StopDirector()
    {
        m_IsRunning = false;
    }
    public bool IsRunning()
    {
        return m_IsRunning;
    }
    private void RebuildSpecialSlots(float now)
    {
        m_SpecialSlots.Clear();

        int slotCount = Mathf.Clamp(m_EnabledSpecialSlotCount, 1, 3);
        for (int i = 0; i < slotCount; ++i)
        {
            SpecialSpawnSlotRuntime slot = new SpecialSpawnSlotRuntime();
            slot.m_SlotIndex = i;
            slot.m_NextReadyTime = now + Random.Range(
                m_SpecialSlotTimer.m_InitialDelayRange.x,
                m_SpecialSlotTimer.m_InitialDelayRange.y);

            slot.m_IsPendingSpawn = false;
            slot.m_IsOccupied = false;
            slot.m_ActiveTeam = null;

            m_SpecialSlots.Add(slot);
        }
    }

    public int GetAliveTeamCount()
    {
        CleanupActiveTeams();
        return m_WandererTeams.Count + m_MobTeams.Count + m_SpecialTeams.Count;
    }

    //-----------------------------------
    // Debug Getter
    //-----------------------------------
    public float GetRemainToNextWandererRefill()
    {
        return Mathf.Max(0.0f, m_NextWandererRefillTime - Time.time);
    }

    public float GetRemainToNextMobSpawn()
    {
        return Mathf.Max(0.0f, m_NextMobReadyTime - Time.time);
    }

    public int GetEnabledSpecialSlotCount()
    {
        return m_SpecialSlots.Count;
    }

    public float GetRemainToNextSpecialSlot(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= m_SpecialSlots.Count)
        {
            return 0.0f;
        }

        return Mathf.Max(0.0f, m_SpecialSlots[slotIndex].m_NextReadyTime - Time.time);
    }

    public int GetDesiredWandererAliveTeamCountDebug()
    {
        return GetDesiredWandererAliveTeamCount();
    }

    //-----------------------------------
    // 三条人口函数
    //-----------------------------------
    private bool UpdateSpecialChannels()
    {
        if (m_SpecialSlots.Count == 0)
        {
            return false;
        }

        SpawnThreatRuntimeTuning tuning = m_Specials;
        if (!IsThreatKindAllowedByPacing(tuning))
        {
            return false;
        }

        int i = 0;
        while (i < m_SpecialSlots.Count)
        {
            SpecialSpawnSlotRuntime slot = m_SpecialSlots[i];

            if (slot.m_IsOccupied || slot.m_IsPendingSpawn)
            {
                i++;
                continue;
            }

            if (Time.time < slot.m_NextReadyTime)
            {
                i++;
                continue;
            }

            if (!CanIssueAnySpawnNow())
            {
                return false;
            }

            if (!IsThreatKindMechanicallyAvailable(tuning))
            {
                return false;
            }

            Vector3 mechPos = GetMechPosition();
            Vector3 trainPos = GetTrainPosition();

            bool ok = TrySpawnByThreatKind(
            SpawnThreatKind.Specials,
            mechPos,
            trainPos,
            slot.m_SlotIndex);

            if (ok)
            {
                // 注意：
                // 这里只标记“已发起请求”，不开始下一轮 interval
                slot.m_IsPendingSpawn = true;
                return true;
            }

            slot.m_NextReadyTime = Time.time + Random.Range(
                m_SpecialSlotTimer.m_FailRetryRange.x,
                m_SpecialSlotTimer.m_FailRetryRange.y);

            return false;
        }

        return false;
    }

    private bool UpdateMobChannel()
    {
        if (Time.time < m_NextMobReadyTime)
        {
            return false;
        }

        SpawnThreatRuntimeTuning tuning = m_Mobs;
        if (!IsThreatKindAllowedByPacing(tuning))
        {
            return false;
        }

        if (!CanIssueAnySpawnNow())
        {
            return false;
        }

        if (!IsThreatKindMechanicallyAvailable(tuning))
        {
            return false;
        }

        Vector3 mechPos = GetMechPosition();
        Vector3 trainPos = GetTrainPosition();

        bool ok = TrySpawnByThreatKind(
            SpawnThreatKind.Mobs,
            mechPos,
            trainPos);

        if (ok)
        {
            m_NextMobReadyTime = Time.time + Random.Range(
                m_MobTimer.m_IntervalRange.x,
                m_MobTimer.m_IntervalRange.y);

            return true;
        }

        m_NextMobReadyTime = Time.time + Random.Range(
            m_MobTimer.m_FailRetryRange.x,
            m_MobTimer.m_FailRetryRange.y);

        return false;
    }

    private bool UpdateWandererChannel()
    {
        if (Time.time < m_NextWandererRefillTime)
        {
            return false;
        }

        m_NextWandererRefillTime = Time.time + Random.Range(m_WandererRefillCheckIntervalMin, m_WandererRefillCheckIntervalMax);

        SpawnThreatRuntimeTuning tuning = m_Wanderers;
        if (!IsThreatKindAllowedByPacing(tuning))
        {
            return false;
        }

        if (IsWandererCapReached())
        {
            return false;
        }

        if (!CanIssueAnySpawnNow())
        {
            return false;
        }

        if (!IsThreatKindMechanicallyAvailable(tuning))
        {
            return false;
        }

        Vector3 mechPos = GetMechPosition();
        Vector3 trainPos = GetTrainPosition();

        bool ok = TrySpawnByThreatKind(
            SpawnThreatKind.Wanderers,
            mechPos,
            trainPos);

        if (!ok)
        {
            m_NextWandererRefillTime = Time.time + Random.Range(m_WandererFailRetryDelayMin, m_WandererFailRetryDelayMax);
        }

        return ok;
    }

    //-----------------------------------
    // 全局短节流
    //-----------------------------------
    private bool CanIssueAnySpawnNow()
    {
        if (GetAliveTeamCount() >= GetCurrentAliveTeamLimit())
        {
            return false;
        }

        return (Time.time - m_LastAnySpawnSuccessTime) >= m_MinSecondsBetweenAnySuccessfulSpawn;
    }

    //-----------------------------------
    // 当前 phase / pressure 是否允许该 threat
    //-----------------------------------
    private bool IsThreatKindAllowedByPacing(SpawnThreatRuntimeTuning tuning)
    {
        if (tuning == null)
        {
            return false;
        }

        LevelSpawnDirectorPacing pacing = LevelSpawnManager.Instance.GetDirectorPacing();
        if (pacing == null)
        {
            return true;
        }

        if (pacing.GetThreatKindPhaseScale(tuning.m_ThreatKind) <= 0.01f)
        {
            return false;
        }

        float pressureScale = GetPressurePreferenceScale(
            tuning,
            pacing.GetCurrentPressure());

        return pressureScale > 0.01f;
    }

    //-----------------------------------
    // 机械层是否可出手
    // - 不含 phase / pressure，只看 cap / reuse / data
    //-----------------------------------
    private bool IsThreatKindMechanicallyAvailable(SpawnThreatRuntimeTuning tuning)
    {
        if (tuning == null)
        {
            return false;
        }

        if (GetAliveTeamCountOfThreatKind(tuning.m_ThreatKind) >= Mathf.Max(0, tuning.m_MaxAliveTeams))
        {
            return false;
        }

        float lastSpawnTime = GetLastSpawnTime(tuning.m_ThreatKind);
        if (Time.time - lastSpawnTime < Mathf.Max(0.0f, tuning.m_MinReuseDelaySeconds))
        {
            return false;
        }

        DataAssetTeamGroup teamGroup = GetTeamGroupForThreatKind(tuning);
        if (teamGroup == null || teamGroup.m_Teams == null || teamGroup.m_Teams.Count == 0)
        {
            return false;
        }

        return true;
    }

    //-----------------------------------
    // Wanderers 目标人口
    //-----------------------------------
    private int GetDesiredWandererAliveTeamCount()
    {
        SpawnThreatRuntimeTuning tuning = m_Wanderers;

        LevelSpawnDirectorPacing pacing = LevelSpawnManager.Instance.GetDirectorPacing();
        if (pacing == null)
        {
            return Mathf.Max(0, tuning.m_MaxAliveTeams);
        }

        if (pacing.GetThreatKindPhaseScale(SpawnThreatKind.Wanderers) <= 0.01f)
        {
            return 0;
        }

        float budgetScale = pacing.GetThreatBudgetScale();
        float pressureScale = GetPressurePreferenceScale(
            tuning,
            pacing.GetCurrentPressure());

        float desire = tuning.m_MaxAliveTeams;
        desire *= Mathf.Clamp01(budgetScale);
        desire *= pressureScale;

        int target = Mathf.RoundToInt(desire);
        target = Mathf.Clamp(target, 0, tuning.m_MaxAliveTeams);

        return target;
    }

    //-----------------------------------
    // 单个威胁类型的一次尝试
    //-----------------------------------
    private bool TrySpawnByThreatKind(
    SpawnThreatKind threatKind,
    Vector3 mechPos,
    Vector3 trainPos,
    int specialSlotIndex = -1)
    {

        if(threatKind == SpawnThreatKind.Mobs)
        {
            int a = 0;
        }
        SpawnThreatRuntimeTuning threatTuning = GetThreatTuning(threatKind);
        if (!IsThreatKindMechanicallyAvailable(threatTuning))
        {
            return false;
        }

        DataAssetTeamGroup teamGroup = GetTeamGroupForThreatKind(threatTuning);
        if (teamGroup == null || teamGroup.m_Teams == null || teamGroup.m_Teams.Count == 0)
        {
            return false;
        }

        SpawnIntent primaryIntent = PickWeightedIntentForThreatKind(threatTuning);

        if (TrySpawnByIntent(threatKind, primaryIntent, teamGroup, mechPos, trainPos, specialSlotIndex))
        {
            return true;
        }

        SpawnIntent secondIntent;
        SpawnIntent thirdIntent;
        BuildIntentFallbackOrder(threatTuning, primaryIntent, out secondIntent, out thirdIntent);

        if (TrySpawnByIntent(threatKind, secondIntent, teamGroup, mechPos, trainPos, specialSlotIndex))
        {
            return true;
        }

        if (TrySpawnByIntent(threatKind, thirdIntent, teamGroup, mechPos, trainPos, specialSlotIndex))
        {
            return true;
        }

        return false;
    }

    //-----------------------------------
    // 单个意图的一次尝试
    //-----------------------------------
    private bool TrySpawnByIntent(
    SpawnThreatKind threatKind,
    SpawnIntent intent,
    DataAssetTeamGroup teamGroup,
    Vector3 mechPos,
    Vector3 trainPos,
    int specialSlotIndex = -1)
    {
        SpawnIntentRuntimeTuning tuning = GetIntentTuning(intent);
        if (tuning == null)
        {
            return false;
        }

        float effectiveIntentWeight = GetEffectiveIntentWeight(GetThreatTuning(threatKind), tuning);
        if (effectiveIntentWeight <= 0.0f)
        {
            return false;
        }

        SpawnPoint point;
        SpawnPointQuery query = BuildQuery(threatKind, tuning, mechPos, trainPos, tuning.m_CellRange);
        if (SpawnPointManager.Instance.TryFindBestSpawnPoint(query, out point))
        {
            Debug.Log($"{threatKind.ToString()} TryFindBestSpawnPoint {point.name}");
            return SpawnTeamAtPoint(threatKind, intent, teamGroup, point, query, specialSlotIndex);
        }

        if (tuning.m_ExpandCellRange > tuning.m_CellRange)
        {
            SpawnPointQuery expandQuery = BuildQuery(threatKind, tuning, mechPos, trainPos, tuning.m_ExpandCellRange);
            if (SpawnPointManager.Instance.TryFindBestSpawnPoint(expandQuery, out point))
            {
                Debug.Log($"{threatKind.ToString()} expand TryFindBestSpawnPoint {point.name}");
                return SpawnTeamAtPoint(threatKind, intent, teamGroup, point, expandQuery, specialSlotIndex);
            }
        }

        return false;
    }

    //-----------------------------------
    // Query Build
    //-----------------------------------
    private SpawnPointQuery BuildQuery(SpawnThreatKind threatKind, SpawnIntentRuntimeTuning tuning, Vector3 mechPos, Vector3 trainPos, int cellRange)
    {
        SpawnPointQuery query = new SpawnPointQuery();

        Vector3 origin = GetTargetPosition(tuning.m_TargetType, mechPos, trainPos);
        query.m_ThreatKind = threatKind;
        query.m_Intent = tuning.m_Intent;
        query.m_Origin = origin;
        query.m_PathTarget = origin;
        query.m_Forward = GetReferenceForward(tuning.m_Intent, mechPos, trainPos, origin);

        query.m_CellRange = Mathf.Max(0, cellRange);

        query.m_MinWorldDistance = Mathf.Max(0.0f, tuning.m_WorldDistanceRange.x);
        query.m_MaxWorldDistance = Mathf.Max(query.m_MinWorldDistance + 0.1f, tuning.m_WorldDistanceRange.y);

        query.m_MinPathDistance = Mathf.Max(0.0f, tuning.m_PathDistanceRange.x);
        query.m_MaxPathDistance = Mathf.Max(query.m_MinPathDistance + 0.1f, tuning.m_PathDistanceRange.y);

        query.m_MaxDetourRatio = Mathf.Max(1.0f, tuning.m_MaxDetourRatio);
        query.m_CooldownSeconds = GetSpawnPointCooldownSeconds(threatKind, tuning);
        query.m_RequireHidden = tuning.m_RequireHidden;

        query.m_EyeHeight = m_EyeHeight;
        query.m_NavSampleDistance = m_NavSampleDistance;
        query.m_AreaMask = m_NavAreaMask;
        query.m_ObstacleMask = m_ObstacleMask;

        query.ClearObservers();
        query.m_ObserverPositions.Add(mechPos);
        query.m_ObserverPositions.Add(trainPos);

        return query;
    }
    private float GetSpawnPointCooldownSeconds(SpawnThreatKind threatKind, SpawnIntentRuntimeTuning tuning)
    {
        if (threatKind == SpawnThreatKind.Wanderers)
        {
            return Mathf.Max(0.0f, m_WanderSpawnPointCooldownSeconds);
        }

        return Mathf.Max(0.0f, tuning.m_CooldownSeconds);
    }
    //-----------------------------------
    // 真正生成
    //-----------------------------------
    private bool SpawnTeamAtPoint(
    SpawnThreatKind threatKind,
    SpawnIntent intent,
    DataAssetTeamGroup teamGroup,
    SpawnPoint point,
    SpawnPointQuery query,
    int specialSlotIndex = -1)
    {
        DataAssetTeam teamData = PickRandomTeamData(teamGroup);
        if (teamData == null)
        {
            return false;
        }

        Vector3 spawnPos = point.GetSpatialPosition();
        Vector3 spawnForward = query.m_Forward;
        spawnForward.y = 0.0f;
        if (spawnForward.sqrMagnitude < 0.001f)
        {
            spawnForward = Vector3.forward;
        }
        spawnForward.Normalize();

        point.MarkUsedForThreat(threatKind, query.m_CooldownSeconds);

        DynamicSpawner.SpawnTeamDrop(
            teamData,
            m_DropPodObj,
            spawnPos,
            spawnForward,
            (aiTeam) =>
            {
                if (aiTeam != null)
                {
                    OnThreatTeamSpawned(
                        threatKind,
                        intent,
                        aiTeam,
                        spawnPos,
                        spawnForward,
                        specialSlotIndex);
                }
                else
                {
                    OnThreatSpawnRequestFailed(threatKind, specialSlotIndex);
                }
            });

        return true;
    }

    //-----------------------------------
    // 生成成功后的统一回报
    //-----------------------------------
    private void OnThreatTeamSpawned(
    SpawnThreatKind threatKind,
    SpawnIntent intent,
    AITeam aiTeam,
    Vector3 spawnPos,
    Vector3 spawnForward,
    int specialSlotIndex)
    {
        SpawnedThreatTeamRuntime runtime = new SpawnedThreatTeamRuntime();
        runtime.m_ThreatKind = threatKind;
        runtime.m_Intent = intent;
        runtime.m_Team = aiTeam;
        runtime.m_SpawnPos = spawnPos;
        runtime.m_SpawnTime = Time.time;
        runtime.m_SpecialSlotIndex = -1;

        if (threatKind == SpawnThreatKind.Specials && specialSlotIndex >= 0)
        {
            runtime.m_SpecialSlotIndex = specialSlotIndex;

            SpecialSpawnSlotRuntime slot = GetSpecialSlotRuntime(specialSlotIndex);
            if (slot != null)
            {
                slot.m_IsPendingSpawn = false;
                slot.m_IsOccupied = true;
                slot.m_ActiveTeam = aiTeam;
            }
        }

        int memberCount = CollectAliveMembers(aiTeam, m_TempAliveMembers);

        GetRuntimeTeamList(threatKind).Add(runtime);

        SetLastSpawnTime(threatKind, Time.time);
        m_LastAnySpawnSuccessTime = Time.time;

        LevelSpawnPerception perception = GetPerception();
        if (perception != null)
        {
            perception.OnThreatTeamSpawned(threatKind);

            if (memberCount > 0)
            {
                perception.OnEnemySpawned(threatKind, memberCount);
                perception.NotifyThreatSpawnSuccess(threatKind, memberCount);
            }
        }
        ApplySpawnedTeamTask(threatKind, aiTeam, spawnPos, spawnForward);
    }

    //-----------------------------------
    // 给整队赋长期行为
    //-----------------------------------
    protected virtual void ApplySpawnedTeamTask(
        SpawnThreatKind threatKind,
        AITeam aiTeam,
        Vector3 spawnPos,
        Vector3 spawnForward)
    {
        Vector3 mechPos = GetMechPosition();
        Vector3 dir = mechPos - spawnPos;
        dir.y = 0.0f;

        if (dir.sqrMagnitude < 0.001f)
        {
            dir = spawnForward;
        }
        else
        {
            dir.Normalize();
        }

        //-----------------------------------
        // TODO:
        // 如果你希望不同威胁类型有不同行为，可以在这里细分：
        // - Wanderers -> Patrol / Defend / Light Engage
        // - Mobs -> Engage
        // - Specials -> Ambush / Flank / Special Skill Open
        //-----------------------------------

        if (threatKind == SpawnThreatKind.Wanderers)
        {
            Vector3 pos = LevelUnitManager.Instance.GetWanderMech().GetPosition();
            TeamLongTermTaskBase.CreateTeamLongTermTaskParam taskCreator =
                TeamLongTermTaskBase.CreateTeamLongTermTaskParam.CreateDefendTask(
                    spawnPos,
                    dir,
                    GameConstants.m_PatrolDefendRadius);

            aiTeam.ImmeidiateAssignTeamTask(
                TeamLongTermTaskBase.CreateTeamLongTermTaskWithParams(taskCreator));
        }
        else if (threatKind == SpawnThreatKind.Mobs)
        {
            Vector3 pos = LevelUnitManager.Instance.GetWanderMech().GetPosition();
            TeamLongTermTaskBase.CreateTeamLongTermTaskParam taskCreator =
                TeamLongTermTaskBase.CreateTeamLongTermTaskParam.CreateEngageTask(
                    pos,
                    dir,
                    GameConstants.m_PatrolDefendRadius);

            aiTeam.ImmeidiateAssignTeamTask(
                TeamLongTermTaskBase.CreateTeamLongTermTaskWithParams(taskCreator));
        }
        else if (threatKind == SpawnThreatKind.Specials)
        {
            Vector3 pos = LevelUnitManager.Instance.GetWanderMech().GetPosition();
            TeamLongTermTaskBase.CreateTeamLongTermTaskParam taskCreator =
                TeamLongTermTaskBase.CreateTeamLongTermTaskParam.CreateEngageTask(
                    pos,
                    dir,
                    GameConstants.m_PatrolDefendRadius);

            aiTeam.ImmeidiateAssignTeamTask(
                TeamLongTermTaskBase.CreateTeamLongTermTaskWithParams(taskCreator));
        }
    }

    //-----------------------------------
    // Director 总闸门
    //-----------------------------------
    protected virtual bool ShouldAllowSpawn()
    {
        LevelSpawnDirectorPacing pacing = LevelSpawnManager.Instance.GetDirectorPacing();
        if (pacing != null && pacing.IsInForcedCalmGrace())
        {
            return false;
        }

        //-----------------------------------
        // TODO:
        // 这里继续补你自己的关卡/脚本状态：
        // - BOSS 前准备区
        // - BOSS 已开启后是否让脚本接管
        // - 任务阶段是否允许导演主动施压
        // - 停车 / 行进状态
        // - 机甲 / 列车某些危险状态
        //-----------------------------------

        return true;
    }

    //-----------------------------------
    // 队伍是否仍然有效
    //-----------------------------------
    protected virtual bool IsRuntimeTeamAlive(AITeam aiTeam)
    {
        if (aiTeam == null)
        {
            return false;
        }

        if (aiTeam.GetMemberCount() == 0)
        {
            return false;
        }

        //-----------------------------------
        // TODO:
        // 这里不要猜你的项目接口。
        // 如果你有更明确的队伍状态接口，请替换成真实实现，例如：
        // - aiTeam.IsDestroyed()
        // - aiTeam.IsDisbanded()
        // - aiTeam.HasAliveMembers()
        //-----------------------------------

        return true;
    }

    //-----------------------------------
    // 位置 / 前向
    //-----------------------------------
    protected virtual Vector3 GetTrainPosition()
    {
        return LevelUnitManager.Instance.GetHoverTrain().GetPosition();
    }

    protected virtual Vector3 GetMechPosition()
    {
        return LevelUnitManager.Instance.GetWanderMech().GetPosition();
    }

    protected virtual Vector3 GetReferenceForward(SpawnIntent intent, Vector3 mechPos, Vector3 trainPos, Vector3 origin)
    {
        Vector3 forward = mechPos - trainPos;
        forward.y = 0.0f;

        if (forward.sqrMagnitude < 0.001f)
        {
            return Vector3.forward;
        }

        forward.Normalize();
        return forward;
    }

    //-----------------------------------
    // Runtime Hook / Death Feedback
    //-----------------------------------
    private void EnsureRuntimeHooks()
    {
        if (m_UnitDeadHookRegistered)
        {
            return;
        }

        if (LevelUnitManager.Instance == null)
        {
            return;
        }

        LevelUnitManager.Instance.m_OnPreUnitDead += OnRuntimeUnitDead;
        LevelUnitManager.Instance.m_OnMechDamage += OnRuntimeMechDamage;
        LevelUnitManager.Instance.m_OnMechDown += OnRuntimeMechDown;
        LevelUnitManager.Instance.m_OnTrainDamage += OnRuntimeTrainDamage;
        m_UnitDeadHookRegistered = true;
    }

    private void ReleaseRuntimeHooks()
    {
        if (!m_UnitDeadHookRegistered)
        {
            return;
        }

        if (LevelUnitManager.Instance != null)
        {
            LevelUnitManager.Instance.m_OnPreUnitDead -= OnRuntimeUnitDead;
            LevelUnitManager.Instance.m_OnMechDamage -= OnRuntimeMechDamage;
            LevelUnitManager.Instance.m_OnMechDown -= OnRuntimeMechDown;
            LevelUnitManager.Instance.m_OnTrainDamage -= OnRuntimeTrainDamage;
        }

        m_UnitDeadHookRegistered = false;
    }

    private void OnRuntimeMechDamage(DamageInfo damageInfo, float dmgToHP, float dmgToShield)
    {
        LevelSpawnPerception perception = GetPerception();
        if (perception != null)
        {
            perception.OnMechDamaged(dmgToHP + dmgToShield);
        }
    }

    private void OnRuntimeMechDown()
    {
        LevelSpawnPerception perception = GetPerception();
        if (perception != null)
        {
            perception.OnMechDown(18.0f);
        }
    }

    private void OnRuntimeTrainDamage(DamageInfo damageInfo, float dmgToHP, float dmgToShield)
    {
        LevelSpawnPerception perception = GetPerception();
        if (perception != null)
        {
            perception.OnTrainDamaged(dmgToHP + dmgToShield);
        }
    }
    private void OnRuntimeUnitDead(UnitCore deadCore)
    {
        if (deadCore == null)
        {
            return;
        }

        if (TryHandleUnitDeadInList(m_WandererTeams, deadCore))
        {
            return;
        }

        if (TryHandleUnitDeadInList(m_MobTeams, deadCore))
        {
            return;
        }

        TryHandleUnitDeadInList(m_SpecialTeams, deadCore);
    }
    private bool TryHandleUnitDeadInList(List<SpawnedThreatTeamRuntime> teamList, UnitCore deadCore)
    {
        PawnAISystem pawnAI = deadCore.GetPawnAISystem();
        if (pawnAI != null)
        {
            AITeam aiTeam = pawnAI.GetTeam();
            if (aiTeam != null)
            {
                int i = teamList.Count - 1;
                while (i >= 0)
                {
                    SpawnedThreatTeamRuntime runtime = teamList[i];
                    if (runtime == null || runtime.m_Team == null)
                    {
                        i--;
                        continue;
                    }

                    if(runtime.m_Team == aiTeam)
                    {
                        LevelSpawnPerception perception = GetPerception();
                        if (perception != null)
                        {
                            perception.OnEnemyDied(runtime.m_ThreatKind, 1);

                            Vector3 deadPos = deadCore.GetPosition();
                            float distToMech = Vector3.Distance(deadPos, GetMechPosition());
                            float distToTrain = Vector3.Distance(deadPos, GetTrainPosition());
                            float nearestDistance = Mathf.Min(distToMech, distToTrain);

                            perception.OnEnemyKilledPressure(nearestDistance);
                        }

                        if (runtime.m_Team.GetMemberCount() == 0)
                        {
                            NotifyRuntimeTeamCleared(runtime);
                            teamList.RemoveAt(i);
                        }
                        return true;
                    }
                    i--;
                }
            }
        }

        

        return false;
    }
    //-----------------------------------
    // Cleanup
    //-----------------------------------
    private void CleanupActiveTeams()
    {
        CleanupThreatTeamList(m_WandererTeams);
        CleanupThreatTeamList(m_MobTeams);
        CleanupThreatTeamList(m_SpecialTeams);
    }
    private void CleanupThreatTeamList(List<SpawnedThreatTeamRuntime> teamList)
    {
        int i = teamList.Count - 1;
        while (i >= 0)
        {
            SpawnedThreatTeamRuntime runtime = teamList[i];
            if (runtime == null || !IsRuntimeTeamAlive(runtime.m_Team))
            {
                LevelSpawnPerception perception = GetPerception();
                if (runtime != null && runtime.m_Team != null)
                {
                    int remainCount = runtime.m_Team.GetMemberCount();
                    if (remainCount > 0 && perception != null)
                    {
                        perception.OnEnemyDied(runtime.m_ThreatKind, remainCount);
                    }

                    NotifyRuntimeTeamCleared(runtime);
                }

                teamList.RemoveAt(i);
            }

            i--;
        }
    }
    //-----------------------------------
    // Intent Pick
    //-----------------------------------
    private SpawnIntent PickWeightedIntentForThreatKind(SpawnThreatRuntimeTuning threatTuning)
    {
        float frontWeight = GetEffectiveIntentWeight(threatTuning, m_FrontPressure);
        float ambushWeight = GetEffectiveIntentWeight(threatTuning, m_Ambush);
        float flankWeight = GetEffectiveIntentWeight(threatTuning, m_Flank);

        float totalWeight = 0.0f;
        totalWeight += frontWeight;
        totalWeight += ambushWeight;
        totalWeight += flankWeight;

        if (totalWeight <= 0.001f)
        {
            return SpawnIntent.FrontPressure;
        }

        float roll = Random.Range(0.0f, totalWeight);

        float cursor = frontWeight;
        if (roll <= cursor)
        {
            return SpawnIntent.FrontPressure;
        }

        cursor += ambushWeight;
        if (roll <= cursor)
        {
            return SpawnIntent.Ambush;
        }

        return SpawnIntent.Flank;
    }

    private void BuildIntentFallbackOrder(
        SpawnThreatRuntimeTuning threatTuning,
        SpawnIntent primary,
        out SpawnIntent second,
        out SpawnIntent third)
    {
        SpawnIntent a = SpawnIntent.FrontPressure;
        SpawnIntent b = SpawnIntent.Ambush;

        if (primary == SpawnIntent.FrontPressure)
        {
            a = SpawnIntent.Ambush;
            b = SpawnIntent.Flank;
        }
        else if (primary == SpawnIntent.Ambush)
        {
            a = SpawnIntent.FrontPressure;
            b = SpawnIntent.Flank;
        }
        else
        {
            a = SpawnIntent.FrontPressure;
            b = SpawnIntent.Ambush;
        }

        float wa = GetEffectiveIntentWeight(threatTuning, GetIntentTuning(a));
        float wb = GetEffectiveIntentWeight(threatTuning, GetIntentTuning(b));

        if (wa >= wb)
        {
            second = a;
            third = b;
        }
        else
        {
            second = b;
            third = a;
        }
    }

    private float GetEffectiveIntentWeight(
        SpawnThreatRuntimeTuning threatTuning,
        SpawnIntentRuntimeTuning intentTuning)
    {
        if (threatTuning == null || intentTuning == null)
        {
            return 0.0f;
        }

        float weight = Mathf.Max(0.0f, intentTuning.m_Weight);
        if (weight <= 0.0f)
        {
            return 0.0f;
        }

        if (intentTuning.m_Intent == SpawnIntent.FrontPressure)
        {
            weight *= Mathf.Max(0.0f, threatTuning.m_FrontIntentScale);
        }
        else if (intentTuning.m_Intent == SpawnIntent.Ambush)
        {
            weight *= Mathf.Max(0.0f, threatTuning.m_AmbushIntentScale);
        }
        else
        {
            weight *= Mathf.Max(0.0f, threatTuning.m_FlankIntentScale);
        }

        LevelSpawnDirectorPacing pacing = LevelSpawnManager.Instance.GetDirectorPacing();
        if (pacing != null)
        {
            weight *= Mathf.Max(0.0f, pacing.GetIntentWeightScale(intentTuning.m_Intent));
        }

        return weight;
    }

    //-----------------------------------
    // Helpers
    //-----------------------------------
    private SpawnThreatRuntimeTuning GetThreatTuning(SpawnThreatKind kind)
    {
        if (kind == SpawnThreatKind.Wanderers)
        {
            return m_Wanderers;
        }

        if (kind == SpawnThreatKind.Mobs)
        {
            return m_Mobs;
        }

        return m_Specials;
    }

    private SpawnIntentRuntimeTuning GetIntentTuning(SpawnIntent intent)
    {
        if (intent == SpawnIntent.FrontPressure)
        {
            return m_FrontPressure;
        }

        if (intent == SpawnIntent.Ambush)
        {
            return m_Ambush;
        }

        return m_Flank;
    }

    private DataAssetTeamGroup GetTeamGroupForThreatKind(SpawnThreatRuntimeTuning threatTuning)
    {
        if (threatTuning != null && threatTuning.m_TeamDataGroupOverride != null)
        {
            return threatTuning.m_TeamDataGroupOverride;
        }

        return m_DefaultTeamDataGroup;
    }

    private DataAssetTeam PickRandomTeamData(DataAssetTeamGroup group)
    {
        if (group == null || group.m_Teams == null || group.m_Teams.Count == 0)
        {
            return null;
        }

        int index = Random.Range(0, group.m_Teams.Count);
        return group.m_Teams[index];
    }

    private Vector3 GetTargetPosition(SpawnTargetType targetType, Vector3 mechPos, Vector3 trainPos)
    {
        if (targetType == SpawnTargetType.Train)
        {
            return trainPos;
        }

        return mechPos;
    }

    private int GetCurrentAliveTeamLimit()
    {
        LevelSpawnDirectorPacing pacing = LevelSpawnManager.Instance.GetDirectorPacing();
        if (pacing == null)
        {
            return Mathf.Max(1, m_MaxAliveTeams);
        }

        float budgetScale = pacing.GetThreatBudgetScale();
        if (budgetScale <= 0.001f)
        {
            return 0;
        }

        int scaledLimit = Mathf.RoundToInt(m_MaxAliveTeams * budgetScale);
        if (scaledLimit < 1)
        {
            scaledLimit = 1;
        }

        return scaledLimit;
    }
    private int GetAliveTeamCountOfThreatKind(SpawnThreatKind kind)
    {
        return GetRuntimeTeamList(kind).Count;
    }

    private int CollectAliveMembers(AITeam aiTeam, List<UnitCore> outMembers)
    {
        outMembers.Clear();

        if (aiTeam == null || aiTeam.m_Members == null)
        {
            return 0;
        }

        int i = 0;
        while (i < aiTeam.m_Members.Count)
        {
            if (aiTeam.m_Members[i] != null)
            {
                UnitCore core = aiTeam.m_Members[i].GetUnitCore();
                if (core != null)
                {
                    outMembers.Add(core);
                }
            }

            i++;
        }

        return outMembers.Count;
    }

    private float GetLastSpawnTime(SpawnThreatKind kind)
    {
        if (kind == SpawnThreatKind.Wanderers)
        {
            return m_LastWanderersSpawnTime;
        }

        if (kind == SpawnThreatKind.Mobs)
        {
            return m_LastMobsSpawnTime;
        }

        return m_LastSpecialsSpawnTime;
    }

    private void SetLastSpawnTime(SpawnThreatKind kind, float time)
    {
        if (kind == SpawnThreatKind.Wanderers)
        {
            m_LastWanderersSpawnTime = time;
            return;
        }

        if (kind == SpawnThreatKind.Mobs)
        {
            m_LastMobsSpawnTime = time;
            return;
        }

        m_LastSpecialsSpawnTime = time;
    }

    private float GetPressurePreferenceScale(SpawnThreatRuntimeTuning tuning, float currentPressure)
    {
        float minPressure = tuning.m_PreferredPressureRange.x;
        float maxPressure = tuning.m_PreferredPressureRange.y;
        float fadeWidth = Mathf.Max(0.01f, tuning.m_PressureFadeWidth);

        if (currentPressure >= minPressure && currentPressure <= maxPressure)
        {
            return 1.0f;
        }

        if (currentPressure < minPressure)
        {
            if (currentPressure <= minPressure - fadeWidth)
            {
                return 0.0f;
            }

            return Mathf.InverseLerp(minPressure - fadeWidth, minPressure, currentPressure);
        }

        if (currentPressure >= maxPressure + fadeWidth)
        {
            return 0.0f;
        }

        return 1.0f - Mathf.InverseLerp(maxPressure, maxPressure + fadeWidth, currentPressure);
    }

    private LevelSpawnPerception GetPerception()
    {
        if (LevelSpawnManager.Instance == null)
        {
            return null;
        }

        //-----------------------------------
        // TODO:
        // 如果你 LevelSpawnManager 的接口名不是 GetPerception()，
        // 这里替换成你自己的接口名。
        //-----------------------------------
        return LevelSpawnManager.Instance.GetPerception();
    }

    //-----------------------------------
    // 局部威胁统计回报
    //-----------------------------------
    private void UpdatePerceptionThreatFeedback()
    {
        LevelSpawnPerception perception = GetPerception();
        if (perception == null)
        {
            return;
        }

        UnitCore train = LevelUnitManager.Instance.GetHoverTrain();
        UnitCore mech = LevelUnitManager.Instance.GetWanderMech();
        if (train == null || mech == null)
        {
            return;
        }

        Vector3 trainPos = train.GetPosition();
        Vector3 mechPos = mech.GetPosition();

        List<UnitCore> unitsTrain = LevelUnitManager.Instance.GetUnitCoreBySideWithinDistance(
            GameConstants.Side.SideB | GameConstants.Side.SideC,
            trainPos,
            m_TrainLocalThreatRadius);

        List<UnitCore> unitsMech = LevelUnitManager.Instance.GetUnitCoreBySideWithinDistance(
            GameConstants.Side.SideB | GameConstants.Side.SideC,
            mechPos,
            m_MechLocalThreatRadius);

        HashSet<UnitCore> trainSet = new HashSet<UnitCore>(unitsTrain);
        HashSet<UnitCore> mechSet = new HashSet<UnitCore>(unitsMech);

        int trainCount = 0;
        int mechCount = 0;

        foreach (UnitCore unit in mechSet)
        {
            if (unit == null)
            {
                continue;
            }

            if (trainSet.Contains(unit))
            {
                Vector3 unitPos = unit.GetPosition();

                float mechDistSqr = (unitPos - mechPos).sqrMagnitude;
                float trainDistSqr = (unitPos - trainPos).sqrMagnitude;

                if (mechDistSqr <= trainDistSqr)
                {
                    mechCount += 1;
                }
                else
                {
                    trainCount += 1;
                }
            }
            else
            {
                mechCount += 1;
            }
        }

        foreach (UnitCore unit in trainSet)
        {
            if (unit == null)
            {
                continue;
            }

            if (mechSet.Contains(unit))
            {
                continue;
            }

            trainCount += 1;
        }

        perception.SetLocalThreatCounts(mechCount, trainCount);

        float mechHp01 = LevelUnitManager.Instance.GetWanderMech().GetBasicSystem().GetDynamicData().m_CurHealth.Rate;
        float trainHp01 = LevelUnitManager.Instance.GetHoverTrain().GetBasicSystem().GetDynamicData().m_CurHealth.Rate;
        perception.SetHealthState(mechHp01, trainHp01);
    }

    private SpecialSpawnSlotRuntime GetSpecialSlotRuntime(int slotIndex)
    {
        int i = 0;
        while (i < m_SpecialSlots.Count)
        {
            if (m_SpecialSlots[i] != null && m_SpecialSlots[i].m_SlotIndex == slotIndex)
            {
                return m_SpecialSlots[i];
            }
            i++;
        }

        return null;
    }

    private void OnThreatSpawnRequestFailed(SpawnThreatKind threatKind, int specialSlotIndex)
    {
        if (threatKind != SpawnThreatKind.Specials || specialSlotIndex < 0)
        {
            return;
        }

        SpecialSpawnSlotRuntime slot = GetSpecialSlotRuntime(specialSlotIndex);
        if (slot == null)
        {
            return;
        }

        slot.m_IsPendingSpawn = false;
        slot.m_IsOccupied = false;
        slot.m_ActiveTeam = null;
        slot.m_NextReadyTime = Time.time + Random.Range(
            m_SpecialSlotTimer.m_FailRetryRange.x,
            m_SpecialSlotTimer.m_FailRetryRange.y);
    }

    private void BeginSpecialSlotRespawnCooldown(int specialSlotIndex, AITeam clearedTeam)
    {
        if (specialSlotIndex < 0)
        {
            return;
        }

        SpecialSpawnSlotRuntime slot = GetSpecialSlotRuntime(specialSlotIndex);
        if (slot == null)
        {
            return;
        }

        if (slot.m_ActiveTeam != null && clearedTeam != null && slot.m_ActiveTeam != clearedTeam)
        {
            return;
        }

        slot.m_IsPendingSpawn = false;
        slot.m_IsOccupied = false;
        slot.m_ActiveTeam = null;
        slot.m_NextReadyTime = Time.time + Random.Range(
            m_SpecialSlotTimer.m_IntervalRange.x,
            m_SpecialSlotTimer.m_IntervalRange.y);
    }

    private void NotifyRuntimeTeamCleared(SpawnedThreatTeamRuntime runtime)
    {
        if (runtime == null)
        {
            return;
        }

        LevelSpawnPerception perception = GetPerception();
        if (perception != null)
        {
            perception.OnThreatTeamCleared(runtime.m_ThreatKind);
        }

        if (runtime.m_ThreatKind == SpawnThreatKind.Specials)
        {
            BeginSpecialSlotRespawnCooldown(runtime.m_SpecialSlotIndex, runtime.m_Team);
        }
    }

    private bool IsWandererCapReached()
    {
        int currentAlive = GetAliveTeamCountOfThreatKind(SpawnThreatKind.Wanderers);
        int desiredAlive = GetDesiredWandererAliveTeamCount();
        int hardCap = Mathf.Max(0, m_Wanderers.m_MaxAliveTeams);

        return currentAlive >= desiredAlive || currentAlive >= hardCap;
    }

    private Vector2 GetFarRecycleDistance(SpawnThreatKind kind)
    {
        if (kind == SpawnThreatKind.Wanderers)
        {
            return new Vector2(m_WandererRecycleDistanceToMech, m_WandererRecycleDistanceToTrain);
        }

        if (kind == SpawnThreatKind.Mobs)
        {
            return new Vector2(m_MobRecycleDistanceToMech, m_MobRecycleDistanceToTrain);
        }

        return new Vector2(m_SpecialRecycleDistanceToMech, m_SpecialRecycleDistanceToTrain);
    }

    private Vector3 GetRuntimeTeamCenter(SpawnedThreatTeamRuntime runtime)
    {
        return runtime.m_Team.GetTeamAverageCenter();
    }

    private void RecycleFarThreatTeams()
    {
        if (!m_EnableFarRecycle)
        {
            return;
        }

        Vector3 mechPos = GetMechPosition();
        Vector3 trainPos = GetTrainPosition();

        RecycleFarThreatTeamList(m_WandererTeams, mechPos, trainPos);
        RecycleFarThreatTeamList(m_MobTeams, mechPos, trainPos);
        RecycleFarThreatTeamList(m_SpecialTeams, mechPos, trainPos);
    }
    private void RecycleFarThreatTeamList(
    List<SpawnedThreatTeamRuntime> teamList,
    Vector3 mechPos,
    Vector3 trainPos)
    {
        int i = teamList.Count - 1;
        while (i >= 0)
        {
            SpawnedThreatTeamRuntime runtime = teamList[i];
            if (runtime == null || runtime.m_Team == null)
            {
                i--;
                continue;
            }

            if (Time.time - runtime.m_SpawnTime < m_FarRecycleGraceSeconds)
            {
                i--;
                continue;
            }

            Vector2 recycleDistance = GetFarRecycleDistance(runtime.m_ThreatKind);
            if (recycleDistance.x <= 0.0f || recycleDistance.y <= 0.0f)
            {
                i--;
                continue;
            }

            Vector3 teamPos = GetRuntimeTeamCenter(runtime);

            float distToMech = Vector3.Distance(teamPos, mechPos);
            float distToTrain = Vector3.Distance(teamPos, trainPos);

            bool tooFarFromMech = distToMech > recycleDistance.x;
            bool tooFarFromTrain = distToTrain > recycleDistance.y;

            if (!tooFarFromMech || !tooFarFromTrain)
            {
                i--;
                continue;
            }

            if (!TryRecycleRuntimeTeam(runtime.m_Team))
            {
                i--;
                continue;
            }

            LevelSpawnPerception perception = GetPerception();
            int remainCount = runtime.m_Team.GetMemberCount();
            if (remainCount > 0 && perception != null)
            {
                perception.OnEnemyDied(runtime.m_ThreatKind, remainCount);
            }

            NotifyRuntimeTeamCleared(runtime);
            teamList.RemoveAt(i);

            i--;
        }
    }
    protected virtual bool TryRecycleRuntimeTeam(AITeam aiTeam)
    {
        if (aiTeam == null)
        {
            return false;
        }

        aiTeam.Dead(false);
        return true;
    }

    private List<SpawnedThreatTeamRuntime> GetRuntimeTeamList(SpawnThreatKind kind)
    {
        if (kind == SpawnThreatKind.Wanderers)
        {
            return m_WandererTeams;
        }

        if (kind == SpawnThreatKind.Mobs)
        {
            return m_MobTeams;
        }

        return m_SpecialTeams;
    }

    public string GetPhase()
    {
        if(m_IsRunning == false)
        {
            return "NotStarted";
        }
        else
        {
            return LevelSpawnManager.Instance.GetDirectorPacing().GetCurrentPhase().ToString();
        }
    }
}