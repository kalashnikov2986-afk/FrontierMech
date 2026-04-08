using System.Collections.Generic;
using UnityEngine;
public class ResetConditionFeedback : FeedbackBase
{
    [SerializeField]
    private List<ConditionBase> m_Conditions;
    private bool m_bApplied = true;

    public override FeedbackType GetFeedbackType()
    {
        return FeedbackType.ResetConditionFeedback;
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
            for (int i = 0; i < m_Conditions.Count; i++)
            {
                m_Conditions[i].ResetCondition();
            }
            m_bApplied = true;
        }
    }

 
}
