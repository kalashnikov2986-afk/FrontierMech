using System.Collections.Generic;
using UnityEngine;

public class VFXStopEmitFeedback : FeedbackBase
{
    public enum StopMode
    {
        StopEmitting = 0,          // 停止继续发射，保留已生成粒子自然死亡（推荐）
        StopAndClear = 1,          // 停止并清空
        DisableEmissionOnly = 2,   // 只关闭 Emission（系统保持 Playing 状态）
    }

    [Header("Targets")]
    [SerializeField] private List<ParticleSystem> m_ParticleSystems = new List<ParticleSystem>();

    [Header("Stop Options")]
    [SerializeField] private StopMode m_StopMode = StopMode.StopEmitting;
    [SerializeField] private bool m_bIncludeChildren = true;

    private bool m_bApplied = true;

    public override FeedbackType GetFeedbackType()
    {
        // 你可以先临时返回 VFXFeedback，不改 enum 也能用
        // 更推荐在 FeedbackType 里加一个：VFXStopEmitFeedback
        return FeedbackType.VFXFeedback;
    }

    public override void StartFeedback()
    {
        if (m_bOnlyPlayerControlPlay && !m_FeedbackParams.m_bIsPlayerControl)
            return;
        if (m_bOnlyPlayerNotControlPlay && m_FeedbackParams.m_bIsPlayerControl)
            return;

        base.StartFeedback();

        m_bApplied = false;
        m_TimeElapsed = -m_StartDelay;
        UpdateFeedback(0f);
    }

    public override void StopFeedback()
    {
        // 这里一般不需要“停止停止”，但为了安全直接置为已执行
        m_bApplied = true;
    }

    public override void UpdateFeedback(float dt)
    {
        if (m_bApplied)
            return;

        m_TimeElapsed += dt;
        if (m_TimeElapsed < 0f)
            return;

        ApplyStop();
        m_bApplied = true;
    }

    //-----------------------------------
    // ApplyStop
    //-----------------------------------
    private void ApplyStop()
    {
        for (int i = 0; i < m_ParticleSystems.Count; i++)
        {
            ParticleSystem ps = m_ParticleSystems[i];
            if (ps == null)
                continue;

            StopOne(ps);

            if (m_bIncludeChildren)
            {
                ParticleSystem[] children = ps.GetComponentsInChildren<ParticleSystem>(true);
                for (int c = 0; c < children.Length; c++)
                {
                    ParticleSystem child = children[c];
                    if (child == null)
                        continue;

                    StopOne(child);
                }
            }
        }
    }

    //-----------------------------------
    // StopOne
    //-----------------------------------
    private void StopOne(ParticleSystem ps)
    {
        switch (m_StopMode)
        {
            case StopMode.StopEmitting:
                ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                break;

            case StopMode.StopAndClear:
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                break;

            case StopMode.DisableEmissionOnly:
                ParticleSystem.EmissionModule emission = ps.emission;
                emission.enabled = false;
                break;
        }
    }
}
