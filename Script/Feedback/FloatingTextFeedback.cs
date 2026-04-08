using UnityEngine;

public class FloatingTextFeedback : FeedbackBase
{
    [FXPoolingDropdown]
    [SerializeField]
    private string m_FloatingTextEffectName;
    [SerializeField]
    private Vector3 m_Pos;

    private bool m_bApplied = true;
    [SerializeField]
    private Color m_NormalHitColor = Color.white;
    [SerializeField]
    private Color m_CriticalHitColor = Color.white;
    [SerializeField]
    private float m_RandomOffsetZ = 2.0f;
    [SerializeField]
    private bool m_bOverrideText = false;
    [SerializeField]
    private string m_OverrideText = "";
    [SerializeField]
    private bool m_bOverrideColor = false;
    [SerializeField]
    //[ColorUsage(true, true)] // Enable HDR and alpha
    private Color m_OverrideColor = Color.white;
    [SerializeField]
    private float m_FloatingTextDuration = 0.2f;
    public override FeedbackType GetFeedbackType()
    {
        return FeedbackType.FloatingTextFeedback;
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
            if(m_FeedbackParams.m_bIsHitByPlayer)
                LaunchFloatingText();
            m_bApplied = true;
        }
    }

    private void LaunchFloatingText()
    {
        GameObject floatingTextObj = FXPoolingManager.Instance.PlayEffect(m_FloatingTextEffectName, transform.TransformPoint(m_Pos), Quaternion.identity, m_FloatingTextDuration);
        if (floatingTextObj != null)
        {
            FloatingText floatingText = floatingTextObj.GetComponent<FloatingText>();
            floatingText.m_IntensityScale = m_IntensityScale;
            floatingText.m_bUseIntensity = m_bUseIntensity;
            floatingText.m_BuildInScale = m_BuildInScale;
            floatingText.m_Intensity = m_FeedbackParams.m_Intensity;
            floatingText.transform.position = transform.TransformPoint(m_Pos);
            floatingText.SetDuation(m_FloatingTextDuration);
            if (m_bUsePoint)
                floatingText.transform.position = m_FeedbackParams.m_Point;
            floatingText.transform.position += Random.insideUnitSphere * m_RandomOffsetZ * 2.0f;
            if (floatingText != null)
            {
                if(!m_bOverrideText)
                    floatingText.SetText(m_FeedbackParams.m_ValueInt.ToString("+0;-0"));
                else
                    floatingText.SetText(m_OverrideText);
                if (!m_bOverrideColor)
                {
                    if (m_FeedbackParams.m_DamageType != GameConstants.DamageType.Critical)
                        floatingText.SetColor(m_NormalHitColor);
                    else
                        floatingText.SetColor(m_CriticalHitColor);
                }
                else
                {
                    floatingText.SetColor(m_OverrideColor);
                }
                   
                floatingText.StartAnimation();
            }
        }
    }
}
