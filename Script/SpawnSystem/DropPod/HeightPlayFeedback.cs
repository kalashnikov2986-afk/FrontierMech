using UnityEngine;

public class HeightPlayFeedback : MonoBehaviour
{
    public FeedbackPlayer m_HeightLower;
    public FeedbackPlayer m_HeightHigher;
    public float m_Height = 10.0f;

    [Tooltip("Height difference to ground to trigger feedback.")]
    public float m_Threshold = 0.2f;

    [Tooltip("Cooldown time between triggering feedback (seconds).")]
    public float m_Cooldown = 1.0f;

    private enum HeightTriggerState
    {
        None,
        LowerTriggered,
        HigherTriggered
    }

    private HeightTriggerState m_LastTriggerState = HeightTriggerState.HigherTriggered;
    private float m_LastTriggerTime = -Mathf.Infinity;

    void Update()
    {
        float groundHeight = Utility.CheckGroundHeight(transform.position);
        float delta = transform.position.y - m_Height - groundHeight;

        // Cooldown check
        if (Time.time - m_LastTriggerTime < m_Cooldown)
            return;

        if (delta > m_Threshold && m_LastTriggerState != HeightTriggerState.HigherTriggered)
        {
            m_HeightHigher?.PlayFeedback(new FeedbackParam());
            m_LastTriggerState = HeightTriggerState.HigherTriggered;
            m_LastTriggerTime = Time.time;
        }
        else if (delta < -m_Threshold && m_LastTriggerState != HeightTriggerState.LowerTriggered)
        {
            m_HeightLower?.PlayFeedback(new FeedbackParam());
            m_LastTriggerState = HeightTriggerState.LowerTriggered;
            m_LastTriggerTime = Time.time;
        }
        else if (Mathf.Abs(delta) <= m_Threshold)
        {
            // Reset trigger state when back within threshold
            m_LastTriggerState = HeightTriggerState.None;
        }
    }
}