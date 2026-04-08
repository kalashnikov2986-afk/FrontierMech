//-----------------------------------
// LegacyAnimationFeedback
// 功能：播放指定的 Legacy Animation，并设置播放速度
//-----------------------------------
using UnityEngine;

public class LegacyAnimationFeedback : FeedbackBase
{
    [SerializeField]
    private Animation m_Animation;

    [SerializeField]
    private string m_AnimationName;

    [SerializeField]
    private float m_PlaySpeed = 1.0f;

    private bool m_bApplied = true;

    public override FeedbackType GetFeedbackType()
    {
        return FeedbackType.LegacyAnimationFeedback;
    }

    public override void StartFeedback()
    {
        if (m_bOnlyPlayerControlPlay && !m_FeedbackParams.m_bIsPlayerControl)
            return;
        if (m_bOnlyPlayerNotControlPlay && m_FeedbackParams.m_bIsPlayerControl)
            return;

        base.StartFeedback();
        m_bApplied = false;
        m_TimeElapsed = -m_StartDelay;
        UpdateFeedback(0.0f);
    }

    public override void StopFeedback()
    {
        m_bApplied = true;
    }

    public override void UpdateFeedback(float dt)
    {
        m_TimeElapsed += dt;

        if (m_bApplied)
            return;

        if (m_TimeElapsed < 0.0f)
            return;

        if (m_Animation != null && !string.IsNullOrEmpty(m_AnimationName))
        {
            AnimationState state = m_Animation[m_AnimationName];
            if (state != null)
            {
                state.speed = m_PlaySpeed;
                m_Animation.Play(m_AnimationName);
            }
        }

        m_bApplied = true;
    }
}