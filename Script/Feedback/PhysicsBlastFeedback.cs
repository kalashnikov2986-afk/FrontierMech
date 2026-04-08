using UnityEngine;
using System.Collections.Generic;

public class PhysicsBlastFeedback : FeedbackBase
{
    [SerializeField]
    private float m_BlastRadius = 5f; // Explosion radius
    [SerializeField]
    private float m_BlastForce = 10f; // Force of the explosion
    [SerializeField]
    private float m_UpwardModifier = 0.5f; // Adds an upward push
    [SerializeField]
    private LayerMask m_AffectedLayers; // Filter for affected objects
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
        if (m_bApplied || m_TimeElapsed < 0) return;

        ApplyBlastForce();
        m_bApplied = true;
    }

    private void ApplyBlastForce()
    {
        Vector3 explosionCenter = transform.position;
        if (m_FeedbackParams != null && m_FeedbackParams.m_bHasPoint)
        {
            explosionCenter = m_FeedbackParams.m_Point;
        }

        Collider[] colliders = Physics.OverlapSphere(explosionCenter, m_BlastRadius, m_AffectedLayers);
        foreach (Collider collider in colliders)
        {
            Rigidbody rb = collider.attachedRigidbody;
            if (rb != null)
            {
                float forceMultiplier = 1.0f;
                if (m_bUseIntensity && m_FeedbackParams.m_bIntensity)
                {
                    forceMultiplier = m_FeedbackParams.m_Intensity * m_IntensityScale;
                }

                rb.AddExplosionForce(m_BlastForce * forceMultiplier, explosionCenter, m_BlastRadius, m_UpwardModifier, ForceMode.Impulse);
            }
        }
    }
}
