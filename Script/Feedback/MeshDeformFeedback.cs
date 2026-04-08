using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MeshDeformFeedback : FeedbackBase
{
    [SerializeField]
    private RMD_Deformation m_Deformation;
    [SerializeField]
    private float m_Impulse = 10f;
    [SerializeField]
    private Vector3 m_ContactPoint;
    [SerializeField]
    private Vector3 m_ContactNormal;
    [SerializeField]
    private float m_DeformRadius = 1.0f;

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
            ApplyDeformation();
            m_bApplied = true;
        }
    }

    private void ApplyDeformation()
    {
        if (m_Deformation != null)
        {
            m_ContactPoint = m_FeedbackParams.m_Point;
            m_ContactNormal = m_FeedbackParams.m_ShooterToTargetDirection;

            if(m_bUseIntensity)
            {
                m_Deformation.OnCollisionEnterPointDmg(m_ContactPoint, m_ContactNormal, m_DeformRadius, m_FeedbackParams.m_Intensity * m_IntensityScale);
            }
            else
            {
                m_Deformation.OnCollisionEnterPointDmg(m_ContactPoint, m_ContactNormal, m_DeformRadius, m_Impulse);
            }
        }
    }
}
