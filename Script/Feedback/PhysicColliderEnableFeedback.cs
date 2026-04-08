using System.Collections.Generic;
using UnityEngine;

public class PhysicColliderEnableFeedback : FeedbackBase
{
    [SerializeField]
    private List<Collider> m_Enables;
    [SerializeField]
    private List<Collider> m_Disables;
    private bool m_bApplied = true;
    public override FeedbackType GetFeedbackType()
    {
        return FeedbackType.PhysicColliderEnableFeedback;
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

    }

    public override void UpdateFeedback(float dt)
    {
        m_TimeElapsed += dt;
        if (m_TimeElapsed < 0 || m_bApplied) return; // Wait until the delay has passed

        float normalizedTime = (m_TimeElapsed / m_Duration);

        m_bApplied = true;

        for(int i = 0; i < m_Enables.Count; ++i)
        {
            m_Enables[i].enabled = true;
        }
        for (int i = 0; i < m_Disables.Count; ++i)
        {
            m_Disables[i].enabled = false;
        }
    }
}
