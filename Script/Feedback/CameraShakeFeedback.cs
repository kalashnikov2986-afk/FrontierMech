using UnityEngine;

//-----------------------------------
// CameraShakeFeedback (Update版 / Blendable思路)
// - 目标：多个同时shake不漂移/不持续倾斜
// - 做法：每个 feedback 自己记录“当前已施加贡献”
//        每帧只把“本帧目标贡献 - 上帧贡献”的差值加到相机上
//-----------------------------------
public class CameraShakeFeedback : FeedbackBase
{
    [Header("Movement Shake Settings")]
    [SerializeField] private Vector3 m_ShakeIntensity = new Vector3(0.1f, 0.1f, 0.1f);
    [SerializeField] private float m_Dur = 0.5f;
    [SerializeField] private int m_MovementCycles = 3;
    [SerializeField] private float m_RandomMovementMagnitude = 0.05f;

    [Header("Rotation Shake Settings")]
    [SerializeField] private bool m_bRotateShake = false;
    [SerializeField] private float m_RotationMagnitude = 30f;
    [SerializeField] private int m_RotationCycles = 3;
    [SerializeField] private float m_RandomRotationMagnitude = 5f;

    [Header("Shake Behavior Options")]
    [SerializeField] private bool m_bRandomMovement = true;
    [SerializeField] private bool m_bRandomRotation = true;
    [SerializeField] private Vector3 m_AxisMovementEnabled = new Vector3(1, 1, 1);
    [SerializeField] private Vector3 m_AxisRotationEnabled = new Vector3(1, 1, 1);

    private bool m_bApplied = true;
    private bool m_bStartedShake = false;

    private Transform m_CamPivot;

    private Vector3[] m_MoveCycleDeltas;
    private Vector3[] m_RotCycleDeltas;

    private float m_MoveTotalDuration = 0.0f;
    private float m_RotTotalDuration = 0.0f;
    private float m_TotalDuration = 0.0f;

    // 这一份 feedback 当前已经施加到相机上的“贡献”
    private Vector3 m_LastAppliedMove = Vector3.zero;
    private Vector3 m_LastAppliedRot = Vector3.zero;

    public override FeedbackType GetFeedbackType()
    {
        return FeedbackType.CameraShakeFeedback;
    }

    public override void StartFeedback()
    {
        if (m_bOnlyPlayerControlPlay && !m_FeedbackParams.m_bIsPlayerControl)
            return;
        if (m_bOnlyPlayerNotControlPlay && m_FeedbackParams.m_bIsPlayerControl)
            return;

        base.StartFeedback();

        // 重新播放前，先把自己残留的贡献清掉，避免偏移/倾斜累计
        RemoveCurrentContribution();

        m_bApplied = false;
        m_bStartedShake = false;
        m_TimeElapsed = -m_StartDelay;

        UpdateFeedback(0.0f);
    }

    public override void StopFeedback()
    {
        m_bApplied = true;
        RemoveCurrentContribution();
    }

    public override void UpdateFeedback(float dt)
    {
        m_TimeElapsed += dt;

        if (m_bApplied) return;
        if (m_FeedbackParams == null) return;
        if (m_TimeElapsed < 0.0f) return;

        if (!m_FeedbackParams.m_bIsPlayerControl)
        {
            m_bApplied = true;
            RemoveCurrentContribution();
            return;
        }

        if (!m_bStartedShake)
        {
            BeginShake();
            if (m_bApplied) return;
        }

        float shakeTime = m_TimeElapsed;

        Vector3 targetMove = EvaluateMoveOffset(shakeTime);
        Vector3 targetRot = EvaluateRotationOffset(shakeTime);

        ApplyMoveDelta(targetMove - m_LastAppliedMove);
        ApplyRotationDelta(targetRot - m_LastAppliedRot);

        m_LastAppliedMove = targetMove;
        m_LastAppliedRot = targetRot;

        if (shakeTime >= m_TotalDuration)
        {
            // 正常情况下此时 targetMove/targetRot 已经回到 0
            // 这里再清一次，确保绝不残留
            m_bApplied = true;
            RemoveCurrentContribution();
        }
    }

    private void BeginShake()
    {
        if (LevelCameraManager.Instance == null || LevelCameraManager.Instance.GetCamera() == null)
        {
            m_bApplied = true;
            return;
        }

        m_CamPivot = LevelCameraManager.Instance.GetCamera().transform;

        float intensityMul = 1.0f;
        if (m_bUseIntensity && m_FeedbackParams.m_bIntensity)
        {
            intensityMul = m_FeedbackParams.m_Intensity * m_IntensityScale;
        }

        BuildMoveCycles(intensityMul);
        BuildRotationCycles(intensityMul);

        m_MoveTotalDuration = Mathf.Max(0, m_MovementCycles) * Mathf.Max(0.0f, m_Dur);
        m_RotTotalDuration = m_bRotateShake ? Mathf.Max(0, m_RotationCycles) * Mathf.Max(0.0f, m_Dur) : 0.0f;
        m_TotalDuration = Mathf.Max(m_MoveTotalDuration, m_RotTotalDuration);

        m_LastAppliedMove = Vector3.zero;
        m_LastAppliedRot = Vector3.zero;
        m_bStartedShake = true;

        if (m_TotalDuration <= 0.0f)
        {
            m_bApplied = true;
            RemoveCurrentContribution();
        }
    }

    private void BuildMoveCycles(float intensityMul)
    {
        if (m_MovementCycles <= 0)
        {
            m_MoveCycleDeltas = null;
            return;
        }

        m_MoveCycleDeltas = new Vector3[m_MovementCycles];

        Vector3 baseMove = new Vector3(
            m_AxisMovementEnabled.x * m_ShakeIntensity.x,
            m_AxisMovementEnabled.y * m_ShakeIntensity.y,
            m_AxisMovementEnabled.z * m_ShakeIntensity.z
        ) * intensityMul;

        float moveRandomAmp = m_RandomMovementMagnitude * intensityMul;

        for (int i = 0; i < m_MovementCycles; i++)
        {
            Vector3 randMove = Vector3.zero;
            if (m_bRandomMovement && moveRandomAmp > 0.0f)
            {
                randMove = new Vector3(
                    Random.Range(-moveRandomAmp, moveRandomAmp) * m_AxisMovementEnabled.x,
                    Random.Range(-moveRandomAmp, moveRandomAmp) * m_AxisMovementEnabled.y,
                    Random.Range(-moveRandomAmp, moveRandomAmp) * m_AxisMovementEnabled.z
                );
            }

            m_MoveCycleDeltas[i] = baseMove + randMove;

            baseMove *= 0.2f;
            moveRandomAmp *= 0.2f;
        }
    }

    private void BuildRotationCycles(float intensityMul)
    {
        if (!m_bRotateShake || m_RotationCycles <= 0)
        {
            m_RotCycleDeltas = null;
            return;
        }

        m_RotCycleDeltas = new Vector3[m_RotationCycles];

        float baseRotAmp = m_RotationMagnitude * intensityMul;
        float randRotAmp = m_RandomRotationMagnitude * intensityMul;

        for (int i = 0; i < m_RotationCycles; i++)
        {
            Vector3 baseRot = new Vector3(
                m_AxisRotationEnabled.x * baseRotAmp,
                m_AxisRotationEnabled.y * baseRotAmp,
                m_AxisRotationEnabled.z * baseRotAmp
            );

            Vector3 randRot = Vector3.zero;
            if (m_bRandomRotation && randRotAmp > 0.0f)
            {
                randRot = new Vector3(
                    Random.Range(-randRotAmp, randRotAmp) * m_AxisRotationEnabled.x,
                    Random.Range(-randRotAmp, randRotAmp) * m_AxisRotationEnabled.y,
                    Random.Range(-randRotAmp, randRotAmp) * m_AxisRotationEnabled.z
                );
            }

            m_RotCycleDeltas[i] = baseRot + randRot;

            baseRotAmp *= 0.5f;
            randRotAmp *= 0.5f;
        }
    }

    private Vector3 EvaluateMoveOffset(float time)
    {
        if (m_MoveCycleDeltas == null || m_MoveCycleDeltas.Length == 0) return Vector3.zero;
        if (m_Dur <= 0.0f) return Vector3.zero;
        if (time < 0.0f || time >= m_MoveTotalDuration) return Vector3.zero;

        int cycleIndex = Mathf.Clamp((int)(time / m_Dur), 0, m_MoveCycleDeltas.Length - 1);
        float cycleTime = time - cycleIndex * m_Dur;

        return EvaluatePingPongOffset(m_MoveCycleDeltas[cycleIndex], cycleTime, m_Dur);
    }

    private Vector3 EvaluateRotationOffset(float time)
    {
        if (m_RotCycleDeltas == null || m_RotCycleDeltas.Length == 0) return Vector3.zero;
        if (m_Dur <= 0.0f) return Vector3.zero;
        if (time < 0.0f || time >= m_RotTotalDuration) return Vector3.zero;

        int cycleIndex = Mathf.Clamp((int)(time / m_Dur), 0, m_RotCycleDeltas.Length - 1);
        float cycleTime = time - cycleIndex * m_Dur;

        return EvaluatePingPongOffset(m_RotCycleDeltas[cycleIndex], cycleTime, m_Dur);
    }

    private Vector3 EvaluatePingPongOffset(Vector3 peakDelta, float cycleTime, float cycleDuration)
    {
        float half = cycleDuration * 0.5f;
        if (half <= 0.0f) return Vector3.zero;

        if (cycleTime <= half)
        {
            float t = Mathf.Clamp01(cycleTime / half);
            float eased = EaseInOutQuad(t);
            return Vector3.LerpUnclamped(Vector3.zero, peakDelta, eased);
        }
        else
        {
            float t = Mathf.Clamp01((cycleTime - half) / half);
            float eased = EaseInOutQuad(t);
            return Vector3.LerpUnclamped(peakDelta, Vector3.zero, eased);
        }
    }

    private float EaseInOutQuad(float t)
    {
        if (t < 0.5f)
        {
            return 2.0f * t * t;
        }

        float inv = -2.0f * t + 2.0f;
        return 1.0f - (inv * inv) * 0.5f;
    }

    private void ApplyMoveDelta(Vector3 delta)
    {
        if (m_CamPivot == null) return;
        if (delta == Vector3.zero) return;

        m_CamPivot.localPosition += delta;
    }

    private void ApplyRotationDelta(Vector3 deltaEuler)
    {
        if (m_CamPivot == null) return;
        if (deltaEuler == Vector3.zero) return;

        m_CamPivot.localRotation = m_CamPivot.localRotation * Quaternion.Euler(deltaEuler);
    }

    private void RemoveCurrentContribution()
    {
        if (m_CamPivot != null)
        {
            if (m_LastAppliedMove != Vector3.zero)
            {
                m_CamPivot.localPosition -= m_LastAppliedMove;
            }

            if (m_LastAppliedRot != Vector3.zero)
            {
                m_CamPivot.localRotation = m_CamPivot.localRotation * Quaternion.Euler(-m_LastAppliedRot);
            }
        }

        m_LastAppliedMove = Vector3.zero;
        m_LastAppliedRot = Vector3.zero;

        m_MoveCycleDeltas = null;
        m_RotCycleDeltas = null;

        m_MoveTotalDuration = 0.0f;
        m_RotTotalDuration = 0.0f;
        m_TotalDuration = 0.0f;

        m_bStartedShake = false;
    }
}