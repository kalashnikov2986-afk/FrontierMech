using UnityEngine;
using UnityEngine.UIElements;

public class SFXFeedback : FeedbackBase
{
    [SerializeField]
    private AudioSource m_AudioSource;
    [SerializeField]
    private AudioClip m_SFXClip;
    [SerializeField]
    private bool m_bLoop;
    private bool m_bApplied = true;
    public override FeedbackType GetFeedbackType()
    {
        return FeedbackType.SFXFeedback;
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
        m_AudioSource.Stop();
    }

    public override void UpdateFeedback(float dt)
    {
        m_TimeElapsed += dt;
        if (m_bApplied) return;

       
        if (m_TimeElapsed < 0) return;

        if (m_TimeElapsed >= 0)
        {
            if(m_AudioSource)
            {
                if (m_bUseIntensity)
                {
                    if(m_bLoop)
                    {
                        m_AudioSource.clip = m_SFXClip;
                        m_AudioSource.loop = m_bLoop;
                        m_AudioSource.volume = m_IntensityScale;
                        m_AudioSource.Play();
                    }
                    else
                    {
                        m_AudioSource.PlayOneShot(m_SFXClip, m_IntensityScale);
                    }
                }
                else
                {
                    if (m_bLoop)
                    {
                        m_AudioSource.clip = m_SFXClip;
                        m_AudioSource.loop = m_bLoop;
                        m_AudioSource.volume = 1.0f;
                        m_AudioSource.Play();
                    }
                    else
                    {
                        m_AudioSource.PlayOneShot(m_SFXClip);
                    }
                }
                //if (m_FeedbackParams != null && m_FeedbackParams.m_bHasPoint)
                //{
                    //m_AudioSource.transform.position = m_FeedbackParams.m_Point;
                //    m_AudioSource.PlayOneShot(m_SFXClip);
                //}
                //else
                //{
                    //m_AudioSource.transform.position = transform.position;
                //    m_AudioSource.PlayOneShot(m_SFXClip);
                //}
            }
            else
            {
                if (m_FeedbackParams != null && m_FeedbackParams.m_bHasPoint)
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
            }
            
            m_bApplied = true;
        }
    }
}
