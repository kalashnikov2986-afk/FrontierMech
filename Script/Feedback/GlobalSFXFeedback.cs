using UnityEngine;

public class GlobalSFXFeedback : FeedbackBase
{
    [Header("Global SFX Settings")]
    [SerializeField] private string m_AudioName;
    //[SerializeField] private bool m_bLoop = false; // If your GlobalAudioManager supports looping
    [SerializeField] private float m_DefaultVolume = 1.0f;

    private bool m_bApplied = true;

    public override FeedbackType GetFeedbackType()
    {
        return FeedbackType.GlobalSFXFeedback; // or you can define a new FeedbackType if you want more precise type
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
        UpdateFeedback(0);
    }

    public override void StopFeedback()
    {
        m_bApplied = true;
        // Optional: You can add StopAudioByName if your GlobalAudioManager supports it
    }

    public override void UpdateFeedback(float dt)
    {
        m_TimeElapsed += dt;
        if (m_bApplied)
            return;

        if (m_TimeElapsed < 0)
            return;

        if (m_TimeElapsed >= 0)
        {
            if (!string.IsNullOrEmpty(m_AudioName))
            {
                if (GlobalAudioManager.Instance != null)
                {
                    float volume = m_DefaultVolume;

                    if (m_bUseIntensity)
                    {
                        volume *= m_IntensityScale;
                    }

                    GlobalAudioManager.Instance.PlayAudioByName(m_AudioName);
                    // If your PlayAudioByName doesn't take volume/loop, you might need to modify the manager slightly or just call PlayAudioByName(m_AudioName)
                }
                else
                {
                    Debug.LogWarning("GlobalSFXFeedback: GlobalAudioManager.Instance is null!");
                }
            }
            m_bApplied = true;
        }
    }
}
