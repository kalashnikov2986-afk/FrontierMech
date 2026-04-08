using UnityEngine;

public class OspreyEngineRotator : MonoBehaviour
{
    [Tooltip("Transform of the engine part to rotate (local child)")]
    public Transform m_EngineTransform;

    [Tooltip("Transform of the aircraft root")]
    public Transform m_AircraftTransform;

    [Tooltip("Max tilt angle forward (degrees)")]
    public float m_ForwardAngle = 0f;

    [Tooltip("Tilt angle for hover (straight up)")]
    public float m_HoverAngle = 90f;

    [Tooltip("Tilt angle when flying backward")]
    public float m_BackwardAngle = 160f;

    [Tooltip("How fast engine rotates (degrees per second)")]
    public float m_RotationSpeed = 120f;

    [Tooltip("Smoothing factor (0 = instant, 1 = very smooth)")]
    [Range(0f, 1f)]
    public float m_SmoothFactor = 0.1f;

    private Vector3 m_LastPosition;
    private float m_TargetAngle;

    void Start()
    {
        if (m_AircraftTransform == null)
            m_AircraftTransform = transform.parent;

        m_LastPosition = m_AircraftTransform.position;
    }

    void Update()
    {
        if (m_EngineTransform == null || m_AircraftTransform == null)
            return;

        // Calculate velocity based on position difference
        Vector3 velocity = (m_AircraftTransform.position - m_LastPosition) / Time.deltaTime;
        m_LastPosition = m_AircraftTransform.position;

        // Convert world velocity to local aircraft space
        Vector3 localVelocity = m_AircraftTransform.InverseTransformDirection(velocity);

        float forwardSpeed = localVelocity.z;
        float verticalSpeed = localVelocity.y;
        //Debug.Log(forwardSpeed + " / " + verticalSpeed);

        // Decide target angle
        if (Mathf.Abs(verticalSpeed) > Mathf.Abs(forwardSpeed))
        {
            m_TargetAngle = m_HoverAngle;
        }
        else if (forwardSpeed > 1f)
        {
            m_TargetAngle = m_ForwardAngle;
        }
        else if (forwardSpeed < -1f)
        {
            m_TargetAngle = m_BackwardAngle;
        }
        else
        {
            m_TargetAngle = m_HoverAngle;
        }

        // Smooth rotation toward target
        Vector3 currentEuler = m_EngineTransform.localEulerAngles;
        float currentAngle = NormalizeAngle(currentEuler.x);
        float newAngle = Mathf.LerpAngle(currentAngle, m_TargetAngle, 1f - Mathf.Pow(m_SmoothFactor, Time.deltaTime * m_RotationSpeed));
        m_EngineTransform.localEulerAngles = new Vector3(newAngle, currentEuler.y, currentEuler.z);
    }

    private float NormalizeAngle(float angle)
    {
        angle %= 360f;
        return (angle > 180f) ? angle - 360f : angle;
    }
}
