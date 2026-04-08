using UnityEngine;

//-----------------------------------
// ConformHeightOffsetFeedback
// - 驱动 PerRendererConformHeightOffset
// - 固定从 Start 到 End
//-----------------------------------
public class ConformHeightOffsetFeedback : FeedbackBase
{
    [SerializeField]
    private PerRendererConformHeightOffset m_Target;

    [SerializeField]
    private float m_StartOffset = 0f;

    [SerializeField]
    private float m_EndOffset = 0f;

    [SerializeField]
    private AnimationCurve m_Curve = AnimationCurve.Linear(0, 0, 1, 1);

    private bool m_bApplied = true;
    private float m_CurDuration = 0.0f;

    public override FeedbackType GetFeedbackType()
    {
        return FeedbackType.HighlightEffectFeedback;
    }

    public override void StartFeedback()
    {
        if (m_bOnlyPlayerControlPlay && !m_FeedbackParams.m_bIsPlayerControl)
            return;

        if (m_bOnlyPlayerNotControlPlay && m_FeedbackParams.m_bIsPlayerControl)
            return;

        base.StartFeedback();

        if (m_Target == null)
        {
            m_bApplied = true;
            return;
        }

        m_CurDuration = m_FeedbackParams != null && m_FeedbackParams.m_bDuration
            ? m_FeedbackParams.m_Duration
            : m_Duration;

        m_Target.SetConformHeightOffsetValue(m_StartOffset);

        m_TimeElapsed = -m_StartDelay;
        m_bApplied = false;
    }

    public override void StopFeedback()
    {
        if (m_Target != null)
        {
            m_Target.SetConformHeightOffsetValue(m_EndOffset);
        }

        m_bApplied = true;
    }

    public override void UpdateFeedback(float dt)
    {
        if (m_bApplied)
            return;

        m_TimeElapsed += dt;
        if (m_TimeElapsed < 0)
            return;

        float duration = Mathf.Max(0.0001f, m_CurDuration);
        float normalizedTime = Mathf.Clamp01(m_TimeElapsed / duration);
        float eval = m_Curve.Evaluate(normalizedTime);

        float value = eval;

        if (m_Target != null)
        {
            m_Target.SetConformHeightOffsetValue(value);
        }

        if (normalizedTime >= 1.0f)
        {
            m_Target.SetConformHeightOffsetValue(m_EndOffset);
            m_bApplied = true;
        }
    }
}