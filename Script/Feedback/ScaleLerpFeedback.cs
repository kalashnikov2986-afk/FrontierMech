using System.Collections.Generic;
using UnityEngine;

public class ScaleLerpFeedback : FeedbackBase
{
    [SerializeField]
    private List<Transform> m_Transforms;
    [SerializeField]
    private Vector3 m_StartScale = Vector3.one;
    [SerializeField]
    private Vector3 m_EndScale = Vector3.one * 1.5f;
    [SerializeField]
    private AnimationCurve m_ScaleCurve;
    [SerializeField]
    private bool m_KeepEnd = false;
    private bool m_IsScaling = false;
    public override FeedbackType GetFeedbackType()
    {
        return FeedbackType.ScaleFeedback;
    }
    public override void StartFeedback()
    {
        if (m_bOnlyPlayerControlPlay && !m_FeedbackParams.m_bIsPlayerControl)
            return;
        if (m_bOnlyPlayerNotControlPlay && m_FeedbackParams.m_bIsPlayerControl)
            return;
        base.StartFeedback();
        m_IsScaling = true;
        m_TimeElapsed = -m_StartDelay; // Start with negative value to account for delay
        UpdateFeedback(0);
    }

    public override void StopFeedback()
    {
        m_IsScaling = false;
        ResetScale();
    }

    public override void UpdateFeedback(float dt)
    {
        if (!m_IsScaling) return;

        m_TimeElapsed += dt;
        if (m_TimeElapsed < 0) return; // Wait until the delay has passed

        float normalizedTime = (m_TimeElapsed / m_Duration);
        float curveValue = m_ScaleCurve.Evaluate(normalizedTime); // Evaluate the curve
        Vector3 currentScale = Vector3.Lerp(m_StartScale, m_EndScale, curveValue);
        if (m_bUseIntensity)
            currentScale = currentScale * m_FeedbackParams.m_Intensity * m_IntensityScale;

        ApplyScale(currentScale);

        // Stop the scaling after the full duration
        if (m_TimeElapsed >= m_Duration)
        {
            m_TimeElapsed = 0f;
            m_IsScaling = false;
            if(m_KeepEnd)
                ApplyScale(m_EndScale);
            else
                ApplyScale(m_StartScale);
        }
    }

    private void ApplyScale(Vector3 scale)
    {
        foreach (Transform transform in m_Transforms)
        {
            transform.localScale = scale;
        }
    }

    private void ResetScale()
    {
        ApplyScale(m_StartScale);
    }
}
