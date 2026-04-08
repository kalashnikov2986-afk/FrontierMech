using UnityEngine;
//-----------------------------------
//×Óµ¯¹ì¼£
//-----------------------------------
[RequireComponent(typeof(LineRenderer))]
public class BulletTrail : MonoBehaviour
{
    public float trailDuration = 1f;
    private LineRenderer lineRenderer;
    private Color[] m_Colors = new Color[2];
    [SerializeField]
    private AnimationCurve ColorCurve = AnimationCurve.EaseInOut(0, 1, 1, 0);
    private float timer;
    private void Awake()
    {
        lineRenderer = GetComponent<LineRenderer>();
        lineRenderer.positionCount = 2;
        lineRenderer.material = new Material(Shader.Find("Sprites/Default"));
        m_Colors[0] = lineRenderer.startColor;
        m_Colors[1] = lineRenderer.endColor;
    }
    public void SetPositions(Vector3 start, Vector3 end)
    {
        lineRenderer.SetPosition(0, start);
        lineRenderer.SetPosition(1, end);
        gameObject.SetActive(true);
        if(trailDuration > 0f)
        {
            timer = trailDuration; // reset the timer whenever we set new positions
        }
        else
        {
            timer = Mathf.Infinity;
        }
    }
    private void Update()
    {
        if (trailDuration > 0)
        {
            timer -= Time.deltaTime;

            m_Colors[0] = lineRenderer.startColor;
            m_Colors[1] = lineRenderer.endColor;

            float rate = 1.0f - (timer / trailDuration);
            float alpha = ColorCurve.Evaluate(rate);
            m_Colors[0].a = alpha;
            m_Colors[1].a = alpha;
            lineRenderer.startColor = m_Colors[0];
            lineRenderer.endColor = m_Colors[1];
            if (timer <= 0)
            {
                // deactivate the bullet trail when it's no longer needed
                gameObject.SetActive(false);
            }
        }
        else
        {
            m_Colors[0].a = 1.0f;
            m_Colors[1].a = 1.0f;
            lineRenderer.startColor = m_Colors[0];
            lineRenderer.endColor = m_Colors[1];
        }
    }
}