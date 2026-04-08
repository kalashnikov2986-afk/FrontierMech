using System.Collections.Generic;
using UnityEngine;

public class DissolveFeedback : FeedbackBase
{
    [SerializeField]
    private List<Renderer> m_Renderers;
    private List<MaterialPropertyBlock> m_PropBlocks;
    [SerializeField]
    private bool m_bKeepDissolve = true;

    [SerializeField]
    private AnimationCurve m_DissolveCurve;
    [SerializeField]
    private float m_InitValue = 0;
    private bool m_IsDissolving = false;
    private bool m_bInit = false;
    public override FeedbackType GetFeedbackType()
    {
        return FeedbackType.DissolveFeedback;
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
                block.SetFloat("_DissolveAmount", m_InitValue);
                renderer.SetPropertyBlock(block);
                m_PropBlocks.Add(block);
            }
        }
        
        base.StartFeedback();
        m_IsDissolving = true;
        m_TimeElapsed = -m_StartDelay; // Start with negative value to account for delay
        UpdateFeedback(0);
    }

    public override void StopFeedback()
    {
        m_IsDissolving = false;
        if(m_bKeepDissolve)
            ApplyDissolve(1.0f);
        else
            ApplyDissolve(0);
    }

    public override void UpdateFeedback(float dt)
    {
        if (!m_IsDissolving) return;

        m_TimeElapsed += dt;
        if (m_TimeElapsed < 0) return; // Wait until the delay has passed

        float normalizedTime = (m_TimeElapsed / m_Duration);
        float dissolveValue = m_DissolveCurve.Evaluate(normalizedTime);

        ApplyDissolve(dissolveValue);

        // Stop the dissolve after the full duration
        if (m_TimeElapsed >= m_Duration)
        {
            m_TimeElapsed = 0f;
            m_IsDissolving = false;
            if (m_bKeepDissolve)
                ApplyDissolve(1.0f);
            else
                ApplyDissolve(0);
        }
    }

    private void ApplyDissolve(float dissolveAmount)
    {
        for (int i = 0; i < m_Renderers.Count; ++i)
        {
            if(m_PropBlocks != null)
            {
                m_PropBlocks[i].SetFloat("_DissolveAmount", dissolveAmount);
                m_Renderers[i].SetPropertyBlock(m_PropBlocks[i]);
            }
            
        }
    }

    public List<Renderer> GetRenderers()
    {
        return m_Renderers;
    }
}
