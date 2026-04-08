//-----------------------------------
// 过程反馈 - 循环音效
//-----------------------------------
using UnityEngine;

public class ProcessLoopingSFXFeedback : ProcessFeedbackBase
{
    [SerializeField]
    private AudioClip m_SFXClip;

    [SerializeField]
    protected float m_IntensityScale = 1.0f;
    [SerializeField]
    protected bool m_bUseIntensity = false;
    [SerializeField]
    protected bool m_bUsePoint = false;
    [SerializeField]
    protected bool m_bIngnorePosition = false;

    [SerializeField]
    private bool m_bStopOnComplete = true;

    private AudioSource m_PlayingSource;

    public override void BeginProcess()
    {
        base.BeginProcess();
        if (!m_bPlaying)
            return;

        if (m_SFXClip == null)
        {
            m_bPlaying = false;
            return;
        }

        Vector3 playPos = transform.position;
        if (m_bUsePoint && !m_bIngnorePosition)
        {
            playPos = m_FeedbackParams.m_Point;
        }

        if (m_bUseIntensity)
        {
            m_PlayingSource = GlobalAudioSourcePoolingManager.Instance.PlayAudio(m_SFXClip, playPos, m_SFXClip.length, m_IntensityScale);
        }
        else
        {
            m_PlayingSource = GlobalAudioSourcePoolingManager.Instance.PlayAudio(m_SFXClip, playPos, m_SFXClip.length);
        }
    }

    public override void UpdateProcess(float normalizedTime)
    {
        if (!m_bPlaying)
            return;

        if (m_PlayingSource == null)
            return;

        if (m_bIngnorePosition)
            return;

        if (m_bUsePoint)
        {
            m_PlayingSource.transform.position = m_FeedbackParams.m_Point;
        }
        else
        {
            m_PlayingSource.transform.position = transform.position;
        }
    }

    public override void CompleteProcess()
    {
        if (!m_bPlaying)
            return;

        if (m_bStopOnComplete)
        {
            StopLoopAudio();
        }

        m_bPlaying = false;
    }

    public override void CancelProcess()
    {
        if (!m_bPlaying)
            return;

        StopLoopAudio();
        m_bPlaying = false;
    }

    private void StopLoopAudio()
    {
        if (m_PlayingSource == null)
            return;

        GlobalAudioSourcePoolingManager.Instance.StopAudio(m_PlayingSource);
        m_PlayingSource = null;
    }
}