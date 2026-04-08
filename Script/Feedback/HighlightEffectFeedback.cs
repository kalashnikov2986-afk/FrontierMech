using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// HighlightEffectFeedback
//-----------------------------------
public class HighlightEffectFeedback : FeedbackBase
{
    [SerializeField]
    private HighlightPlus.HighlightEffect m_HighLight;

    [Header("Overlay")]
    [SerializeField]
    [Range(0.0f, 1.0f)]
    private float m_OverlayWeight = 1.0f;

    [SerializeField]
    [ColorUsage(true, true)]
    private Color m_OverlayColor = Color.white;

    private bool m_bApplied = true;

    public override FeedbackType GetFeedbackType()
    {
        return FeedbackType.HighlightEffectFeedback;
    }

    public override void StartFeedback()
    {
        if (m_bOnlyPlayerControlPlay && !m_FeedbackParams.m_bIsPlayerControl)
            return;
        if (m_bOnlyPlayerNotControlPlay && m_FeedbackParams.m_bIsPlayerControl)
            return;

        base.StartFeedback();

        if (m_HighLight == null)
            return;
        m_bApplied = false;
        m_TimeElapsed = -m_StartDelay;
        UpdateFeedback(0);
    }

    public override void StopFeedback()
    {
        RestoreOriginal();
    }

    public override void UpdateFeedback(float dt)
    {
        if (m_HighLight == null)
            return;

        m_TimeElapsed += dt;

        if (m_bApplied)
            return;

        if (m_TimeElapsed < 0.0f)
            return;

        // 立刻应用一次
        Apply();
        m_bApplied = true;
    }

    private void Apply()
    {
        // --- Overlay only ---
        // 如果你的版本字段名不同，改这里两行即可
        m_HighLight.overlay = m_OverlayWeight;
        m_HighLight.overlayColor = m_OverlayColor;

        // 如果你希望 overlay 持续 m_Duration 后恢复（而不是下一帧就结束），
        // 那就把 UpdateFeedback 改为在 m_Duration 结束时 RestoreOriginal。
        // 但你现在说“只改 overlay 权重开启”，我保持一次 Apply + 结束立即恢复由 StopFeedback/外部控制。
    }

    private void RestoreOriginal()
    {
        if (m_HighLight == null)
            return;
        // 恢复 overlay 原值
        m_HighLight.overlay = 0;
        m_HighLight.overlayColor = Color.black;
    }
}
