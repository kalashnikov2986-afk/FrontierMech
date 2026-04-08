using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// LevelCombatEffect
//-----------------------------------
public class LevelCombatEffect
{
    //-----------------------------------
    // HitStop Strength
    //-----------------------------------
    public enum HitStopStrength
    {
        Light = 0,
        Medium = 1,
        Heavy = 2,
    }

    //-----------------------------------
    // HitStop Params (frame based)
    //-----------------------------------
    private struct HitStopParams
    {
        public int m_HoldFrames;              // 保持(慢动作/停顿)帧数（按 60fps 计）
        public int m_RecoverFrames;           // 恢复到原 timeScale 的帧数
        public float m_MinTimeScale;          // 最小 timeScale（建议不要常用 0）
        public float m_MinIntervalUnscaled;   // 触发节流：两次 hitstop 最小间隔（真实时间）
        //public bool m_bFreezeTarget;          // 是否冻结目标（仅目标，不全局）
    }

    private const float kFrameTime = 1.0f / 60.0f;

    //-----------------------------------
    // References
    //-----------------------------------
    private readonly LevelCombatLevelManager m_Manager;
    private bool m_bShowTargetOutline = false;

    //-----------------------------------
    // Global hitstop state (merged)
    //-----------------------------------
    private Coroutine m_GlobalHitStopCoroutine;
    private float m_NextAllowedHitStopTimeUnscaled = 0f;

    private float m_OriginTimeScale = 1f;
    private float m_OriginFixedDeltaTime = 0.02f;
    private bool m_bCachedFixedDeltaTime = false;

    private float m_ActiveHoldRemainUnscaled = 0f;
    private float m_ActiveRecoverDurationUnscaled = 0f;
    private float m_ActiveMinTimeScale = 1f;

    //-----------------------------------
    // Target freeze ref-count (avoid early unfreeze on overlap)
    //-----------------------------------
    private readonly Dictionary<UnitCore, int> m_FreezeRefCount = new Dictionary<UnitCore, int>();

    public LevelCombatEffect(LevelCombatLevelManager manager)
    {
        m_Manager = manager;
    }

    //-----------------------------------
    // Public API
    //-----------------------------------
    public void HitStop(UnitCore target)
    {
        HitStop(target, HitStopStrength.Medium);
    }

    public void HitStop(UnitCore target, HitStopStrength strength)
    {
        HitStopParams p = GetParams(strength);

        // 节流：避免多段/多目标/高速连击把画面打成 PPT
        if (Time.unscaledTime < m_NextAllowedHitStopTimeUnscaled)
        {
            return;
        }
        m_NextAllowedHitStopTimeUnscaled = Time.unscaledTime + p.m_MinIntervalUnscaled;

        /*
        // 目标冻结（可选）：只对可冻结单位生效
        if (p.m_bFreezeTarget && CanFreezeTarget(target))
        {
            float freezeDuration = (p.m_HoldFrames + p.m_RecoverFrames) * kFrameTime;
            AcquireTargetFreeze(target, freezeDuration);
        }
        */
        // 合并全局 hitstop 请求：更强的覆盖更弱的，时间取 max
        float hold = p.m_HoldFrames * kFrameTime;
        float recover = p.m_RecoverFrames * kFrameTime;

        RequestGlobalHitStop(hold, recover, p.m_MinTimeScale);
    }

    //-----------------------------------
    // Params presets (tweak here)
    //-----------------------------------
    private static HitStopParams GetParams(HitStopStrength s)
    {
        // 建议：常规命中不要 timeScale=0（全停更像“掉帧/卡死”）
        // Light/Medium 走 0.08~0.15 的短慢动作即可
        if (s == HitStopStrength.Light)
        {
            return new HitStopParams()
            {
                m_HoldFrames = 2,
                m_RecoverFrames = 4,
                m_MinTimeScale = 0.15f,
                m_MinIntervalUnscaled = 0.10f,
                //m_bFreezeTarget = false,
            };
        }
        if (s == HitStopStrength.Heavy)
        {
            return new HitStopParams()
            {
                m_HoldFrames = 4,
                m_RecoverFrames = 6,
                m_MinTimeScale = 0.08f,
                m_MinIntervalUnscaled = 0.12f,
                //m_bFreezeTarget = true,
            };
        }

        // Medium (default)
        return new HitStopParams()
        {
            m_HoldFrames = 6,
            m_RecoverFrames = 6,
            m_MinTimeScale = 0.003f,
            m_MinIntervalUnscaled = 0.11f,
            //m_bFreezeTarget = true,
        };
    }

    //-----------------------------------
    // Global hitstop request (merged)
    //-----------------------------------
    private void RequestGlobalHitStop(float holdUnscaled, float recoverUnscaled, float minTimeScale)
    {
        if (holdUnscaled <= 0f)
        {
            return;
        }

        if (!m_bCachedFixedDeltaTime)
        {
            m_OriginFixedDeltaTime = Time.fixedDeltaTime;
            m_bCachedFixedDeltaTime = true;
        }

        // 如果当前没有在 hitstop，则记录“原始 timeScale”
        if (m_GlobalHitStopCoroutine == null)
        {
            m_OriginTimeScale = Time.timeScale;
            m_ActiveHoldRemainUnscaled = holdUnscaled;
            m_ActiveRecoverDurationUnscaled = recoverUnscaled;
            m_ActiveMinTimeScale = Mathf.Clamp01(minTimeScale);

            m_GlobalHitStopCoroutine = GameMain.Instance.StartCoroutine(CoGlobalHitStop());
            return;
        }

        // 合并：时间取 max，timeScale 取更“慢”的那个
        m_ActiveHoldRemainUnscaled = Mathf.Max(m_ActiveHoldRemainUnscaled, holdUnscaled);
        m_ActiveRecoverDurationUnscaled = Mathf.Max(m_ActiveRecoverDurationUnscaled, recoverUnscaled);
        m_ActiveMinTimeScale = Mathf.Min(m_ActiveMinTimeScale, Mathf.Clamp01(minTimeScale));
    }

    private IEnumerator CoGlobalHitStop()
    {
        // 外层循环：支持“恢复过程中又来了新的 hitstop 请求”
        while (true)
        {
            // Phase A: Hold (slow motion)
            ApplyTimeScale(m_ActiveMinTimeScale);

            while (m_ActiveHoldRemainUnscaled > 0f)
            {
                m_ActiveHoldRemainUnscaled -= Time.unscaledDeltaTime;
                yield return null;
            }

            // Phase B: Recover back to origin
            float recover = Mathf.Max(0f, m_ActiveRecoverDurationUnscaled);
            float elapsed = 0f;
            float startScale = Time.timeScale;

            if (recover > 1e-6f)
            {
                while (elapsed < recover)
                {
                    // 若恢复阶段又被请求了新 hitstop，则立刻回到 Hold
                    if (m_ActiveHoldRemainUnscaled > 0f)
                    {
                        break;
                    }

                    elapsed += Time.unscaledDeltaTime;
                    float t = Mathf.Clamp01(elapsed / recover);
                    float scale = Mathf.Lerp(startScale, m_OriginTimeScale, t);
                    ApplyTimeScale(scale);
                    yield return null;
                }
            }

            // 若恢复阶段来了新请求，继续循环回 Hold
            if (m_ActiveHoldRemainUnscaled > 0f)
            {
                continue;
            }

            break;
        }

        // Restore
        ApplyTimeScale(m_OriginTimeScale);
        if (m_bCachedFixedDeltaTime)
        {
            Time.fixedDeltaTime = m_OriginFixedDeltaTime;
        }

        m_GlobalHitStopCoroutine = null;
        m_ActiveMinTimeScale = 1f;
        m_ActiveRecoverDurationUnscaled = 0f;
        m_ActiveHoldRemainUnscaled = 0f;
    }

    //-----------------------------------
    // Apply timeScale + fixedDeltaTime sync
    //-----------------------------------
    private void ApplyTimeScale(float scale)
    {
        scale = Mathf.Clamp(scale, 0.0001f, 100f);

        Time.timeScale = scale;

        // timeScale 会影响 deltaTime/fixedDeltaTime 的步长表现；通常慢动作时同步 fixedDeltaTime 更稳 :contentReference[oaicite:2]{index=2}
        if (m_bCachedFixedDeltaTime)
        {
            Time.fixedDeltaTime = m_OriginFixedDeltaTime * scale;
        }
    }

    //-----------------------------------
    // Target Freeze (ref-count)
    //-----------------------------------
    private bool CanFreezeTarget(UnitCore target)
    {
        if (target == null) return false;
        if (!target) return false;
        if (target.GetBasicSystem() == null) return false;
        if (target.GetBasicSystem().IsDead()) return false;
        if (!target.GetUnitData().IsUnitTypeMask(GameConstants.UnitTypeMask.CanHitStop)) return false;
        return true;
    }
    /*
    private void AcquireTargetFreeze(UnitCore target, float durationUnscaled)
    {
        if (!CanFreezeTarget(target)) return;

        int count;
        if (!m_FreezeRefCount.TryGetValue(target, out count))
        {
            count = 0;
        }
        count++;
        m_FreezeRefCount[target] = count;

        if (count == 1)
        {
            target.GetBasicSystem().Freeze(true);
        }

        GameMain.Instance.StartCoroutine(CoReleaseTargetFreeze(target, durationUnscaled));
    }

    private IEnumerator CoReleaseTargetFreeze(UnitCore target, float durationUnscaled)
    {
        float t = 0f;
        while (t < durationUnscaled)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }

        if (target == null || !target)
        {
            yield break;
        }

        int count;
        if (!m_FreezeRefCount.TryGetValue(target, out count))
        {
            yield break;
        }

        count = Mathf.Max(0, count - 1);
        if (count == 0)
        {
            m_FreezeRefCount.Remove(target);
            if (target.GetBasicSystem() != null && !target.GetBasicSystem().IsDead())
            {
                target.GetBasicSystem().Freeze(false);
            }
        }
        else
        {
            m_FreezeRefCount[target] = count;
        }
    }
    */
    //-----------------------------------
    // Target outline
    //-----------------------------------
    public bool IsShowTargetOutline()
    {
        return m_bShowTargetOutline;
    }

    public void SetShowTargetOutline(bool v)
    {
        m_bShowTargetOutline = v;
    }
}
