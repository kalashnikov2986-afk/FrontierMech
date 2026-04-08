using UnityEngine;
using TMPro;

public class FloatingText : MonoBehaviour
{
    [SerializeField]
    private TextMeshPro m_TextMesh;
    //[SerializeField]
    //private TextMeshProUGUI m_TextMeshUI;
    [SerializeField]
    private AnimationCurve m_PositionCurve = AnimationCurve.Linear(0, 0, 1, 1);
    [SerializeField]
    private AnimationCurve m_ColorCurve = AnimationCurve.Linear(0, 1, 1, 0); // For transparency
    [SerializeField]
    private AnimationCurve m_ScaleCurve = AnimationCurve.Linear(0, 1, 1, 2);
    [SerializeField]
    private Vector3 m_StartOffset = Vector3.zero;
    [SerializeField]
    private Vector3 m_EndOffset = Vector3.up;
    [SerializeField]
    private float m_Duration = 1f;


    private Vector3 m_OriginalPosition;
    private Vector3 m_OriginalScale;
    private Color m_OriginalColor;
    private float m_TimeElapsed;
    private bool m_IsAnimating;
    public float m_IntensityScale;
    [SerializeField]
    public float m_BuildInScale = 1.0f;
    public bool m_bUseIntensity;
    public float m_Intensity;
    private Vector3 m_OriginalPositionUI;
    private Vector3 m_OriginalScaleUI;

    private void Awake()
    {
        m_OriginalPosition = m_TextMesh.rectTransform.localPosition;
        m_OriginalScale = m_TextMesh.rectTransform.localScale;

        //m_OriginalPositionUI = m_TextMeshUI.rectTransform.localPosition;
        //m_OriginalScaleUI = m_TextMeshUI.rectTransform.localScale;

        m_OriginalColor = m_TextMesh.color;
        m_TextMesh.text = "";


        //m_TextMeshUI.text = "";
    }

    public void SetColor(Color color)
    {
        m_OriginalColor = color;
    }

    public void StartAnimation()
    {
        m_IsAnimating = true;
        m_TimeElapsed = 0f;
        gameObject.SetActive(true);
    }

    private void Update()
    {
        if (!m_IsAnimating) return;

        m_TimeElapsed += Time.deltaTime;
        if (m_TimeElapsed >= m_Duration)
        {
            m_IsAnimating = false;
            ResetText();
            gameObject.SetActive(false); // Automatically recycles itself back to the pool
            return;
        }

        float normalizedTime = m_TimeElapsed / m_Duration;
        float positionValue = m_PositionCurve.Evaluate(normalizedTime);
        float colorValue = m_ColorCurve.Evaluate(normalizedTime);
        float scaleValue = m_ScaleCurve.Evaluate(normalizedTime);

        scaleValue = scaleValue * m_BuildInScale;
        if (m_bUseIntensity)
        {
            scaleValue = scaleValue * m_IntensityScale * m_Intensity * m_BuildInScale;
        }
        
        AnimateText(positionValue, colorValue, scaleValue);
    }

    private void AnimateText(float positionValue, float colorValue, float scaleValue)
    {
        // Update position
        m_TextMesh.rectTransform.localPosition = m_OriginalPosition + Vector3.Lerp(m_StartOffset, m_EndOffset, positionValue);
        //m_TextMeshUI.rectTransform.localPosition = m_OriginalPositionUI + Vector3.Lerp(m_StartOffset, m_EndOffset, positionValue);
        // Update color
        Color color = m_OriginalColor;
        color.a = colorValue;
        m_TextMesh.color = color;
        //m_TextMeshUI.faceColor = color;
        // Update scale
        m_TextMesh.rectTransform.localScale = m_OriginalScale * scaleValue;
        //m_TextMeshUI.rectTransform.localScale = m_OriginalScaleUI * scaleValue;

    }

    private void ResetText()
    {
        m_TextMesh.rectTransform.localPosition = m_OriginalPosition;
        m_TextMesh.rectTransform.localScale = m_OriginalScale;
        m_TextMesh.color = m_OriginalColor;
        m_TextMesh.text = "";

        //m_TextMeshUI.rectTransform.localPosition = m_OriginalPositionUI;
        //m_TextMeshUI.rectTransform.localScale = m_OriginalScaleUI;
        //m_TextMeshUI.color = m_OriginalColor;
        //m_TextMeshUI.text = "";
    }

    public void SetText(string text)
    {
        m_TextMesh.text = text;
        //m_TextMeshUI.text = text;
    }
    public void SetDuation(float duration)
    {
        m_Duration = duration;
    }
}
