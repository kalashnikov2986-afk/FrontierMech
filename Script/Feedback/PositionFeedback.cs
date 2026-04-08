using System.Collections.Generic;
using UnityEngine;

public class PositionFeedback : FeedbackBase
{
    [SerializeField]
    private List<Transform> m_Transforms = new List<Transform>(); // Affected objects
    [SerializeField]
    private Vector3 m_Start = new Vector3(0, 0, 0); // Local offset to apply
    [SerializeField]
    private Vector3 m_End = new Vector3(0, 0, 0); // Local offset to apply

    [SerializeField]
    private AnimationCurve m_PositionCurve = AnimationCurve.Linear(0, 0, 1, 1); // Controls movement over time
    private List<Vector3> m_OriginalLocalPositions = new List<Vector3>();
    private bool m_bApplied = false;

    public override FeedbackType GetFeedbackType()
    {
        return FeedbackType.PositionPushBackFeedback; // Or add a new enum value if needed
    }

    public override void StartFeedback()
    {
        if (m_bOnlyPlayerControlPlay && !m_FeedbackParams.m_bIsPlayerControl)
            return;
        if (m_bOnlyPlayerNotControlPlay && m_FeedbackParams.m_bIsPlayerControl)
            return;

        m_OriginalLocalPositions.Clear();
        foreach (Transform t in m_Transforms)
        {
            if (t != null)
                m_OriginalLocalPositions.Add(t.localPosition);
            else
                m_OriginalLocalPositions.Add(Vector3.zero); // Fallback
        }
        base.StartFeedback();
        //UpdateFeedback(0);
        m_TimeElapsed = -m_StartDelay;
        m_bApplied = false;
    }

    public override void StopFeedback()
    {
        ResetPositions();
    }

    public override void UpdateFeedback(float dt)
    {
        m_TimeElapsed += dt;
        if (m_TimeElapsed < 0 || m_bApplied) return;

        float normalizedTime = Mathf.Clamp01(m_TimeElapsed / m_Duration);
        float eval = m_PositionCurve.Evaluate(normalizedTime);

        for (int i = 0; i < m_Transforms.Count; i++)
        {
            if (m_Transforms[i] != null)
                m_Transforms[i].localPosition = Vector3.Lerp(m_OriginalLocalPositions[i] + m_Start, m_OriginalLocalPositions[i] + m_End, eval);
        }

        if (normalizedTime >= 1f)
        {
            ResetPositions();
            m_bApplied = true;
        }
    }

    private void ResetPositions()
    {
        for (int i = 0; i < m_Transforms.Count; i++)
        {
            if (m_Transforms[i] != null)
                m_Transforms[i].localPosition = m_OriginalLocalPositions[i];
        }
    }
}
