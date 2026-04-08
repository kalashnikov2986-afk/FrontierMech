//-----------------------------------
// ScreenEffectFeedback (Once)
//-----------------------------------
using UnityEngine;

public class ScreenEffectFeedback : FeedbackBase
{
    [Header("Screen Effect Settings")]
    [SerializeField] private ScreenEffectType m_ScreenEffectType = ScreenEffectType.Skill;

    [Header("Timing")]
    [SerializeField] private float m_EffectDuration = 0.35f;
    [SerializeField] private bool m_bAutoStop = true; // true: duration到就淡出；false: duration=0无限显示直到StopFeedback/ForceStop

    [Header("Visual")]
    [SerializeField] private Color m_Color = new Color(1f, 1f, 1f, 1f);
    [SerializeField, Range(0f, 1f)] private float m_TargetAlpha = 0.25f;
    [SerializeField] private float m_FadeIn = 0.06f;
    [SerializeField] private float m_FadeOut = 0.12f;

    [Header("Behavior")]
    [SerializeField] private bool m_bStopOnDisable = false; // 一次性通常不需要；无限模式可以打开

    private bool m_bApplied = false;

    public override FeedbackType GetFeedbackType()
    {
        return FeedbackType.ScreenEffectFeedback;
    }

    public override void StartFeedback()
    {
        base.StartFeedback();

        m_bApplied = false;
        m_TimeElapsed = -m_StartDelay;
    }

    public override void StopFeedback()
    {
        // 注意：你的 FeedbackPlayer 默认不 Stop()，所以这个函数不一定在播放结束时触发
        // 这里只用于“无限模式手动关”或对象Disable兜底
        ScreenEffectPanel panel = TryGetPanel();
        if (panel != null)
            panel.ForceStop(m_ScreenEffectType);
    }

    public override void UpdateFeedback(float dt)
    {
        if (m_bApplied)
            return;

        m_TimeElapsed += dt;
        if (m_TimeElapsed < 0f)
            return;

        ScreenEffectPanel panel = TryGetPanel();
        if (panel != null)
        {
            float duration = m_bAutoStop ? Mathf.Max(0f, m_EffectDuration) : 0f;
            panel.PlayOnce(m_ScreenEffectType, duration, m_FadeIn, m_FadeOut, m_TargetAlpha, m_Color);
        }

        m_bApplied = true;
    }

    private void OnDisable()
    {
        if (!m_bStopOnDisable)
            return;

        StopFeedback();
    }

    private ScreenEffectPanel TryGetPanel()
    {
        if (LevelUIManager.Instance == null)
            return null;
        if (LevelUIManager.Instance.m_CombatUI == null)
            return null;

        return LevelUIManager.Instance.m_CombatUI.m_ScreenEffectPanel;
    }
}
