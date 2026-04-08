using UnityEngine;

public class AnimatorFeedback : FeedbackBase
{
    public enum ValueType
    {
        Int,
        Bool,
        Trigger,
    }
    [SerializeField]
    private Animator m_Animator;
    [SerializeField]
    private AnimatorNameID.ParamName m_ParamName;
    [SerializeField]
    private ValueType m_ParamType;
    [SerializeField]
    private int m_IntValue;
    [SerializeField]
    private bool m_BoolValue;

    private bool m_bApplied = true;
    public override FeedbackType GetFeedbackType()
    {
        return FeedbackType.AnimatorFeedback;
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
    }

    public override void UpdateFeedback(float dt)
    {
        m_TimeElapsed += dt;
        if (m_bApplied) return;
        if (m_TimeElapsed < 0) return;

        if (m_TimeElapsed >= 0)
        {
            if(m_ParamType == ValueType.Int)
            {
                if (m_Animator)
                    AnimatorSystemBase.PlayAnimInt(m_Animator, m_ParamName, m_IntValue);
            }
            else if (m_ParamType == ValueType.Bool)
            {
                if (m_Animator)
                    AnimatorSystemBase.PlayAnimBool(m_Animator, m_ParamName, m_BoolValue);
            }
            else if(m_ParamType == ValueType.Trigger)
            {
                if(m_Animator)
                    AnimatorSystemBase.PlayAnimTrigger(m_Animator, m_ParamName);
            }
            m_bApplied = true;
        }
    }

}
