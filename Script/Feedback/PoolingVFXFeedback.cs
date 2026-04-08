using UnityEngine;
public class PoolingVFXFeedback : FeedbackBase
{
    [FXPoolingDropdown]
    [SerializeField]
    private string m_EffectName;
    private bool m_bApplied = true;
    [SerializeField]
    private Vector3 m_Position;
    [SerializeField]
    private Vector3 m_Direction;
    [SerializeField]
    private bool m_bUseDuration;

    public override FeedbackType GetFeedbackType()
    {
        return FeedbackType.PoolingVFXFeedback;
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
            PlayEffect();
            m_bApplied = true;
        }
    }

    private void PlayEffect()
    {
        Vector3 pos = transform.TransformPoint(m_Position);
        if (m_bUsePoint && !m_bIngnorePosition)
        {
            pos = m_FeedbackParams.m_Point;
        }
        Quaternion targetRotation = transform.rotation;
        //Vector3 dir = transform.TransformDirection(m_Direction);

        if(m_bUseShooterToTargetDirection)
            targetRotation = Quaternion.LookRotation(m_FeedbackParams.m_ShooterToTargetDirection);

        //else
        //{
        //if (dir.magnitude > 0.01f)
        //{
        //    targetRotation = Quaternion.LookRotation(dir);
        //}
        //}
        Transform parent = null;
        if(m_bUseBind && m_FeedbackParams.m_bBind)
        {
            parent = m_Parent.transform;
        }
        if(m_bUseDuration)
        {
            if (m_FeedbackParams.m_bDuration)
            {
                if (m_bUseIntensity)
                    FXPoolingManager.Instance.PlayEffect(m_EffectName, pos, targetRotation, m_FeedbackParams.m_Duration, parent, m_IntensityScale * m_FeedbackParams.m_Intensity);
                else
                    FXPoolingManager.Instance.PlayEffect(m_EffectName, pos, targetRotation, m_FeedbackParams.m_Duration, parent);

            }
            else
            {
                if (m_bUseIntensity)
                    FXPoolingManager.Instance.PlayEffect(m_EffectName, pos, targetRotation, m_Duration, parent, m_IntensityScale * m_FeedbackParams.m_Intensity);
                else
                    FXPoolingManager.Instance.PlayEffect(m_EffectName, pos, targetRotation, m_Duration, parent);

            }
        }
        else
        {
            if (m_bUseIntensity)
                FXPoolingManager.Instance.PlayEffect(m_EffectName, pos, targetRotation, 0, parent, m_IntensityScale * m_FeedbackParams.m_Intensity);
            else
                FXPoolingManager.Instance.PlayEffect(m_EffectName, pos, targetRotation, 0, parent);
        }
    }
}
