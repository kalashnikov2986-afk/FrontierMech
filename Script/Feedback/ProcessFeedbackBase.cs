//-----------------------------------
// 过程反馈基类
//-----------------------------------
using UnityEngine;

public abstract class ProcessFeedbackBase : MonoBehaviour
{
    protected FeedbackParam m_FeedbackParams;
    protected ProcessFeedbackPlayer m_Parent;
    protected bool m_bPlaying = false;

    [SerializeField]
    protected bool m_bOnlyPlayerControlPlay = false;
    [SerializeField]
    protected bool m_bOnlyPlayerNotControlPlay = false;

    public void SetParams(FeedbackParam param, ProcessFeedbackPlayer player)
    {
        m_FeedbackParams = param;
        m_Parent = player;
    }

    public virtual void BeginProcess()
    {
        if (m_bOnlyPlayerControlPlay && !m_FeedbackParams.m_bIsPlayerControl)
            return;
        if (m_bOnlyPlayerNotControlPlay && m_FeedbackParams.m_bIsPlayerControl)
            return;

        m_bPlaying = true;
    }

    public virtual void UpdateProcess(float normalizedTime) { }

    public virtual void CompleteProcess()
    {
        m_bPlaying = false;
    }

    public virtual void CancelProcess()
    {
        m_bPlaying = false;
    }

    public bool IsPlaying()
    {
        return m_bPlaying;
    }
}