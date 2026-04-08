using UnityEngine;

public class BulletTrailFeedback : FeedbackBase
{
    [FXPoolingDropdown]
    public string m_InstantBulletTrail;
    public float m_TrialDuration;

    public float m_Length = 50.0f;
    private bool m_bApplied = true;
    public override FeedbackType GetFeedbackType()
    {
        return FeedbackType.BulletTrailFeedback;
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
        //m_InstantBulletTrail.gameObject.SetActive(false);
    }

    public override void UpdateFeedback(float dt)
    {
        m_TimeElapsed += dt;
        if (m_bApplied) return;

       
        if (m_TimeElapsed < 0) return;

        if (m_TimeElapsed >= 0)
        {

            GameObject obj = FXPoolingManager.Instance.PlayEffect(m_InstantBulletTrail, transform.position, transform.rotation);
            InstantBulletTrail ibt = obj.GetComponent<InstantBulletTrail>();
            ibt.m_TrailDuration = m_TrialDuration;
            if (m_bUseIntensity)
            {
                ibt.ShowTrail(transform.position, transform.position + transform.forward * m_Length, m_IntensityScale);
            }
            else
            {
                ibt.ShowTrail(transform.position, transform.position + transform.forward * m_Length, 1.0f);
            }

            
            //m_InstantBulletTrail.gameObject.SetActive(true);
            //m_InstantBulletTrail.ShowTrail(transform.position, transform.position + transform.forward * 100.0f);
            m_bApplied = true;
        }
    }
}
