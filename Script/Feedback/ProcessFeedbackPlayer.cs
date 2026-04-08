//-----------------------------------
// 过程反馈播放器
//-----------------------------------
using System.Collections.Generic;
using UnityEngine;

public class ProcessFeedbackPlayer : MonoBehaviour
{
    [SerializeField]
    private List<ProcessFeedbackBase> m_Feedbacks = new List<ProcessFeedbackBase>();

    private FeedbackParam m_Param;
    private bool m_bPlaying = false;
    private float m_NormalizedTime = 0.0f;

    public void BeginProcess(FeedbackParam param)
    {
        m_Param = param;
        m_NormalizedTime = 0.0f;
        m_bPlaying = true;

        for (int i = 0; i < m_Feedbacks.Count; ++i)
        {
            if (m_Feedbacks[i] == null)
                continue;

            m_Feedbacks[i].SetParams(param, this);
            m_Feedbacks[i].BeginProcess();
        }
    }

    public void UpdateProcess(float normalizedTime)
    {
        if (!m_bPlaying)
            return;

        m_NormalizedTime = Mathf.Clamp01(normalizedTime);

        for (int i = 0; i < m_Feedbacks.Count; ++i)
        {
            if (m_Feedbacks[i] == null)
                continue;

            m_Feedbacks[i].UpdateProcess(m_NormalizedTime);
        }
    }

    public void CompleteProcess()
    {
        if (!m_bPlaying)
            return;

        for (int i = 0; i < m_Feedbacks.Count; ++i)
        {
            if (m_Feedbacks[i] == null)
                continue;

            m_Feedbacks[i].CompleteProcess();
        }

        m_bPlaying = false;
    }

    public void CancelProcess()
    {
        if (!m_bPlaying)
            return;

        for (int i = 0; i < m_Feedbacks.Count; ++i)
        {
            if (m_Feedbacks[i] == null)
                continue;

            m_Feedbacks[i].CancelProcess();
        }

        m_bPlaying = false;
    }
}