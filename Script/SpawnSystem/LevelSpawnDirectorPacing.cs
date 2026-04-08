using System;
using UnityEngine;

//-----------------------------------
// LevelSpawnDirectorPacing
// - 只做节奏层
// - 负责：
//   1. Pressure
//   2. 四阶段：BuildUp / SustainPeak / PeakFade / Relax
//   3. Forced Calm / Expiring Calm Window
//   4. ThreatKind / Intent 的阶段倍率
//
// - 不再负责“唯一全局刷怪时钟”
// - SpawnDirector 自己维护：
//   1. Wanderers 底噪补人口检查
//   2. Mob 独立 timer
//   3. Special Slot 独立 timer
//-----------------------------------
public class LevelSpawnDirectorPacing
{
    public enum DirectorPhase
    {
        BuildUp = 0,
        SustainPeak = 1,
        PeakFade = 2,
        Relax = 3,
    }

    [Header("Runtime")]
    private DirectorPhase m_CurrentPhase = DirectorPhase.BuildUp;
    private float m_CurrentPressure = 0.0f;
    private float m_PhaseElapsed = 0.0f;

    [Header("Pressure Tuning")]
    private float m_MaxPressure = 100.0f;
    private float m_AliveEnemyPressureWeight = 1.0f;
    private float m_MechDownPressureWeight = 1.0f;
    private float m_RecentDamageToMechWeight = 0.75f;
    private float m_RecentDamageToTrainWeight = 0.35f;
    private float m_EnemiesWeight = 2.20f;
    private float m_PressureRisePerSecond = 20.0f;
    private float m_PressureDecayPerSecond = 6.0f;
    private float m_CombatHotDecayPerSecond = 0.8f;
    private float m_PeakFadeDecayPerSecond = 4.0f;
    private float m_PeakFadePressureFloor = 0.0f;

    [Header("Phase Threshold / Duration")]
    private float m_BuildToPeakThreshold = 70.0f;
    private float m_PeakFadeToRelaxThreshold = 30.0f;
    private float m_SustainPeakDuration = 4.0f;
    private float m_RelaxDuration = 35.0f;

    [Header("Threat Kind Phase Scale - BuildUp")]
    private float m_BuildUpWanderersScale = 1.00f;
    private float m_BuildUpMobsScale = 0.20f;
    private float m_BuildUpSpecialsScale = 0.45f;

    [Header("Threat Kind Phase Scale - SustainPeak")]
    private float m_SustainPeakWanderersScale = 0.10f;
    private float m_SustainPeakMobsScale = 0.00f;
    private float m_SustainPeakSpecialsScale = 0.25f;

    [Header("Threat Kind Phase Scale - PeakFade")]
    private float m_PeakFadeWanderersScale = 0.10f;
    private float m_PeakFadeMobsScale = 0.0f;
    private float m_PeakFadeSpecialsScale = 0.10f;

    [Header("Threat Kind Phase Scale - Relax")]
    private float m_RelaxWanderersScale = 0.0f;
    private float m_RelaxMobsScale = 0.0f;
    private float m_RelaxSpecialsScale = 0.0f;

    [Header("Intent Weight Scale - BuildUp")]
    private float m_BuildUpFrontScale = 1.0f;
    private float m_BuildUpAmbushScale = 0.60f;
    private float m_BuildUpFlankScale = 0.85f;

    [Header("Intent Weight Scale - SustainPeak")]
    private float m_SustainPeakFrontScale = 0.80f;
    private float m_SustainPeakAmbushScale = 1.10f;
    private float m_SustainPeakFlankScale = 1.15f;

    [Header("Intent Weight Scale - PeakFade")]
    private float m_PeakFadeFrontScale = 0.25f;
    private float m_PeakFadeAmbushScale = 0.0f;
    private float m_PeakFadeFlankScale = 0.15f;

    [Header("Intent Weight Scale - Relax")]
    private float m_RelaxFrontScale = 0.0f;
    private float m_RelaxAmbushScale = 0.0f;
    private float m_RelaxFlankScale = 0.0f;

    [Header("Forced Calm Window")]
    private bool m_ForcedCalmActive = false;
    private float m_ForcedCalmGraceEndTime = 0.0f;
    private float m_ForcedCalmExpireTime = 0.0f;
    private float m_ForcedCalmPressureCap = 12.0f;
    private float m_ForcedCalmClampSpeed = 50.0f;
    private float m_ForcedCalmResumeDelayAfterGrace = 4.0f;

    private float m_LowMechHpPressureWeight = 24.0f;
    private float m_LowTrainHpPressureWeight = 16.0f;

    //-----------------------------------
    // Reset
    //-----------------------------------
    public void Reset()
    {
        m_CurrentPhase = DirectorPhase.BuildUp;
        m_CurrentPressure = 0.0f;
        m_PhaseElapsed = 0.0f;

        m_ForcedCalmActive = false;
        m_ForcedCalmGraceEndTime = 0.0f;
        m_ForcedCalmExpireTime = 0.0f;
        m_ForcedCalmPressureCap = 12.0f;
    }

    //-----------------------------------
    // Tick
    //-----------------------------------
    public void FrameTick(float dt, LevelSpawnPerception perception)
    {
        if (perception == null)
        {
            return;
        }

        m_PhaseElapsed += dt;

        UpdateForcedCalmState();
        UpdatePressure(dt, perception);
        UpdatePhase(perception);
    }

    public void IntervalTick(float interval, LevelSpawnPerception perception)
    {
        // 预留
    }
  
    //-----------------------------------
    // Pressure
    //-----------------------------------
    private void UpdatePressure(float dt, LevelSpawnPerception perception)
    {
        if (m_CurrentPhase == DirectorPhase.PeakFade)
        {
            float target = Mathf.Max(m_PeakFadePressureFloor, 0.0f);

            m_CurrentPressure = Mathf.MoveTowards(
                m_CurrentPressure,
                target,
                m_PeakFadeDecayPerSecond * dt);

            if (m_ForcedCalmActive)
            {
                float cap = GetCurrentForcedCalmPressureCap();
                if (m_CurrentPressure > cap)
                {
                    m_CurrentPressure = Mathf.MoveTowards(
                        m_CurrentPressure,
                        cap,
                        m_ForcedCalmClampSpeed * dt);
                }
            }

            return;
        }

        float targetPressure = 0.0f;

        targetPressure += perception.GetCurrentAliveEnemy() * m_AliveEnemyPressureWeight;
        targetPressure += perception.GetRecentDamageToMech() * m_RecentDamageToMechWeight;
        targetPressure += perception.GetRecentDamageToTrain() * m_RecentDamageToTrainWeight;
        targetPressure += perception.GetRecentMechDownPressure() * m_MechDownPressureWeight;


        float mechLowHpPressure = EvaluateLowHpPressure01(perception.GetCurrentMechHp01()) * m_LowMechHpPressureWeight;
        float trainLowHpPressure = EvaluateLowHpPressure01(perception.GetCurrentTrainHp01()) * m_LowTrainHpPressureWeight;

        targetPressure += mechLowHpPressure;
        targetPressure += trainLowHpPressure;

        int nearMech = perception.GetEnemiesNearMech();
        int nearTrain = perception.GetEnemiesNearTrain();

        targetPressure += (nearMech + nearTrain) * m_EnemiesWeight;

        targetPressure += perception.GetRecentKillPressure();
        targetPressure = Mathf.Clamp(targetPressure, 0.0f, m_MaxPressure);

        float moveSpeed = m_PressureRisePerSecond;
        if (targetPressure < m_CurrentPressure)
        {
            moveSpeed = perception.IsCombatHot()
                ? m_CombatHotDecayPerSecond
                : m_PressureDecayPerSecond;
        }

        m_CurrentPressure = Mathf.MoveTowards(
            m_CurrentPressure,
            targetPressure,
            moveSpeed * dt);

        if (m_ForcedCalmActive)
        {
            float cap = GetCurrentForcedCalmPressureCap();
            if (m_CurrentPressure > cap)
            {
                m_CurrentPressure = Mathf.MoveTowards(
                    m_CurrentPressure,
                    cap,
                    m_ForcedCalmClampSpeed * dt);
            }
        }
    }

    //-----------------------------------
    // Phase
    //-----------------------------------
    private void UpdatePhase(LevelSpawnPerception perception)
    {
        if (m_ForcedCalmActive)
        {
            if (IsInForcedCalmGrace())
            {
                if (m_CurrentPhase != DirectorPhase.Relax)
                {
                    EnterPhase(DirectorPhase.Relax);
                }

                return;
            }

            if (IsInForcedCalmExpire())
            {
                if (m_CurrentPhase == DirectorPhase.Relax &&
                    m_PhaseElapsed >= m_ForcedCalmResumeDelayAfterGrace)
                {
                    EnterPhase(DirectorPhase.BuildUp);
                }
            }
        }

        if (m_CurrentPhase == DirectorPhase.BuildUp)
        {
            if (m_CurrentPressure >= m_BuildToPeakThreshold)
            {
                EnterPhase(DirectorPhase.SustainPeak);
            }

            return;
        }

        if (m_CurrentPhase == DirectorPhase.SustainPeak)
        {
            if (m_PhaseElapsed >= m_SustainPeakDuration)
            {
                EnterPhase(DirectorPhase.PeakFade);
            }

            return;
        }

        if (m_CurrentPhase == DirectorPhase.PeakFade)
        {
            if (m_CurrentPressure <= m_PeakFadeToRelaxThreshold)// &&
                //!perception.IsCombatHot())
            {
                EnterPhase(DirectorPhase.Relax);
            }

            return;
        }

        if (m_CurrentPhase == DirectorPhase.Relax)
        {
            if (!m_ForcedCalmActive &&
                m_PhaseElapsed >= m_RelaxDuration)
            {
                EnterPhase(DirectorPhase.BuildUp);
            }
        }
    }

    private void EnterPhase(DirectorPhase phase)
    {
        if (m_CurrentPhase == phase)
        {
            return;
        }

        m_CurrentPhase = phase;
        m_PhaseElapsed = 0.0f;
    }

    //-----------------------------------
    // Forced Calm
    //-----------------------------------
    private void UpdateForcedCalmState()
    {
        if (!m_ForcedCalmActive)
        {
            return;
        }

        if (Time.time >= m_ForcedCalmExpireTime)
        {
            m_ForcedCalmActive = false;
            m_ForcedCalmGraceEndTime = 0.0f;
            m_ForcedCalmExpireTime = 0.0f;

            if (m_CurrentPhase == DirectorPhase.Relax)
            {
                EnterPhase(DirectorPhase.BuildUp);
            }
        }
    }

    public void RequestExpiringCalmWindow(
        float graceDuration,
        float totalDuration,
        float pressureCap)
    {
        if (totalDuration < graceDuration)
        {
            totalDuration = graceDuration;
        }

        m_ForcedCalmActive = true;
        m_ForcedCalmGraceEndTime = Time.time + graceDuration;
        m_ForcedCalmExpireTime = Time.time + totalDuration;
        m_ForcedCalmPressureCap = pressureCap;

        if (m_CurrentPressure > pressureCap)
        {
            m_CurrentPressure = pressureCap;
        }

        EnterPhase(DirectorPhase.Relax);
    }

    public void EndForcedCalmNow(bool enterBuildUp)
    {
        m_ForcedCalmActive = false;
        m_ForcedCalmGraceEndTime = 0.0f;
        m_ForcedCalmExpireTime = 0.0f;

        if (enterBuildUp)
        {
            EnterPhase(DirectorPhase.BuildUp);
        }
    }

    public bool IsForcedCalmActive()
    {
        return m_ForcedCalmActive;
    }

    public bool IsInForcedCalmGrace()
    {
        if (!m_ForcedCalmActive)
        {
            return false;
        }

        return Time.time < m_ForcedCalmGraceEndTime;
    }

    public bool IsInForcedCalmExpire()
    {
        if (!m_ForcedCalmActive)
        {
            return false;
        }

        return Time.time >= m_ForcedCalmGraceEndTime &&
               Time.time < m_ForcedCalmExpireTime;
    }

    private float GetCurrentForcedCalmPressureCap()
    {
        if (!m_ForcedCalmActive)
        {
            return m_MaxPressure;
        }

        if (IsInForcedCalmGrace())
        {
            return m_ForcedCalmPressureCap;
        }

        if (IsInForcedCalmExpire())
        {
            float progress = GetForcedCalmExpireProgress01();
            return Mathf.Lerp(
                m_ForcedCalmPressureCap,
                m_MaxPressure,
                progress);
        }

        return m_MaxPressure;
    }

    private float GetForcedCalmExpireProgress01()
    {
        if (!IsInForcedCalmExpire())
        {
            return 0.0f;
        }

        float expireDuration = m_ForcedCalmExpireTime - m_ForcedCalmGraceEndTime;
        if (expireDuration <= 0.01f)
        {
            return 1.0f;
        }

        float t = Time.time - m_ForcedCalmGraceEndTime;
        return Mathf.Clamp01(t / expireDuration);
    }

    //-----------------------------------
    // Output
    //-----------------------------------
    public DirectorPhase GetCurrentPhase()
    {
        return m_CurrentPhase;
    }

    public float GetCurrentPressure()
    {
        return m_CurrentPressure;
    }

    public float GetPhaseElapsed()
    {
        return m_PhaseElapsed;
    }

    //-----------------------------------
    // 预算倍率
    // - 给 SpawnDirector 的总 alive cap 使用
    //-----------------------------------
    public float GetThreatBudgetScale()
    {
        if (IsInForcedCalmGrace())
        {
            return 0.0f;
        }

        if (IsInForcedCalmExpire())
        {
            float progress = GetForcedCalmExpireProgress01();
            return Mathf.Lerp(0.20f, 0.55f, progress);
        }

        if (m_CurrentPhase == DirectorPhase.BuildUp)
        {
            return 1.0f;
        }

        if (m_CurrentPhase == DirectorPhase.SustainPeak)
        {
            return 0.85f;
        }

        if (m_CurrentPhase == DirectorPhase.PeakFade)
        {
            return 0.25f;
        }

        return 0.10f;
    }

    //-----------------------------------
    // 威胁类型的阶段倍率
    //-----------------------------------
    public float GetThreatKindPhaseScale(SpawnThreatKind kind)
    {
        if (IsInForcedCalmGrace())
        {
            return 0.0f;
        }

        if (IsInForcedCalmExpire())
        {
            if (kind == SpawnThreatKind.Wanderers)
            {
                return 0.25f;
            }

            if (kind == SpawnThreatKind.Mobs)
            {
                return 0.15f;
            }

            return 0.05f;
        }

        if (m_CurrentPhase == DirectorPhase.BuildUp)
        {
            if (kind == SpawnThreatKind.Wanderers)
            {
                return m_BuildUpWanderersScale;
            }

            if (kind == SpawnThreatKind.Mobs)
            {
                return m_BuildUpMobsScale;
            }

            return m_BuildUpSpecialsScale;
        }

        if (m_CurrentPhase == DirectorPhase.SustainPeak)
        {
            if (kind == SpawnThreatKind.Wanderers)
            {
                return m_SustainPeakWanderersScale;
            }

            if (kind == SpawnThreatKind.Mobs)
            {
                return m_SustainPeakMobsScale;
            }

            return m_SustainPeakSpecialsScale;
        }

        if (m_CurrentPhase == DirectorPhase.PeakFade)
        {
            if (kind == SpawnThreatKind.Wanderers)
            {
                return m_PeakFadeWanderersScale;
            }

            if (kind == SpawnThreatKind.Mobs)
            {
                return m_PeakFadeMobsScale;
            }

            return m_PeakFadeSpecialsScale;
        }

        if (kind == SpawnThreatKind.Wanderers)
        {
            return m_RelaxWanderersScale;
        }

        if (kind == SpawnThreatKind.Mobs)
        {
            return m_RelaxMobsScale;
        }

        return m_RelaxSpecialsScale;
    }

    //-----------------------------------
    // 意图的阶段倍率
    //-----------------------------------
    public float GetIntentWeightScale(SpawnIntent intent)
    {
        if (IsInForcedCalmGrace())
        {
            return 0.0f;
        }

        if (IsInForcedCalmExpire())
        {
            if (intent == SpawnIntent.FrontPressure)
            {
                return 0.35f;
            }

            if (intent == SpawnIntent.Ambush)
            {
                return 0.10f;
            }

            return 0.20f;
        }

        if (m_CurrentPhase == DirectorPhase.BuildUp)
        {
            if (intent == SpawnIntent.FrontPressure)
            {
                return m_BuildUpFrontScale;
            }

            if (intent == SpawnIntent.Ambush)
            {
                return m_BuildUpAmbushScale;
            }

            return m_BuildUpFlankScale;
        }

        if (m_CurrentPhase == DirectorPhase.SustainPeak)
        {
            if (intent == SpawnIntent.FrontPressure)
            {
                return m_SustainPeakFrontScale;
            }

            if (intent == SpawnIntent.Ambush)
            {
                return m_SustainPeakAmbushScale;
            }

            return m_SustainPeakFlankScale;
        }

        if (m_CurrentPhase == DirectorPhase.PeakFade)
        {
            if (intent == SpawnIntent.FrontPressure)
            {
                return m_PeakFadeFrontScale;
            }

            if (intent == SpawnIntent.Ambush)
            {
                return m_PeakFadeAmbushScale;
            }

            return m_PeakFadeFlankScale;
        }

        if (intent == SpawnIntent.FrontPressure)
        {
            return m_RelaxFrontScale;
        }

        if (intent == SpawnIntent.Ambush)
        {
            return m_RelaxAmbushScale;
        }

        return m_RelaxFlankScale;
    }

    //-----------------------------------
    // Debug Getter
    //-----------------------------------
    public float GetForcedCalmGraceRemain()
    {
        if (!IsInForcedCalmGrace())
        {
            return 0.0f;
        }

        return Mathf.Max(0.0f, m_ForcedCalmGraceEndTime - Time.time);
    }

    public float GetForcedCalmExpireRemain()
    {
        if (!m_ForcedCalmActive)
        {
            return 0.0f;
        }

        return Mathf.Max(0.0f, m_ForcedCalmExpireTime - Time.time);
    }

    public float GetForcedCalmExpireProgress()
    {
        return GetForcedCalmExpireProgress01();
    }

    //-----------------------------------
    // 兼容保留：
    // 这版不再有“唯一全局刷怪时钟”，
    // 但保留一个相位级别的节奏参考值，给调试/UI看趋势。
    //-----------------------------------
    public float GetSpawnIntervalScale()
    {
        if (IsInForcedCalmGrace())
        {
            return 999.0f;
        }

        if (IsInForcedCalmExpire())
        {
            float progress = GetForcedCalmExpireProgress01();
            return Mathf.Lerp(1.8f, 1.15f, progress);
        }

        if (m_CurrentPhase == DirectorPhase.BuildUp)
        {
            return 1.0f;
        }

        if (m_CurrentPhase == DirectorPhase.SustainPeak)
        {
            return 1.15f;
        }

        if (m_CurrentPhase == DirectorPhase.PeakFade)
        {
            return 999.0f;
        }

        return 999.0f;
    }
    private float EvaluateLowHpPressure01(float hp01)
    {
        if (hp01 >= 0.70f)
        {
            return 0.0f;
        }

        if (hp01 >= 0.40f)
        {
            return Mathf.InverseLerp(0.70f, 0.40f, hp01);
        }

        if (hp01 >= 0.20f)
        {
            return 1.0f + Mathf.InverseLerp(0.40f, 0.20f, hp01);
        }

        return 2.0f + Mathf.InverseLerp(0.20f, 0.0f, hp01);
    }
}