using UnityEngine;
using DinoFracture;

public class FractureFeedback : FeedbackBase
{
    [SerializeField]
    private FractureGeometry m_FractureGeometry;
    [SerializeField]
    private float m_ForceFalloffRadius = 1.0f;
    private Vector3 m_FracPoint;
    private Vector3 m_FracNormal;
    [SerializeField]
    private float m_FixIntensity;
    [SerializeField]
    private float m_FracPower;
    private bool m_bFireFracture = false;
    private bool m_bApplied = true;
    public override FeedbackType GetFeedbackType()
    {
        return FeedbackType.FractureFeedback;
    }
    public override void StartFeedback()
    {
        if (m_bOnlyPlayerControlPlay && !m_FeedbackParams.m_bIsPlayerControl)
            return;
        if (m_bOnlyPlayerNotControlPlay && m_FeedbackParams.m_bIsPlayerControl)
            return;
        base.StartFeedback();
        if (!m_bFireFracture && m_FractureGeometry != null)
        {
            m_TimeElapsed = -m_StartDelay;
            m_bApplied = false;
        }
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
            ApplyFracture();
            m_bApplied = true;
        }
    }

    private void ApplyFracture()
    {
        if(m_bUseIntensity)
        {
            Frac(m_FeedbackParams.m_Point, m_FeedbackParams.m_ShooterToTargetDirection, m_IntensityScale * m_FeedbackParams.m_Intensity);
        }
        else
        {
            Frac(m_FeedbackParams.m_Point, m_FeedbackParams.m_ShooterToTargetDirection, m_FixIntensity);
        }
    }

    private void Frac(Vector3 Pos, Vector3 Normal, float Power)
    {
        if (!m_bFireFracture && m_FractureGeometry != null)
        {
            m_FracPoint = Pos;
            m_FracNormal = Normal;
            m_FracPower = Power;
            m_bFireFracture = true;

            Vector3 localPoint = transform.worldToLocalMatrix.MultiplyPoint(Pos);
            m_FractureGeometry.FractureType = FractureType.Shatter;
            m_FractureGeometry.Fracture(localPoint);
        }
    }

    public void OnFracture(OnFractureEventArgs args)
    {
        if (args.IsValid && (m_FractureGeometry == null || args.OriginalObject.gameObject == gameObject))
        {
            Vector3 thisImpulse = m_FracNormal * m_FracPower;

            for (int i = 0; i < args.FracturePiecesRootObject.transform.childCount; i++)
            {
                Transform piece = args.FracturePiecesRootObject.transform.GetChild(i);
                //piece.gameObject.layer = GameConstants.ObstacleLayerIndex;
                Rigidbody rb = piece.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    FractureFadeInGround ffi = piece.gameObject.AddComponent<FractureFadeInGround>();
                    float percentForce = FractureUtilities.GetFracturePieceRelativeMass(piece.gameObject);

                    if (m_ForceFalloffRadius > 0.0f)
                    {
                        float dist = (piece.position - m_FracPoint).magnitude;
                        percentForce *= Mathf.Clamp01(1.0f - (dist / m_ForceFalloffRadius));
                    }

                    rb.AddExplosionForce(m_FracPower, m_FeedbackParams.m_Point, 100.0f);

                    //rb.AddForce(thisImpulse * percentForce, ForceMode.Impulse);
                }
            }
        }
    }
}
