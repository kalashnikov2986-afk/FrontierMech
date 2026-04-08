using UnityEngine;

//--------------------------------
//  碎片碰撞后落地，然后消失
//--------------------------------
public class FractureFadeInGround : MonoBehaviour
{
    public float fadeDuration = 3f;          // Duration for the fade-out effect
    public float moveDuration = 3f;          // Duration for the downward movement
    public float moveDistance = 10f;         // How far to move in the -Y direction
    public float stationaryDelay = 1f;       // How long to wait before fading after becoming stationary
    public float velocityThreshold = 0.1f;   // Threshold to consider as "stationary"

    private Material m_Material;
    private Rigidbody m_Rigidbody;
    private Collider m_Collider;

    private bool m_HasDetectedStationary = false;
    private bool m_IsFading = false;

    private float m_StationaryTimer = 0.0f;
    private float m_FadeTimer = 0.0f;
    private float m_MoveTimer = 0.0f;

    private Vector3 m_StartPosition;
    private Vector3 m_TargetPosition;
    private Color m_StartColor;

    void Start()
    {
        m_Rigidbody = GetComponent<Rigidbody>();
        m_Material = GetComponent<Renderer>().material;
        m_Collider = GetComponent<Collider>();

        m_StartColor = m_Material.color;
    }

    void Update()
    {
        if (!m_IsFading)
        {
            UpdateStationaryCheck();
            return;
        }

        UpdateFadeAndMove();
    }

    private void UpdateStationaryCheck()
    {
        if (m_HasDetectedStationary)
        {
            m_StationaryTimer += Time.deltaTime;
            if (m_StationaryTimer >= stationaryDelay)
            {
                StartFadeOut();
            }
            return;
        }

        if (m_Rigidbody != null && m_Rigidbody.linearVelocity.magnitude < velocityThreshold)
        {
            m_HasDetectedStationary = true;
            m_StationaryTimer = 0.0f;
        }
    }

    private void StartFadeOut()
    {
        m_IsFading = true;

        m_FadeTimer = 0.0f;
        m_MoveTimer = 0.0f;

        m_StartPosition = transform.position;
        m_TargetPosition = m_StartPosition + Vector3.down * moveDistance;
        m_StartColor = m_Material.color;

        if (m_Rigidbody != null)
        {
            Destroy(m_Rigidbody);
            m_Rigidbody = null;
        }

        if (m_Collider != null)
        {
            Destroy(m_Collider);
            m_Collider = null;
        }
    }

    private void UpdateFadeAndMove()
    {
        if (moveDuration > 0.0f)
        {
            m_MoveTimer += Time.deltaTime;
            float moveT = Mathf.Clamp01(m_MoveTimer / moveDuration);
            transform.position = Vector3.Lerp(m_StartPosition, m_TargetPosition, moveT);
        }
        else
        {
            transform.position = m_TargetPosition;
        }

        if (fadeDuration > 0.0f)
        {
            m_FadeTimer += Time.deltaTime;
            float fadeT = Mathf.Clamp01(m_FadeTimer / fadeDuration);

            Color color = m_StartColor;
            color.a = Mathf.Lerp(m_StartColor.a, 0.0f, fadeT);
            m_Material.color = color;
        }
        else
        {
            Color color = m_StartColor;
            color.a = 0.0f;
            m_Material.color = color;
        }

        bool moveFinished = moveDuration <= 0.0f || m_MoveTimer >= moveDuration;
        bool fadeFinished = fadeDuration <= 0.0f || m_FadeTimer >= fadeDuration;

        if (moveFinished && fadeFinished)
        {
            Destroy(gameObject);
        }
    }
}