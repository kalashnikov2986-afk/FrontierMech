using UnityEngine;

public class PhysicsFeedback : FeedbackBase
{
    [SerializeField]
    private Rigidbody m_Rigidbody;
    [SerializeField]
    private Vector3 m_ForceDirection = Vector3.forward;
    [SerializeField]
    private float m_ForceMagnitude = 1.0f;
    private Vector3 m_ForcePoint = Vector3.zero; // The point at which the force will be applied
    [SerializeField]
    private bool m_UseForcePoint = false; // Flag to indicate whether to use the force point
    [SerializeField]
    private Vector3 m_Torque = Vector3.zero;
    private bool m_bApplied = true;
    public override FeedbackType GetFeedbackType()
    {
        return FeedbackType.PhysicsFeedback;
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
            ApplyForce();
            m_bApplied = true;
        }
    }

    private void ApplyForce()
    {
        if (m_Rigidbody != null)
        {
            if(m_FeedbackParams.m_bHasPoint)
            {
                m_ForcePoint = m_FeedbackParams.m_Point;
            }
            if (m_FeedbackParams.m_bDirection)
            {
                m_ForceDirection = m_FeedbackParams.m_ShooterToTargetDirection;
            }
            if (m_FeedbackParams.m_bIntensity)
            {
                m_ForceMagnitude = m_ForceMagnitude * m_FeedbackParams.m_Intensity * m_IntensityScale;
            }
            
            Vector3 force = m_ForceDirection.normalized * m_ForceMagnitude;
            if (m_bUseIntensity)
                force = m_ForceDirection.normalized * m_FeedbackParams.m_Intensity * m_IntensityScale;
            if (m_UseForcePoint)
            {
                m_Rigidbody.AddRelativeTorque(m_Torque);
                m_Rigidbody.AddForceAtPosition(force, m_ForcePoint, ForceMode.Impulse);
            }
            else
            {
                m_Rigidbody.AddRelativeTorque(m_Torque);
                m_Rigidbody.AddForce(force, ForceMode.Impulse);
            }
        }
    }
}
