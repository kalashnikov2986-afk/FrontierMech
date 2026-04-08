using System.Collections.Generic;
using UnityEngine;
public class PlayUnitFeedbackFeedback : FeedbackBase
{
    public enum ValueType
    {
        Int,
        Bool,
        Trigger,
    }

    [SerializeField]
    private string m_ResName;
    private UnitAttachment m_UnitAttachment;
    private bool m_bApplied = true;
    public override FeedbackType GetFeedbackType()
    {
        return FeedbackType.UnitIndexPlayFeedback;
    }
    public override void StartFeedback()
    {
        if (m_bOnlyPlayerControlPlay && !m_FeedbackParams.m_bIsPlayerControl)
            return;
        if (m_bOnlyPlayerNotControlPlay && m_FeedbackParams.m_bIsPlayerControl)
            return;
        base.StartFeedback();

        UnitCore uc = Utility.FindComponentInParents<UnitCore>(transform, 15);
        m_UnitAttachment = uc.GetAttachment();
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
            PlayFeedbacks();
            m_bApplied = true;
        }
    }

    private void PlayFeedbacks()
    {
        FeedbackPlayer fb = m_UnitAttachment.m_FeedbackDictionary.GetGenericFeedbackPlayer(m_ResName);
        if (fb != null)
        {
            fb.PlayFeedback(new FeedbackParam());
        }
    }
}
