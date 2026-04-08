//-----------------------------------
// ScreenFadeFeedback (Once)
//-----------------------------------
using UnityEngine;

public class ScreenFadeFeedback : FeedbackBase
{
    public enum ScreenFadeMode
    {
        FadeToBlack,
        FadeFromBlack,
        FadeThroughBlack,
    }

    [Header("Screen Fade Settings")]
    [SerializeField] private ScreenFadeMode m_FadeMode = ScreenFadeMode.FadeThroughBlack;

    [Header("Timing")]
    [SerializeField] private float m_FadeDuration = 0.25f;
    [SerializeField] private float m_BlackHoldTime = 0.05f;

    private bool m_bApplied = false;

    public override FeedbackType GetFeedbackType()
    {
        return FeedbackType.ScreenFadeFeedback;
    }

    public override void StartFeedback()
    {
        m_bApplied = false;

        // 注意：你现在 FeedbackBase.StartFeedback() 里的 return
        // 不会阻止子类后续继续执行，所以这里自己挡一次更稳
        if (m_bOnlyPlayerControlPlay && !m_FeedbackParams.m_bIsPlayerControl)
        {
            m_bApplied = true;
            return;
        }

        if (m_bOnlyPlayerNotControlPlay && m_FeedbackParams.m_bIsPlayerControl)
        {
            m_bApplied = true;
            return;
        }

        base.StartFeedback();
        m_TimeElapsed = -m_StartDelay;
    }

    public override void UpdateFeedback(float dt)
    {
        if (m_bApplied)
            return;

        m_TimeElapsed += dt;
        if (m_TimeElapsed < 0f)
            return;

        ScreenFadePanel panel = TryGetPanel();
        if (panel != null)
        {
            float fadeDuration = Mathf.Max(0f, m_FadeDuration);
            float blackHoldTime = Mathf.Max(0f, m_BlackHoldTime);

            switch (m_FadeMode)
            {
                case ScreenFadeMode.FadeToBlack:
                    panel.FadeToBlack(fadeDuration);
                    break;

                case ScreenFadeMode.FadeFromBlack:
                    panel.FadeFromBlack(fadeDuration);
                    break;

                case ScreenFadeMode.FadeThroughBlack:
                    panel.FadeThroughBlack(fadeDuration, blackHoldTime, fadeDuration);
                    break;
            }
        }

        m_bApplied = true;
    }

    private ScreenFadePanel TryGetPanel()
    {
        if (LevelUIManager.Instance == null)
            return null;
        if (LevelUIManager.Instance.m_CombatUI == null)
            return null;

        return LevelUIManager.Instance.m_CommonUI.m_ScreenFaderPanel;
    }
}