using System.Collections.Generic;
using UnityEngine;

public class ColorBlinkFeedback : FeedbackBase
{
    [SerializeField]
    private List<Renderer> m_Renderers;
    private List<MaterialPropertyBlock> m_PropBlocks;
    [SerializeField]
    private Color m_StartColor = Color.black;
    [SerializeField]
    private Color m_EndColor = Color.white;
    private bool m_bInit = false;
    [SerializeField]
    private AnimationCurve m_ColorCurve;

    private bool m_IsBlinking = false;
    public override FeedbackType GetFeedbackType()
    {
        return FeedbackType.ColorBlinkFeedback;
    }

    public List<Renderer> GetRenderers()
    {
        return m_Renderers;
    }
    protected void Start()
    {
        if (!m_bInit)
        {
            m_bInit = true;
            m_PropBlocks = new List<MaterialPropertyBlock>();

            foreach (Renderer renderer in m_Renderers)
            {
                MaterialPropertyBlock block = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(block);
                renderer.sharedMaterial.EnableKeyword("_EMISSION");
                block.SetFloat("_DissolveAmount", 0);
                block.SetColor("_EmissionColor", Color.black);
                renderer.SetPropertyBlock(block);
                m_PropBlocks.Add(block);
            }
        }

    }

    public override void StartFeedback()
    {
        if (m_bOnlyPlayerControlPlay && !m_FeedbackParams.m_bIsPlayerControl)
            return;
        if (m_bOnlyPlayerNotControlPlay && m_FeedbackParams.m_bIsPlayerControl)
            return;
        if (!m_bInit)
        {
            m_bInit = true;
            m_PropBlocks = new List<MaterialPropertyBlock>();

            foreach (Renderer renderer in m_Renderers)
            {
                MaterialPropertyBlock block = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(block);
                renderer.sharedMaterial.EnableKeyword("_EMISSION");
                block.SetFloat("_DissolveAmount", 0);
                block.SetColor("_EmissionColor", Color.black);
                renderer.SetPropertyBlock(block);
                m_PropBlocks.Add(block);
            }
        }
        base.StartFeedback();
        m_IsBlinking = true;
        m_TimeElapsed = -m_StartDelay; // Start with negative value to account for delay
        UpdateFeedback(0);
    }

    public override void StopFeedback()
    {
        m_IsBlinking = false;
        ApplyColor(m_StartColor);
    }

    public override void UpdateFeedback(float dt)
    {
        if (!m_IsBlinking) return;

        m_TimeElapsed += dt;
        if (m_TimeElapsed < 0) return; // Wait until the delay has passed

        float normalizedTime = (m_TimeElapsed / m_Duration);
        float curveValue = m_ColorCurve.Evaluate(normalizedTime); // Loop the curve
        Color currentColor = Color.Lerp(m_StartColor, m_EndColor, curveValue);

        ApplyColor(currentColor);

        // Stop the blink after the full duration
        if (m_TimeElapsed >= m_Duration)
        {
            m_TimeElapsed = 0f;
            m_IsBlinking = false;
            ApplyColor(m_StartColor);
        }
    }

    private void ApplyColor(Color color)
    {
        for (int i = 0; i < m_Renderers.Count; ++i)
        {
            m_PropBlocks[i].SetFloat("_DissolveAmount", 0);
            m_PropBlocks[i].SetColor("_EmissionColor", color);
            m_Renderers[i].SetPropertyBlock(m_PropBlocks[i]);
        }
    }
}
