using UnityEngine;
using UnityEngine.UI;

//-----------------------------------
// PulsingDot (极简 + 可调振幅)
// - 内外共用频率 + 共用振幅
// - 外部传入插值 T(0~1)：控制基准大小与透明度
// - 内环放大 ⇄ 外环缩小
//-----------------------------------
public class PulsingDot : MonoBehaviour
{
    [Header("Targets")]
    [SerializeField] private RectTransform m_InnerDot;
    [SerializeField] private RectTransform m_OuterRing;
    [SerializeField] private Graphic m_InnerImage;
    [SerializeField] private Graphic m_OuterImage;

    [Header("Bases (Lerp by T)")]
    [SerializeField] private float m_OuterBaseMin = 0.9f;
    [SerializeField] private float m_OuterBaseMax = 1.4f;
    [SerializeField] private float m_InnerBaseMin = 0.8f;
    [SerializeField] private float m_InnerBaseMax = 1.0f;

    [Header("Alpha (Lerp by T)")]
    [SerializeField, Range(0f, 1f)] private float m_AlphaMin = 0.5f;
    [SerializeField, Range(0f, 1f)] private float m_AlphaMax = 1.0f;

    [Header("Animation Settings")]
    [SerializeField, Min(0.01f)] private float m_Frequency = 1.2f;   // 频率 Hz
    [SerializeField, Range(0f, 1f)] private float m_Amplitude = 0.18f; // 呼吸振幅（越大呼吸越明显）
    [SerializeField] private bool m_UseUnscaledTime = true;
    [SerializeField] private bool m_PlayOnEnable = true;

    [Header("Runtime Interpolant (由外部驱动)")]
    [SerializeField, Range(0f, 1f)] private float m_T = 0f;

    private bool m_IsPlaying = false;
    private float m_Phase = 0f;

    private void Awake()
    {
        if (m_InnerImage == null && m_InnerDot != null)
            m_InnerImage = m_InnerDot.GetComponent<Graphic>();
        if (m_OuterImage == null && m_OuterRing != null)
            m_OuterImage = m_OuterRing.GetComponent<Graphic>();
    }

    private void OnEnable()
    {
        m_Phase = 0f;
        m_IsPlaying = m_PlayOnEnable;
        ApplyOnce();
    }

    private void Update()
    {
        if (!m_IsPlaying || m_InnerDot == null || m_OuterRing == null) return;

        float dt = m_UseUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        if (dt <= 0f) return;

        // 正弦相位推进
        m_Phase += dt * m_Frequency;
        if (m_Phase >= 1f) m_Phase -= Mathf.Floor(m_Phase);
        float s = Mathf.Sin(m_Phase * 2f * Mathf.PI);

        // 基准插值
        float innerBase = Mathf.Lerp(m_InnerBaseMin, m_InnerBaseMax, m_T);
        float outerBase = Mathf.Lerp(m_OuterBaseMin, m_OuterBaseMax, m_T);

        // 呼吸缩放（共用振幅）
        float innerScale = innerBase * (1f + m_Amplitude * s);
        float outerScale = outerBase * (1f - m_Amplitude * s);

        // 应用缩放
        m_InnerDot.localScale = new Vector3(innerScale, innerScale, 1f);
        m_OuterRing.localScale = new Vector3(outerScale, outerScale, 1f);

        // Alpha 插值
        float a = Mathf.Lerp(m_AlphaMin, m_AlphaMax, m_T);
        ApplyAlpha(a);
    }

    //-----------------------------------
    // 外部接口
    //-----------------------------------
    public void SetT(float t01)
    {
        m_T = Mathf.Clamp01(t01);
        ApplyOnce();
    }

    public void SetAmplitude(float amp)
    {
        m_Amplitude = Mathf.Clamp01(amp);
    }

    public void SetFrequency(float hz)
    {
        m_Frequency = Mathf.Max(0.01f, hz);
    }

    public void SetPlaying(bool play)
    {
        m_IsPlaying = play;
        if (play) m_Phase = 0f;
    }

    //-----------------------------------
    // 内部辅助
    //-----------------------------------
    private void ApplyOnce()
    {
        float s = Mathf.Sin(m_Phase * 2f * Mathf.PI);
        float innerBase = Mathf.Lerp(m_InnerBaseMin, m_InnerBaseMax, m_T);
        float outerBase = Mathf.Lerp(m_OuterBaseMin, m_OuterBaseMax, m_T);
        float innerScale = innerBase * (1f + m_Amplitude * s);
        float outerScale = outerBase * (1f - m_Amplitude * s);

        if (m_InnerDot != null) m_InnerDot.localScale = new Vector3(innerScale, innerScale, 1f);
        if (m_OuterRing != null) m_OuterRing.localScale = new Vector3(outerScale, outerScale, 1f);

        float a = Mathf.Lerp(m_AlphaMin, m_AlphaMax, m_T);
        ApplyAlpha(a);
    }

    private void ApplyAlpha(float a)
    {
        if (m_InnerImage != null)
        {
            Color c = m_InnerImage.color; c.a = a; m_InnerImage.color = c;
        }
        if (m_OuterImage != null)
        {
            Color c = m_OuterImage.color; c.a = a; m_OuterImage.color = c;
        }
    }
}
