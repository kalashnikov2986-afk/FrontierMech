using FluffyUnderware.Curvy;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// HoverTrainSubSystem
//-----------------------------------
public class HoverTrainSubSystem : UnitSystemBase
{
    //-----------------------------------
    // Train Stop Reason
    //-----------------------------------
    public enum TrainStopReason
    {
        None,
        HoldCommand,
        ObjectiveStop,
        EscortOutOfRange,
        WaitingForNextSpline
    }

    //-----------------------------------
    // EscortSpeedState
    //-----------------------------------
    public enum EscortSpeedState
    {
        Halt,
        EscortSlow,
        TransitFast
    }

    class CarriageState
    {
        public Transform Transform;
        public float OffsetFromHead;
        public float DistanceInGlobal;
        public CurvySpline CurrentSpline;
        public float CurrentSplineOffset;
    }

    private TrainStopReason m_StopReason = TrainStopReason.HoldCommand;

    //-----------------------------------
    // Spline Move Core
    //-----------------------------------
    private CurvySpline m_Spline;
    private float m_SplineOffset = 0f;
    private float m_TotalDistance = 0f;
    private bool m_IsWaitingForNextSpline = false;

    private Transform m_Engine;
    private List<Transform> m_Carriages = new List<Transform>();
    private List<float> m_CarriageOffsets = new List<float>();
    private List<CarriageState> m_CarriageStates = new List<CarriageState>();

    private float m_TotalSplineCover = 0f;

    //-----------------------------------
    // Feedback / VFX
    //-----------------------------------
    private FeedbackPlayer m_PauseFeedback;
    private FeedbackPlayer m_ResumeFeedback;
    private FeedbackPlayer m_FlamePlayFeedback;
    private List<JetFlameControl> m_FlameVFXs;

    //-----------------------------------
    // Gates (Command / Blocker / Runtime)
    //-----------------------------------
    private bool m_CommandRunning = false;
    private bool m_BlockerRunning = true;
    private bool m_IsMoving = false;

    private ObjectiveStarterBase m_CurBlocker;
    private HoverTrainAttachment m_HoverTrainAttachment;

    //-----------------------------------
    // Hit Slow
    //-----------------------------------
    private float m_HitSlowPerHit = 0.67f;     // 一次命中直接打到约 1/3 速度
    private float m_HitSlowMax = 0.67f;        // 上限同样是 0.67
    private float m_HitSlowHalfLife = 0.75f;   // 恢复别太快
    private float m_HitSlowRecoverDelay = 1.25f; // 脱战后 1.25 秒开始恢复
    private float m_HitSlowBuffer = 0f;
    private float m_LastHitTime = -999f;
    private bool m_IsUnderAttackUI = false;

    //-----------------------------------
    // Escort Speed
    //-----------------------------------
    private EscortSpeedState m_EscortSpeedState = EscortSpeedState.Halt;
    private bool m_EscortMechNear = false;
    private bool m_EscortMechMounted = false;

    private float m_EscortSlowMultiplier = 0.35f;
    private float m_EscortFastMultiplier = 1.20f;

    private float m_SpeedMul_Current = 0f;
    private float m_SpeedMul_Target = 0f;
    private float m_SpeedMul_AccelPerSecond = 2.0f;
    private float m_SpeedMul_DecelPerSecond = 3.0f;

    private const float k_MoveEpsilon = 0.001f;


    //-----------------------------------
    // Train UI Runtime Event
    //-----------------------------------
    private bool m_TrainUIStateDirty = true;
    //private TrainUIRuntimeSnapshot m_LastTrainUIRuntimeSnapshot;

    //-----------------------------------
    // Unity Lifecycle
    //-----------------------------------
    protected override void OnPostUnitSystemAwake()
    {
        base.OnPostUnitSystemAwake();

        m_HoverTrainAttachment = GetUnitCore().gameObject.GetComponent<HoverTrainAttachment>();

        for (int i = 0; i < m_HoverTrainAttachment.m_TrainMoveDetectors.Count; ++i)
        {
            m_HoverTrainAttachment.m_TrainMoveDetectors[i].gameObject.SetActive(false);
        }

        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.DamageEvent, OnDamage);
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.DownedEvent, OnDown);
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.ReviveEvent, OnRevive);

        m_Spline = m_HoverTrainAttachment.m_Spline;
        m_Engine = m_HoverTrainAttachment.m_Engine;
        m_Carriages = m_HoverTrainAttachment.m_Carriages;

        m_PauseFeedback = m_HoverTrainAttachment.m_PauseFeedback;
        m_ResumeFeedback = m_HoverTrainAttachment.m_ResumeFeedback;
        m_FlamePlayFeedback = m_HoverTrainAttachment.m_FlamePlayFeedback;
        m_FlameVFXs = m_HoverTrainAttachment.m_FlameVFXs;

        m_TotalDistance = m_HoverTrainAttachment.m_InitialOffsetPos;

        for (int i = 0; i < m_HoverTrainAttachment.m_TurretSlots.Count; ++i)
        {
            LevelCombatLevelManager.Instance.AddTacticalSlot(m_HoverTrainAttachment.m_TurretSlots[i]);
        }
        LevelCombatLevelManager.Instance.AddTacticalSlot(m_HoverTrainAttachment.m_MechSlot);

        LevelUnitManager.Instance.SetHoverTrain(m_UnitCore);

        for (int i = 0; i < m_HoverTrainAttachment.m_TrainInteractables.Count; ++i)
        {
            m_HoverTrainAttachment.m_TrainInteractables[i].m_InteractCB += OnTrainEnteract;
        }
    }

    protected override void OnInitialize()
    {
        m_SplineOffset = 0f;

        InitCarriageOffsets();
        BuildCarriageStates();

        SetMoveDetectorsActive(true);

        GameMain.Instance.StartDelayedCall(1, () =>
        {
            UpdateTrainPos();
            BroadcastTrainUIRuntimeSnapshot(true);
        });
    }

    protected override void OnUninitialize()
    {
    }

    protected override void OnUnitSystemDestroy()
    {
        base.OnUnitSystemDestroy();

        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.DamageEvent, OnDamage);
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.DownedEvent, OnDown);
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.ReviveEvent, OnRevive);

        for (int i = 0; i < m_HoverTrainAttachment.m_TrainInteractables.Count; ++i)
        {
            m_HoverTrainAttachment.m_TrainInteractables[i].m_InteractCB -= OnTrainEnteract;
        }
    }

    //-----------------------------------
    // Event Handlers
    //-----------------------------------
    public void OnDamage(CustomEventData eventData)
    {
        DamageEventData dmg = eventData as DamageEventData;
        if (dmg == null)
        {
            return;
        }

        if (dmg.m_DmgToHP < 0 || dmg.m_DmgToShield < 0)
        {
            Debug.Log($"OnDamage {dmg.m_DmgToHP} / {dmg.m_DmgToShield}");

            m_HitSlowBuffer = Mathf.Min(m_HitSlowBuffer + m_HitSlowPerHit, m_HitSlowMax);
            m_LastHitTime = Time.time;

            m_IsUnderAttackUI = true;

            // 每次受击都重新广播一次 UI snapshot，
            // 这样 TrainStatusPanel.ApplyTrainSnapshot() 才会再次触发 PlayFlashScale()
            MarkTrainUIStateDirty();

            LevelUnitManager.Instance.OnTrainDamage(dmg.m_DmgInfo, dmg.m_DmgToHP, dmg.m_DmgToShield);
        }
    }

    public void OnDown(CustomEventData eventData)
    {
        LevelUIManager.Instance.m_CommonUI.m_SelfInformationPanel.ShowCountdownLocale("TrainDestroy", float.PositiveInfinity, GameConstants.SelfMissionFail); ;
        LevelUnitManager.Instance.OnTrainDown();
    }

    public void OnRevive(CustomEventData eventData)
    {
    }

    //-----------------------------------
    // Interaction (F)
    //-----------------------------------
    private void OnTrainEnteract(UnitCore core)
    {
        MountSystem mountSystem = core != null ? core.GetMountSystem() : null;
        if (mountSystem == null)
        {
            return;
        }

        bool willMount = !mountSystem.IsMounted();
        LevelCombatLevelManager.Instance.m_LevelCombatPlayerControl.MechMountToTrain(willMount);

        SetEscortMechMounted(willMount);

        Physics.SyncTransforms();
    }

    public void EnableInteract(bool b)
    {
        for (int i = 0; i < m_HoverTrainAttachment.m_TrainInteractables.Count; ++i)
        {
            m_HoverTrainAttachment.m_TrainInteractables[i].gameObject.SetActive(b);
        }

        if (b)
        {
            for (int i = 0; i < m_HoverTrainAttachment.m_TrainInteractables.Count; ++i)
            {
                m_HoverTrainAttachment.m_TrainInteractables[i].ResetInteract();
            }
        }
    }

    //-----------------------------------
    // Update Loop
    //-----------------------------------
    protected override void OnUnitSystemUpdate()
    {
        base.OnUnitSystemUpdate();

        if (LevelCombatLevelManager.Instance != null &&
            LevelCombatLevelManager.Instance.m_LevelCombatPhaseSwitcher.GetCurPhaseEnum() != CombatLevelPhase.Phase.GamePlayPhase)
        {
            return;
        }

        UpdateHitSlow();
        UpdateBlockerGate();

        bool allowMove = IsAllowedToMove();

        bool nearNow = false;
        if (!m_EscortMechMounted)
        {
            for (int i = 0; i < m_HoverTrainAttachment.m_TrainMoveDetectors.Count; ++i)
            {
                TrainMoveDetector detector = m_HoverTrainAttachment.m_TrainMoveDetectors[i];
                if (detector == null || !detector.isActiveAndEnabled)
                {
                    continue;
                }

                if (detector.IsWanderMechInArea())
                {
                    nearNow = true;
                    break;
                }
            }
        }

        if (m_EscortMechNear != nearNow)
        {
            m_EscortMechNear = nearNow;
            if(m_IsMoving)
                MarkTrainUIStateDirty();
        }

        EscortSpeedState newEscortSpeedState = ResolveEscortSpeedState();
        if (m_EscortSpeedState != newEscortSpeedState)
        {
            m_EscortSpeedState = newEscortSpeedState;
            if (m_IsMoving)
                MarkTrainUIStateDirty();
        }

        //GlobalDebugManager.Instance.SetInfo("TrainEscort_Mounted", m_EscortMechMounted.ToString());
        //GlobalDebugManager.Instance.SetInfo("TrainEscort_Near", m_EscortMechNear.ToString());
        //GlobalDebugManager.Instance.SetInfo("TrainEscort_State", m_EscortSpeedState.ToString());

        UpdateStopReason(m_EscortSpeedState);

        m_SpeedMul_Target = allowMove ? GetEscortSpeedMultiplier(m_EscortSpeedState) : 0f;

        UpdateSpeedMultiplierSmoothing();

        float speed = allowMove ? ComputeFinalSpeed(m_SpeedMul_Current) : 0f;

        bool shouldMoveNow = speed > k_MoveEpsilon;
        UpdateMovingState(shouldMoveNow);

        if (!m_IsMoving)
        {
            return;
        }

        StepDistance(speed);
        UpdateTrainPos();
    }
    protected override void OnUnitSystemLateUpdate()
    {
        base.OnUnitSystemLateUpdate();

        if (LevelCombatLevelManager.Instance != null &&
            LevelCombatLevelManager.Instance.m_LevelCombatPhaseSwitcher.GetCurPhaseEnum() != CombatLevelPhase.Phase.GamePlayPhase)
        {
            return;
        }

        BroadcastTrainUIRuntimeSnapshot(false);
    }

    //-----------------------------------
    // Gates / State
    //-----------------------------------
    private bool IsAllowedToMove()
    {
        if (m_IsWaitingForNextSpline)
        {
            return false;
        }
        if (!m_CommandRunning)
        {
            return false;
        }
        if (!m_BlockerRunning)
        {
            return false;
        }
        return true;
    }

    private void UpdateMovingState(bool shouldMoveNow)
    {
        if (shouldMoveNow && !m_IsMoving)
        {
            m_IsMoving = true;
            OnTrainResume();
            MarkTrainUIStateDirty();
        }
        else if (!shouldMoveNow && m_IsMoving)
        {
            m_IsMoving = false;
            OnTrainPause();
            MarkTrainUIStateDirty();
        }
    }

    private void UpdateBlockerGate()
    {
        if (m_CurBlocker == null)
        {
            return;
        }

        if (m_CurBlocker.IsPassable())
        {
            m_CurBlocker = null;
            m_BlockerRunning = true;
            EnableInteract(true);
            MarkTrainUIStateDirty();
        }
    }

    //-----------------------------------
    // Hit Slow
    //-----------------------------------
    private void UpdateHitSlow()
    {
        bool oldUnderAttack = m_IsUnderAttackUI;

        if (m_HitSlowBuffer > 0f)
        {
            if (Time.time - m_LastHitTime >= m_HitSlowRecoverDelay)
            {
                float halfLife = Mathf.Max(0.0001f, m_HitSlowHalfLife);
                float decay = Mathf.Exp(-Mathf.Log(2f) * Time.deltaTime / halfLife);
                m_HitSlowBuffer *= decay;

                if (m_HitSlowBuffer < 0.0001f)
                {
                    m_HitSlowBuffer = 0f;
                }
            }
        }

        bool underAttackNow = (Time.time - m_LastHitTime < m_HitSlowRecoverDelay) || (m_HitSlowBuffer > 0.0001f);
        if (oldUnderAttack != underAttackNow)
        {
            m_IsUnderAttackUI = underAttackNow;
            MarkTrainUIStateDirty();
        }
        else
        {
            m_IsUnderAttackUI = underAttackNow;
        }
    }

    private float GetHitSlowMultiplier()
    {
        return 1f - Mathf.Clamp01(m_HitSlowBuffer);
    }

    //-----------------------------------
    // Escort Speed
    //-----------------------------------
    public void SetEscortMechMounted(bool mounted)
    {
        if (m_EscortMechMounted == mounted)
        {
            return;
        }

        m_EscortMechMounted = mounted;
        m_EscortMechNear = false;

        for (int i = 0; i < m_HoverTrainAttachment.m_TrainMoveDetectors.Count; ++i)
        {
            TrainMoveDetector detector = m_HoverTrainAttachment.m_TrainMoveDetectors[i];
            if (detector == null)
            {
                continue;
            }

            detector.gameObject.SetActive(false);
            detector.gameObject.SetActive(true);
        }
        if(m_IsMoving)
            MarkTrainUIStateDirty();
    }

    public EscortSpeedState GetEscortSpeedState()
    {
        return m_EscortSpeedState;
    }

    private EscortSpeedState ResolveEscortSpeedState()
    {
        if (m_EscortMechMounted)
        {
            return EscortSpeedState.TransitFast;
        }
        if (m_EscortMechNear)
        {
            return EscortSpeedState.EscortSlow;
        }
        return EscortSpeedState.Halt;
    }

    private float GetEscortSpeedMultiplier(EscortSpeedState state)
    {
        if (state == EscortSpeedState.TransitFast)
        {
            return m_EscortFastMultiplier;
        }
        if (state == EscortSpeedState.EscortSlow)
        {
            return m_EscortSlowMultiplier;
        }
        return 0f;
    }

    private void UpdateSpeedMultiplierSmoothing()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f)
        {
            return;
        }

        float rate = (m_SpeedMul_Current < m_SpeedMul_Target) ? m_SpeedMul_AccelPerSecond : m_SpeedMul_DecelPerSecond;
        float maxDelta = rate * dt;

        m_SpeedMul_Current = Mathf.MoveTowards(m_SpeedMul_Current, m_SpeedMul_Target, maxDelta);
    }

    private float ComputeFinalSpeed(float escortMultiplierSmoothed)
    {
        float baseSpeed = GetUnitCore().GetBasicSystem().GetMoveSpeed();
        float hitMultiplier = GetHitSlowMultiplier();

        float finalMultiplier = escortMultiplierSmoothed * hitMultiplier;
        float speed = baseSpeed * finalMultiplier;

        GlobalDebugManager.Instance.SetInfo("TrainSpeedMul_Escort", escortMultiplierSmoothed.ToString("F2"));
        GlobalDebugManager.Instance.SetInfo("TrainSpeedMul_Hit", hitMultiplier.ToString("F2"));
        GlobalDebugManager.Instance.SetInfo("TrainSpeed_Final", speed.ToString("F2"));

        return speed;
    }

    //-----------------------------------
    // Distance Step / Spline End
    //-----------------------------------
    private void StepDistance(float speed)
    {
        m_TotalDistance += speed * Time.deltaTime;

        float localDistance = m_TotalDistance - m_SplineOffset;
        if (m_Spline != null && localDistance >= m_Spline.Length)
        {
            m_TotalDistance = m_SplineOffset + m_Spline.Length;
            m_IsWaitingForNextSpline = true;
            MarkTrainUIStateDirty();

            OnTrainStopAtSplineEnd();
        }
    }

    //-----------------------------------
    // Spline / Carriages
    //-----------------------------------
    public void ResetTrainSpline(float splineOffset, CurvySpline spline)
    {
        m_TotalDistance = splineOffset;
        m_TotalSplineCover = 0f;

        m_Spline = spline;
        m_SplineOffset = 0f;
        m_IsWaitingForNextSpline = false;

        InitCarriageOffsets();
        BuildCarriageStates();

        GameMain.Instance.StartDelayedCall(1, () =>
        {
            UpdateTrainPos();
            MarkTrainUIStateDirty();
        });
    }

    private void InitCarriageOffsets()
    {
        if (m_CarriageOffsets.Count != m_Carriages.Count)
        {
            m_CarriageOffsets.Clear();
            for (int i = 0; i < m_Carriages.Count; i++)
            {
                m_CarriageOffsets.Add(-m_Carriages[i].transform.localPosition.z);
            }
        }
    }

    private void BuildCarriageStates()
    {
        m_CarriageStates.Clear();

        for (int i = 0; i < m_Carriages.Count; i++)
        {
            float offset = m_CarriageOffsets[i];
            CarriageState state = new CarriageState();
            state.Transform = m_Carriages[i];
            state.OffsetFromHead = offset;
            state.DistanceInGlobal = m_TotalDistance - offset;
            state.CurrentSpline = m_Spline;
            state.CurrentSplineOffset = m_SplineOffset;
            m_CarriageStates.Add(state);
        }
    }

    private void UpdateTrainPos()
    {
        if (m_Spline == null)
        {
            return;
        }

        float headLocalDistance = m_TotalDistance - m_SplineOffset;

        if (Utility.TryGetTransformAtDistance(m_Spline, headLocalDistance, out Vector3 headPos, out Quaternion headRot, true))
        {
            m_UnitCore.GetAIMovementSystem().SetPosition(headPos);
            m_Engine.rotation = headRot;
        }

        for (int i = 0; i < m_CarriageStates.Count; i++)
        {
            CarriageState state = m_CarriageStates[i];
            if (state.CurrentSpline == null)
            {
                continue;
            }

            state.DistanceInGlobal = m_TotalDistance - state.OffsetFromHead;
            float distIntoSpline = state.DistanceInGlobal - state.CurrentSplineOffset;

            if (distIntoSpline >= state.CurrentSpline.Length)
            {
                state.CurrentSpline = m_Spline;
                state.CurrentSplineOffset = m_SplineOffset;
                distIntoSpline = state.DistanceInGlobal - state.CurrentSplineOffset;
            }

            float sampleDist = Mathf.Clamp(distIntoSpline, 0f, state.CurrentSpline.Length);

            if (Utility.TryGetTransformAtDistance(state.CurrentSpline, sampleDist, out Vector3 pos, out Quaternion rot, true))
            {
                state.Transform.SetPositionAndRotation(pos, rot);
            }
        }
    }

    //-----------------------------------
    // Commands
    //-----------------------------------
    public void SetTrainCommandRunning(bool running)
    {
        if (m_CommandRunning == running)
        {
            return;
        }

        m_CommandRunning = running;
        UpdateStopReason(m_EscortSpeedState);
        MarkTrainUIStateDirty();
    }

    public void ToggleTrainCommandRunning()
    {
        m_CommandRunning = !m_CommandRunning;
        UpdateStopReason(m_EscortSpeedState);
        MarkTrainUIStateDirty();
    }

    public bool IsCommandRunning()
    {
        return m_CommandRunning;
    }

    //-----------------------------------
    // Spline Switch
    //-----------------------------------
    public void PreSetNextSpline(CurvySpline newSpline)
    {
        m_HoverTrainAttachment.m_SplineNext = newSpline;
    }

    public void SetNextSpline(CurvySpline newSpline)
    {
        if (!m_IsWaitingForNextSpline || newSpline == null)
        {
            return;
        }

        m_SplineOffset = m_TotalDistance;
        if (m_Spline != null)
        {
            m_TotalSplineCover += m_Spline.Length;
        }

        m_Spline = newSpline;
        m_IsWaitingForNextSpline = false;
        MarkTrainUIStateDirty();

        UpdateTrainPos();
        OnTrainResumeFromNextSpline();
    }

    //-----------------------------------
    // Blocker
    //-----------------------------------
    public void SetCurrentBlocker(ObjectiveStarterBase trainBlockerTriggerBase)
    {
        m_CurBlocker = trainBlockerTriggerBase;
        m_BlockerRunning = false;
        MarkTrainUIStateDirty();
    }

    public bool CanTrainGo()
    {
        if (m_CurBlocker != null)
        {
            return m_CurBlocker.IsPassable();
        }
        return true;
    }

    //-----------------------------------
    // Misc Query
    //-----------------------------------
    public TrainStopReason GetStopReason()
    {
        return m_StopReason;
    }

    public float GetLocalSplineDistance()
    {
        return m_TotalDistance - m_SplineOffset;
    }

    public CurvySpline GetCurSpline()
    {
        return m_Spline;
    }

    public CurvySpline GetNextSpline()
    {
        return m_HoverTrainAttachment.m_SplineNext;
    }

    public float GetTrainCoverDistance()
    {
        return m_TotalDistance;
    }

    public float GetInitialOffset()
    {
        return m_HoverTrainAttachment.m_InitialOffsetPos;
    }

    public HoverTrainAttachment GetHoverTrainAttachment()
    {
        return m_HoverTrainAttachment;
    }
    public Transform GetCenter()
    {
        if (m_Carriages != null && m_Carriages.Count > 0)
        {
            return m_Carriages[0];
        }
        return m_UnitCore.transform;
    }

    public float GetCurrentTurretLoad()
    {
        float totalWeight = 0f;

        List<UnitCore> turrets = LevelUnitManager.Instance.GetTurrets();
        for (int i = 0; i < turrets.Count; i++)
        {
            UnitCore turret = turrets[i];
            if (turret == null)
            {
                continue;
            }

            LootBindSystem lbs = turret.GetLootBindSystem();
            float weight = lbs.GetMechDataInstance().GetStaticData().GetLootWeight();
            totalWeight += weight;
        }

        return totalWeight;
    }

    //-----------------------------------
    // Stop Reason
    //-----------------------------------
    private TrainStopReason ResolveStopReason(EscortSpeedState escortState)
    {
        if (m_IsWaitingForNextSpline)
        {
            return TrainStopReason.WaitingForNextSpline;
        }

        if (!m_CommandRunning)
        {
            return TrainStopReason.HoldCommand;
        }

        if (!m_BlockerRunning)
        {
            return TrainStopReason.ObjectiveStop;
        }

        if (escortState == EscortSpeedState.Halt)
        {
            return TrainStopReason.EscortOutOfRange;
        }

        return TrainStopReason.None;
    }

    private void UpdateStopReason(EscortSpeedState escortState)
    {
        TrainStopReason newReason = ResolveStopReason(escortState);
        if (m_StopReason == newReason)
        {
            return;
        }

        m_StopReason = newReason;
        GlobalDebugManager.Instance.SetInfo("TrainStopReason", m_StopReason.ToString());
        MarkTrainUIStateDirty();
    }

    //-----------------------------------
    // Feedback
    //-----------------------------------
    protected virtual void OnTrainPause()
    {
        m_PauseFeedback?.StartFeedback();
        StopFlameFX();

        Color indicatorColor = GameConstants.Instance.m_IndicatorHoldRedColor;
        float indicatorSpeed = m_HoverTrainAttachment.m_DecalPauseSpeed;

        if (m_StopReason == TrainStopReason.ObjectiveStop)
        {
            indicatorColor = GameConstants.Instance.m_IndicatorObjectiveOrangeColor;
        }
        else if (m_StopReason == TrainStopReason.EscortOutOfRange)
        {
            indicatorColor = GameConstants.Instance.m_IndicatorEscortFarAmberColor;
        }
        else if (m_StopReason == TrainStopReason.WaitingForNextSpline)
        {
            indicatorColor = GameConstants.Instance.m_IndicatorWaitingSplineColor;
        }
        else if (m_StopReason == TrainStopReason.HoldCommand)
        {
            indicatorColor = GameConstants.Instance.m_IndicatorHoldRedColor;
        }

        for (int i = 0; i < m_HoverTrainAttachment.m_DecalProjectorControllers.Count; ++i)
        {
            m_HoverTrainAttachment.m_DecalProjectorControllers[i].SetBaseColor(indicatorColor);
            m_HoverTrainAttachment.m_DecalProjectorControllers[i].SetSpeed(indicatorSpeed);
        }
    }

    protected virtual void OnTrainResume()
    {
        m_ResumeFeedback?.StartFeedback();
        PlayFlameFX();

        for (int i = 0; i < m_HoverTrainAttachment.m_DecalProjectorControllers.Count; ++i)
        {
            m_HoverTrainAttachment.m_DecalProjectorControllers[i].SetBaseColor(GameConstants.Instance.m_IndicatorMoveBlueColor);
            m_HoverTrainAttachment.m_DecalProjectorControllers[i].SetSpeed(m_HoverTrainAttachment.m_DecalResumeSpeed);
        }
    }

    protected virtual void OnTrainStopAtSplineEnd()
    {
        Debug.Log("Train reached the end of current spline and is waiting.");
        SetNextSpline(m_HoverTrainAttachment.m_SplineNext);
    }

    protected virtual void OnTrainResumeFromNextSpline()
    {
        Debug.Log("Train resumed on next spline.");
    }

    private void SetMoveDetectorsActive(bool active)
    {
        for (int i = 0; i < m_HoverTrainAttachment.m_TrainMoveDetectors.Count; ++i)
        {
            m_HoverTrainAttachment.m_TrainMoveDetectors[i].gameObject.SetActive(active);
        }
    }

    public void PlayFlameFX()
    {
        if (m_FlameVFXs == null)
        {
            return;
        }

        m_FlamePlayFeedback?.PlayFeedback(new FeedbackParam());

        for (int i = 0; i < m_FlameVFXs.Count; i++)
        {
            m_FlameVFXs[i]?.Play();
        }
    }

    public void StopFlameFX()
    {
        if (m_FlameVFXs == null)
        {
            return;
        }

        for (int i = 0; i < m_FlameVFXs.Count; i++)
        {
            m_FlameVFXs[i]?.Stop();
        }

        if (m_FlamePlayFeedback != null && m_FlamePlayFeedback.IsPlaying())
        {
            m_FlamePlayFeedback.Stop();
        }
    }


    //-----------------------------------
    // Train UI Runtime Event
    //-----------------------------------
    private void MarkTrainUIStateDirty()
    {
        m_TrainUIStateDirty = true;
    }

    private TrainUIRuntimeSnapshot BuildTrainUIRuntimeSnapshot()
    {
        TrainUIRuntimeSnapshot snapshot = new TrainUIRuntimeSnapshot();

        snapshot.m_CommandRunning = m_CommandRunning;
        snapshot.m_BlockerRunning = m_BlockerRunning;
        snapshot.m_IsMoving = m_IsMoving;
        snapshot.m_IsWaitingForNextSpline = m_IsWaitingForNextSpline;

        snapshot.m_EscortMechMounted = m_EscortMechMounted;
        snapshot.m_EscortMechNear = m_EscortMechNear;
        snapshot.m_EscortSpeedState = m_EscortSpeedState;

        snapshot.m_StopReason = m_StopReason;
        snapshot.m_IsUnderAttack = m_IsUnderAttackUI;

        return snapshot;
    }

    private void BroadcastTrainUIRuntimeSnapshot(bool force)
    {
        if (!force && !m_TrainUIStateDirty)
        {
            return;
        }

        m_TrainUIStateDirty = false;

        TrainUIRuntimeSnapshot snapshot = BuildTrainUIRuntimeSnapshot();
        //if (!force && snapshot.IsSameState(m_LastTrainUIRuntimeSnapshot))
        //{
        //    return;
        //}

        //m_LastTrainUIRuntimeSnapshot = snapshot.Clone();

        if (LevelEventManager.Instance == null)
        {
            return;
        }

        TrainUIStateEventData evt = new TrainUIStateEventData();
        evt.m_TrainUnit = m_UnitCore;
        evt.m_Snapshot = snapshot;

        m_UnitCore.GetEventSystem().Dispatch(CustomEventData.EventType.TrainUIStateEvent, evt);
    }
}