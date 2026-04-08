using HighlightPlus;
using UnityEngine;

public class UnitVisualSystem : UnitSystemBase
{
    private HighlightEffect m_Highlight;
    protected override void OnInitialize()
    {
        if(m_UnitCore.GetAttachment().m_AliveLoopAudio != null)
        {
            m_UnitCore.GetAttachment().m_AliveLoopAudio.loop = true;
            m_UnitCore.GetAttachment().m_AliveLoopAudio.Play();
        }
        if (m_Highlight != null)
        {
            if (GetUnitCore().GetBasicSystem().GetSide() == GameConstants.Side.SideA)
            {
                m_Highlight.outlineColor = GameConstants.Instance.m_FriendOutlineColor;
            }
            else
            {
                m_Highlight.outlineColor = GameConstants.Instance.m_EnemyOutlineColor;
            }
        }
        OnFocusVisual(false);
    }
    protected override void OnUninitialize()
    {
        m_Highlight = null;
        
    }
    protected override void OnUnitSystemAwake()
    {
        m_Highlight = m_UnitCore.GetComponent<HighlightEffect>();
        if (m_Highlight != null)
        {
            m_Highlight.highlighted = true;
        }
        GetUnitCore().GetEventSystem().Subscribe(CustomEventData.EventType.DeadEvent, OnDead);
    }
    protected override void OnUnitSystemDestroy()
    {
        GetUnitCore().GetEventSystem().Unsubscribe(CustomEventData.EventType.DeadEvent, OnDead);
    }
    private void OnDead(CustomEventData eventData)
    {
        DeadEventData evt = (DeadEventData)eventData;
        if (evt.m_Phase == DeadEventData.Phase.PreDead)
        {
            OnFocusVisual(false);
        }
        if (m_UnitCore.GetAttachment().m_AliveLoopAudio != null)
        {
            m_UnitCore.GetAttachment().m_AliveLoopAudio.Stop();
        }
    }
    // ========== 对外 API（BasicSystem/其它系统只调用这些） ==========

    public void PlayHitFlash()
    {
        if (m_Highlight != null)
        {
           m_Highlight.HitFX();
        }
    }
    public void SetHighlight(GameConstants.HighlightState state, float value)
    {
        if (m_Highlight == null) { return; }

        if (state == GameConstants.HighlightState.Select)
        {
            m_Highlight.outline = value;
        }
        else if (state == GameConstants.HighlightState.Overlay)
        {
            m_Highlight.overlay = value;
        }
        else if (state == GameConstants.HighlightState.InnerGlow)
        {
            m_Highlight.innerGlow = value;
        }

        // 刷新一次以立即生效
        //m_Highlight.SetHighlighted(false);
        //m_Highlight.SetHighlighted(true);
    }

    public void EnableHighlight(GameConstants.HighlightState state, bool enable)
    {
        if (m_Highlight == null) { return; }

        if (state == GameConstants.HighlightState.Select)
        {
            m_Highlight.outline = enable ? 1.0f : 0.0f;
        }
        else if (state == GameConstants.HighlightState.Overlay)
        {
            m_Highlight.overlay = enable ? 1.0f : 0.0f;
        }
        else if (state == GameConstants.HighlightState.InnerGlow)
        {
            m_Highlight.innerGlow = enable ? 1.0f : 0.0f;
        }

        // 刷新一次以立即生效
        m_Highlight.SetHighlighted(false);
        m_Highlight.SetHighlighted(true);
    }

    public void SetHighlightValue(GameConstants.HighlightState state, float value)
    {
        if (m_Highlight == null) { return; }

        if (state == GameConstants.HighlightState.Select)
        {
            m_Highlight.outline = value;
        }
        else if (state == GameConstants.HighlightState.Overlay)
        {
            m_Highlight.overlay = value;
        }
        else if (state == GameConstants.HighlightState.InnerGlow)
        {
            m_Highlight.innerGlow = value;
        }
    }

    // 选中/聚焦时的表现（含暴击部位高亮）
    public void OnFocusVisual(bool focus)
    {
        if (focus && m_UnitCore.GetBasicSystem().IsDead())
        {
            return;
        }

        EnableHighlight(GameConstants.HighlightState.Select, focus);

        /*
        // 暴击部位的局部高亮（沿用你在 BasicSystem 中的做法）
        System.Collections.Generic.List<DamageTarget> criticals = m_UnitCore.GetCombatSystem().GetCritcalTargets();
        for (int i = 0; i < criticals.Count; i++)
        {
            if (criticals[i] != null && criticals[i].m_Highlight != null)
            {
                criticals[i].m_Highlight.highlighted = focus;
            }
        }
        */
    }
}
