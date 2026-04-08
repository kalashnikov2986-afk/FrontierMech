using System.Collections.Generic;
using UnityEngine;

public class DestroyFeedback : FeedbackBase
{
    [SerializeField]
    private List<GameObject> m_DestroyObjects;

    private bool m_bApplied = true;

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
    public override FeedbackType GetFeedbackType()
    {
        return FeedbackType.DestroyFeedback;
    }
    public override void UpdateFeedback(float dt)
    {
        m_TimeElapsed += dt;
        if (m_bApplied) return;

        
        if (m_TimeElapsed < 0) return;

        if (m_TimeElapsed >= 0)
        {
            for(int i = 0; i < m_DestroyObjects.Count; i++)
            {
                Destroy(m_DestroyObjects[i]);
            }
            
            m_bApplied = true;
        }
    }
}
