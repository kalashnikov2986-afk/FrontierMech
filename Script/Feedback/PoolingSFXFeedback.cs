using UnityEngine;

public class PoolingSFXFeedback : FeedbackBase
{
    [SerializeField]
    private AudioClip m_SFXClip;

    private bool m_bApplied = true;
    public override FeedbackType GetFeedbackType()
    {
        return FeedbackType.PoolingSFXFeedback;
    }
    public override void StartFeedback()
    {
        if (m_bOnlyPlayerControlPlay && !m_FeedbackParams.m_bIsPlayerControl)
            return;
        if (m_bOnlyPlayerNotControlPlay && m_FeedbackParams.m_bIsPlayerControl)
            return;
        base.StartFeedback();
        m_bApplied = false;
        m_TimeElapsed = -m_StartDelay; // Start with negative value to account for delay
        UpdateFeedback(0);
    }

    public override void StopFeedback()
    {
        m_bApplied = true;
    }

    public override void UpdateFeedback(float dt)
    {
        m_TimeElapsed += dt;
        if (m_bApplied) return;

        
        if (m_TimeElapsed < 0) return;

        if (m_TimeElapsed >= 0)
        {
            if (m_SFXClip == null)
            {
                m_bApplied = true;
                return;
            }
            if (m_bUsePoint && !m_bIngnorePosition)
            {
                if (m_bUseIntensity)
                {
                    GlobalAudioSourcePoolingManager.Instance.PlayAudio(m_SFXClip, m_FeedbackParams.m_Point, m_SFXClip.length, m_IntensityScale);
                }
                else
                {
                    GlobalAudioSourcePoolingManager.Instance.PlayAudio(m_SFXClip, m_FeedbackParams.m_Point, m_SFXClip.length);
                }
            }

            else
            {
                

                if (m_bUseIntensity)
                {
                    GlobalAudioSourcePoolingManager.Instance.PlayAudio(m_SFXClip, transform.position, m_SFXClip.length, m_IntensityScale);
                }
                else
                {
                    GlobalAudioSourcePoolingManager.Instance.PlayAudio(m_SFXClip, transform.position, m_SFXClip.length);
                }
            }
                
            m_bApplied = true;
        }
    }
}
