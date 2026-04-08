using System.Collections.Generic;
using UnityEngine;

public class UnitColorBlinkFeedback : FeedbackBase
{
    private List<Renderer> m_Renderers;
    private List<MaterialPropertyBlock> m_PropBlocks;
    [SerializeField]
    private Color m_StartColor = Color.black;
    [SerializeField]
    private Color m_EndColor = Color.white;

    [SerializeField]
    private AnimationCurve m_ColorCurve;

    private bool m_IsBlinking = false;
    //private bool m_bInit = false;
    public override FeedbackType GetFeedbackType()
    {
        return FeedbackType.UnitColorBlinkFeedback;
    }

    public override void StartFeedback()
    {
        if (m_bOnlyPlayerControlPlay && !m_FeedbackParams.m_bIsPlayerControl)
            return;
        if (m_bOnlyPlayerNotControlPlay && m_FeedbackParams.m_bIsPlayerControl)
            return;
        m_PropBlocks = new List<MaterialPropertyBlock>();

        UnitCore uc = Utility.FindComponentInParents<UnitCore>(transform, 5);
        if (!uc) 
            return;
        UnitAttachment ua = uc.GetComponent<UnitAttachment>();
        m_Renderers = ua.m_DeadFeedback.transform.GetComponentInChildren<DissolveFeedback>().GetRenderers();
        foreach (Renderer renderer in m_Renderers)
        {
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            renderer.sharedMaterial.EnableKeyword("_EMISSION");
            block.SetColor("_EmissionColor", Color.black);
            renderer.SetPropertyBlock(block);
            m_PropBlocks.Add(block);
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
        if(m_Renderers != null)
        {
            for (int i = 0; i < m_Renderers.Count; ++i)
            {
                m_PropBlocks[i].SetColor("_EmissionColor", color);
                m_Renderers[i].SetPropertyBlock(m_PropBlocks[i]);
            }
        }

    }
}
