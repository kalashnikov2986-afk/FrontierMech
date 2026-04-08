//-----------------------------------
// ¹ý³Ì·´À¡ - Legacy Animation
//-----------------------------------
using UnityEngine;

public class ProcessLegacyAnimationFeedback : ProcessFeedbackBase
{
    [SerializeField]
    private Animation m_Animation;

    [SerializeField]
    private string m_AnimationName;

    [SerializeField]
    private bool m_bKeepFinalStateOnComplete = true;

    private AnimationState m_State;

    public override void BeginProcess()
    {
        base.BeginProcess();
        if (!m_bPlaying)
            return;

        if (m_Animation == null || string.IsNullOrEmpty(m_AnimationName))
        {
            m_bPlaying = false;
            return;
        }

        m_State = m_Animation[m_AnimationName];
        if (m_State == null)
        {
            m_bPlaying = false;
            return;
        }

        ApplyNormalizedTime(0.0f);
    }

    public override void UpdateProcess(float normalizedTime)
    {
        if (!m_bPlaying)
            return;

        ApplyNormalizedTime(normalizedTime);
    }

    public override void CompleteProcess()
    {
        if (!m_bPlaying)
            return;

        if (m_bKeepFinalStateOnComplete)
        {
            ApplyNormalizedTime(1.0f);
        }
        else
        {
            ApplyNormalizedTime(0.0f);
        }

        m_bPlaying = false;
    }

    public override void CancelProcess()
    {
        if (!m_bPlaying)
            return;

        ApplyNormalizedTime(0.0f);
        m_bPlaying = false;
    }

    private void ApplyNormalizedTime(float normalizedTime)
    {
        float t = Mathf.Clamp01(normalizedTime);

        m_State.enabled = true;
        m_State.weight = 1.0f;
        m_State.speed = 0.0f;
        m_State.normalizedTime = t;
        m_Animation.Sample();
        m_State.enabled = false;
    }
}