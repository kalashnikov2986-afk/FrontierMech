using UnityEngine;

public class ScreenEffectToggleFeedback : FeedbackBase
{
    [Header("Screen Effect Settings")]
    //[SerializeField] private ScreenEffectType m_ScreenEffectType = ScreenEffectType.SkillActivate;
    [SerializeField] private bool m_bOn = true; // Public On/Off switch

    //private bool m_bIsEffectPlaying = false;

    public override FeedbackType GetFeedbackType()
    {
        return FeedbackType.ScreenEffectToggleFeedback; // Or define a new type ScreenEffectToggleFeedback if you prefer
    }

    public override void StartFeedback()
    {
        if (m_bOnlyPlayerControlPlay && !m_FeedbackParams.m_bIsPlayerControl)
            return;
        if (m_bOnlyPlayerNotControlPlay && m_FeedbackParams.m_bIsPlayerControl)
            return;

        base.StartFeedback();

        if (LevelUIManager.Instance != null)
        {
            if (m_bOn)
            {
               // LevelUIManager.Instance.m_CombatUI.m_CombatUIScreenEffect.StartScreenEffect(m_ScreenEffectType, 0f); // 0 duration = infinite
                //m_bIsEffectPlaying = true;
            }
            else
            {
                //LevelUIManager.Instance.m_CombatUI.m_CombatUIScreenEffect.StopScreenEffect(m_ScreenEffectType);
                //m_bIsEffectPlaying = false;
            }
        }
    }

    public override void StopFeedback()
    {
        //if (LevelUIManager.Instance.m_CombatUI.m_CombatUIScreenEffect != null && m_bIsEffectPlaying)
        {
            //LevelUIManager.Instance.m_CombatUI.m_CombatUIScreenEffect.StopScreenEffect(m_ScreenEffectType);
            //m_bIsEffectPlaying = false;
        }
    }
}
