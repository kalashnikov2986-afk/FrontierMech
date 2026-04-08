using System.Collections.Generic;
using UnityEngine;

public class PositionPushBackFeedback : FeedbackBase
{
    [SerializeField]
    private List<Transform> m_Transforms;
    [SerializeField]
    private Vector3 m_Direction = Vector3.back; // Direction of push back
    //[SerializeField]
    //private float m_Distance = 1f; // Distance to push back
    [SerializeField]
    private AnimationCurve m_PositionCurve = AnimationCurve.Linear(0, 0, 1, 1);

    //private bool m_IsPushing = false;
    private Vector3[] m_OriginalPositions;
    public override FeedbackType GetFeedbackType()
    {
        return FeedbackType.PositionPushBackFeedback;
    }
    public override void StartFeedback()
    {
        if (m_bOnlyPlayerControlPlay && !m_FeedbackParams.m_bIsPlayerControl)
            return;
        if (m_bOnlyPlayerNotControlPlay && m_FeedbackParams.m_bIsPlayerControl)
            return;
        base.StartFeedback();
        m_OriginalPositions = new Vector3[m_Transforms.Count];
        for (int i = 0; i < m_Transforms.Count; i++)
        {
            m_OriginalPositions[i] = m_Transforms[i].position;
        }
        //m_IsPushing = true;
        m_TimeElapsed = -m_StartDelay; // Start with negative value to account for delay
        UpdateFeedback(0);

    }

    public override void StopFeedback()
    {
        //m_IsPushing = false;
        ResetPositions();
    }

    public override void UpdateFeedback(float dt)
    {/*
        if (!m_IsPushing) return;
        return;
        m_TimeElapsed += dt;
        if (m_TimeElapsed < 0) return; // Wait until the delay has passed

        float normalizedTime = m_TimeElapsed / m_Duration;
        float curveValue = m_PositionCurve.Evaluate(normalizedTime); // Evaluate the curve

        Vector3 dir = transform.TransformDirection(m_Direction);
        if (m_bUseShooterToTargetDirection)
            dir = m_FeedbackParams.m_ShooterToTargetDirection;

        Vector3 offset = dir.normalized * m_Distance * curveValue;
        if (m_bUseIntensity)
            offset = dir.normalized * m_Distance * curveValue * m_FeedbackParams.m_Intensity * m_IntensityScale;

        ApplyPosition(offset);

        // Stop the push back after the full duration
        if (m_TimeElapsed >= m_Duration)
        {
            m_TimeElapsed = 0f;
            m_IsPushing = false;
            ResetPositions();
        }*/
    }

    private void ApplyPosition(Vector3 offset)
    {
        for (int i = 0; i < m_Transforms.Count; ++i)
        {
            m_Transforms[i].position = m_OriginalPositions[i] + offset;
        }
    }

    private void ResetPositions()
    {
        for (int i = 0; i < m_Transforms.Count; ++i)
        {
            m_Transforms[i].position = m_OriginalPositions[i];
        }
    }
}
