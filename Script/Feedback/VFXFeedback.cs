using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class VFXFeedback : FeedbackBase
{
    public enum VFXStopType
    {
        StopEmitting = 0,          // 停止继续发射，保留已生成粒子自然死亡
        StopAndClear = 1,          // 停止并清空
        DisableEmissionOnly = 2,   // 只关闭 Emission（系统保持 Playing 状态）
    }
    [SerializeField]
    private VFXStopType m_StopType = VFXStopType.StopAndClear;
    [SerializeField]
    private List<ParticleSystem> m_ParticleSystems;
    [SerializeField]
    private List<ParticleSystem> m_ParticleEmitters;
    [SerializeField]
    private int countMultiplier = 1;
    [SerializeField]
    private bool m_bStopOnTimer = false;
    //[SerializeField]
    //private bool m_bClearOnStop = true;
    private bool m_bApplied = true;
    private bool m_bStopped = false;

    public override FeedbackType GetFeedbackType()
    {
        return FeedbackType.VFXFeedback;
    }
    public override void StartFeedback()
    {
        m_bStopped = false;
        if (m_bOnlyPlayerControlPlay && !m_FeedbackParams.m_bIsPlayerControl)
            return;
        if (m_bOnlyPlayerNotControlPlay && m_FeedbackParams.m_bIsPlayerControl)
            return;
        base.StartFeedback();
        m_bApplied = false;
        m_TimeElapsed = -m_StartDelay; // Start with negative value to account for delay
        UpdateFeedback(0);
    }

    public override void StopFeedback()
    {
        m_bApplied = true;
        StopParticles();
    }

    public override void UpdateFeedback(float dt)
    {
        m_TimeElapsed += dt;
        if (m_FeedbackParams.m_bDuration)
        {
            if (m_TimeElapsed >= m_FeedbackParams.m_Duration && m_bStopOnTimer && !m_bStopped)
            {
                StopParticles();
                m_bStopped = true;
            }
        }
        else
        {
            if (m_TimeElapsed >= m_Duration && m_bStopOnTimer && !m_bStopped)
            {
                StopParticles();
                m_bStopped = true;
            }
        }

        if (m_bApplied) return;

        
        if (m_TimeElapsed < 0) return;

        if (m_TimeElapsed >= 0)
        {
            PlayParticles();
            m_bApplied = true;
        }
        
    }

    private void PlayParticles()
    {
        foreach (ParticleSystem particleSystem in m_ParticleSystems)
        {
            if (m_bUseIntensity)
            {
                particleSystem.transform.localScale = Vector3.one * m_IntensityScale * m_FeedbackParams.m_Intensity;
            }
            else
            {
                particleSystem.transform.localScale = Vector3.one;
            }
            particleSystem.Stop();
            particleSystem.Clear(true);
            particleSystem.Play();
        }
        for(int i = 0; i < m_ParticleEmitters.Count; i++)
        {
            if (m_bUseIntensity)
            {
                m_ParticleEmitters[i].transform.localScale = Vector3.one * m_IntensityScale * m_FeedbackParams.m_Intensity;
            }
            else
            {
                m_ParticleEmitters[i].transform.localScale = Vector3.one;
            }
            m_ParticleEmitters[i].Emit(1);
        }
    }

    private void StopParticles()
    {
        for (int i = 0; i < m_ParticleSystems.Count; i++)
        {
            ParticleSystem ps = m_ParticleSystems[i];
            if (ps == null) continue;
            StopOne(ps);
        }

        for (int i = 0; i < m_ParticleEmitters.Count; i++)
        {
            ParticleSystem ps = m_ParticleEmitters[i];
            if (ps == null) continue;
            StopOne(ps);
        }
    }
    private void StopOne(ParticleSystem ps)
    {
        switch (m_StopType)
        {
            case VFXStopType.StopEmitting:
                ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                break;

            case VFXStopType.StopAndClear:
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                break;

            case VFXStopType.DisableEmissionOnly:
                ParticleSystem.EmissionModule emission = ps.emission;
                emission.enabled = false;
                break;
        }
    }
    public void Emit(int count)
    {
        foreach (ParticleSystem ps in m_ParticleEmitters)
        {
            if (ps.main.startDelay.constant == 0)
                Emit(ps, count * countMultiplier);
            else
                StartCoroutine(PlayDelayed(ps, count));
        }
    }

    private IEnumerator PlayDelayed(ParticleSystem particleSystem, int count)
    {
        yield return new WaitForSeconds(particleSystem.main.startDelay.constant);
        Emit(particleSystem, count);
    }

    private void Emit(ParticleSystem particleSystem, int count)
    {
        if (particleSystem.emission.burstCount == 0)
        {
            particleSystem.Emit(count * countMultiplier);
        }
        else
        {
            var burst = particleSystem.emission.GetBurst(0);
            switch (burst.count.mode)
            {
                case ParticleSystemCurveMode.Constant:
                    particleSystem.Emit((int)burst.count.constant * countMultiplier * count);
                    break;
                case ParticleSystemCurveMode.TwoConstants:
                    particleSystem.Emit((int)Random.Range(burst.count.constantMin, burst.count.constantMax) * countMultiplier * count);
                    break;
            }
        }
    }
}
