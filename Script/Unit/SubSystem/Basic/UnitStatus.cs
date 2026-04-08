using System.Collections.Generic;
using UnityEngine;

//-----------------------------------------------
// UnitStatusBase
// - 单位状态基类：进入/退出/更新生命周期
// - 由 BasicSystem 持有并在不同状态间切换
//-----------------------------------------------
public abstract class UnitStatusBase
{
    protected UnitCore m_UnitCore;

    public UnitStatusBase(BasicSystem basic)
    {
        m_UnitCore = basic.GetUnitCore();
    }

    public abstract GameConstants.UnitStatus GetStatus();
    public virtual void OnInitialize() { }
    // 进入状态
    public virtual void OnEnter() { }

    // 退出状态
    public virtual void OnExit() { }

    // 状态内更新（每帧）
    public virtual void OnUpdate(float dt) { }

}

//-----------------------------------------------
// Healthy 状态
//-----------------------------------------------
public class UnitStatusHealthy : UnitStatusBase
{
    public UnitStatusHealthy(BasicSystem basic) : base(basic) { }
    private float m_CurRegenTimer = 0f;
    public override GameConstants.UnitStatus GetStatus()
    {
        return GameConstants.UnitStatus.Healthy;
    }
    public override void OnInitialize() 
    {
        m_CurRegenTimer = 0f;
    }
    public override void OnEnter()
    {
        m_CurRegenTimer = 0f;
    }

    public override void OnUpdate(float dt)
    {
        m_CurRegenTimer += Time.deltaTime;
        while (m_CurRegenTimer >= GameConstants.m_HPShieldRegenInterval)
        {
            float dtTick = GameConstants.m_HPShieldRegenInterval;

            //自动恢复
            m_UnitCore.GetCombatSystem().UpdateRecoverHP(dtTick);
            m_UnitCore.GetCombatSystem().UpdateRecoverShield(dtTick);

            m_CurRegenTimer -= GameConstants.m_HPShieldRegenInterval;
        }
    }
}
//-----------------------------------------------
// Downed 状态（击倒）
//-----------------------------------------------
public class UnitStatusDowned : UnitStatusBase
{
    public float m_UnitHPRate = 1.0f;
    public float m_UnitShieldRate = 1.0f;
    public UnitStatusDowned(BasicSystem basic) : base(basic) { }
    public override GameConstants.UnitStatus GetStatus()
    {
        return GameConstants.UnitStatus.Downed;
    }
    public override void OnInitialize()
    {

    }
    public override void OnEnter()
    {
        // 事件
        m_UnitCore.GetEventSystem().Dispatch(CustomEventData.EventType.DownedEvent, new DownedEventData());
        // 反馈
        m_UnitCore.GetAttachment().m_DownedFeedback?.PlayFeedback(new FeedbackParam() { m_bIsPlayerControl = m_UnitCore.GetBasicSystem().IsControlledByPlayer() });
        m_UnitCore.GetBasicSystem().SetTurretCanRotate(false);
        //视觉高亮
        //m_UnitCore.GetUnitVisualSystem().EnableHighlight(GameConstants.HighlightState.Overlay, true);
        // 门控：禁止移动/开火/技能/转身
        m_UnitCore.GetActionAbilitySystem().Apply((int)(
            ActionAbilitySystem.AbilityAction.Move |
            ActionAbilitySystem.AbilityAction.Turn |
            ActionAbilitySystem.AbilityAction.Fire |
            ActionAbilitySystem.AbilityAction.UseSkill |
            ActionAbilitySystem.AbilityAction.BeDamage |
            ActionAbilitySystem.AbilityAction.BeTarget |
            ActionAbilitySystem.AbilityAction.Think),
            ActionAbilitySystem.AbilityOp.Block);
    }

    public override void OnExit()
    {
        //事件
        m_UnitCore.GetEventSystem().Dispatch(CustomEventData.EventType.ReviveEvent, new ReviveEventData() { m_HPRate = m_UnitHPRate, m_ShieldRate = m_UnitShieldRate });
        // 反馈收尾
        m_UnitCore.GetAttachment().m_DownedFeedback?.Stop();
        // 播放复活效果
        m_UnitCore.GetAttachment().m_ReviveFeedback?.PlayFeedback(new FeedbackParam() { m_bIsPlayerControl = m_UnitCore.GetBasicSystem().IsControlledByPlayer() });
        m_UnitCore.GetBasicSystem().SetTurretCanRotate(true);
        //视觉高亮收尾
        //m_UnitCore.GetUnitVisualSystem().EnableHighlight(GameConstants.HighlightState.Overlay, false);
        // 门控解除（留给 Revive 或状态切换时机）
        m_UnitCore.GetActionAbilitySystem().Apply((int)(
            ActionAbilitySystem.AbilityAction.Move |
            ActionAbilitySystem.AbilityAction.Turn |
            ActionAbilitySystem.AbilityAction.Fire |
            ActionAbilitySystem.AbilityAction.UseSkill |
            ActionAbilitySystem.AbilityAction.BeDamage |
            ActionAbilitySystem.AbilityAction.BeTarget |
            ActionAbilitySystem.AbilityAction.Think),
            ActionAbilitySystem.AbilityOp.Unblock);
        m_UnitCore.GetCombatSystem().AddHP(m_UnitCore.GetBasicSystem().GetFinalStatsValue().m_HealthMax.GetFinal() * m_UnitHPRate, true);
        m_UnitCore.GetCombatSystem().AddShield(m_UnitCore.GetBasicSystem().GetFinalStatsValue().m_ShieldMax.GetFinal() * m_UnitShieldRate, true);
    }
}
//-----------------------------------------------
// Dead 状态(死亡)
//-----------------------------------------------
public class UnitStatusDead : UnitStatusBase
{
    public bool m_bDisappear = false;
    public bool m_bPlayFeedback = true;
    public UnitStatusDead(BasicSystem basic) : base(basic) { }
    public override GameConstants.UnitStatus GetStatus()
    {
        return GameConstants.UnitStatus.Dead;
    }
    public override void OnInitialize()
    {

    }
    public override void OnEnter()
    {
        // 事件
        m_UnitCore.GetEventSystem().Dispatch(CustomEventData.EventType.DeadEvent, new DeadEventData() { m_Phase = DeadEventData.Phase.PreDead });
        //禁用碰撞体
        for (int i = 0; i < m_UnitCore.GetAttachment().m_DeadDisableCollider.Count; ++i)
        {
            m_UnitCore.GetAttachment().m_DeadDisableCollider[i].enabled = false;
        }
        for (int i = 0; i < m_UnitCore.GetAttachment().m_DeadDetachObjects.Count; ++i)
        {
            m_UnitCore.GetAttachment().m_DeadDetachObjects[i].transform.parent = null;
        }
        // 门控：禁止移动/开火/技能/转身
        m_UnitCore.GetActionAbilitySystem().Apply((int)(
            ActionAbilitySystem.AbilityAction.Move |
            ActionAbilitySystem.AbilityAction.Turn |
            ActionAbilitySystem.AbilityAction.Fire |
            ActionAbilitySystem.AbilityAction.UseSkill |
            ActionAbilitySystem.AbilityAction.BeDamage |
            ActionAbilitySystem.AbilityAction.BeTarget |
            ActionAbilitySystem.AbilityAction.Think),
            ActionAbilitySystem.AbilityOp.Block);
        //反馈
        if (m_bDisappear)
        {
            if (m_UnitCore.GetAttachment().m_DisappearFeedback && m_bPlayFeedback)
            {
                m_UnitCore.GetAttachment().m_DisappearFeedback.PlayFeedback(new FeedbackParam() { m_bIsPlayerControl = m_UnitCore.GetBasicSystem().IsControlledByPlayer() }, m_UnitCore.GetBasicSystem().DestroyUnit);
            }
            else
            {
                m_UnitCore.GetBasicSystem().DestroyUnit();
            }
        }
        else
        {
            if(m_UnitCore.GetAttachment().m_DeadFeedbackCreater.m_CreaterType == FeedbackPlayerCreater.FeedbackPlayerCreaterType.Open)
            {
                m_UnitCore.GetAttachment().m_DeadFeedbackCreater.PlayFeedbackPlayer(null, null, m_UnitCore.GetPosition());
            }

            if (m_UnitCore.GetAttachment().m_DeadFeedback && m_bPlayFeedback)
            {
                m_UnitCore.GetAttachment().m_DeadFeedback.PlayFeedback(new FeedbackParam() { m_bIsPlayerControl = m_UnitCore.GetBasicSystem().IsControlledByPlayer(), m_bIsHitByPlayer = true }, m_UnitCore.GetBasicSystem().DestroyUnit);
            }
            else
            {
                m_UnitCore.GetBasicSystem().DestroyUnit();
            }
        }
    }
    public override void OnExit()
    {
        
    }
}
//-----------------------------------------------
// Break 状态（硬直/破甲）
// - 进入：派发事件、播放反馈
// - 更新：计时，超过时长自动回 Healthy
//-----------------------------------------------
public class UnitStatusBreak : UnitStatusBase
{
    public UnitStatusBreak(BasicSystem basic) : base(basic) { }
    public override GameConstants.UnitStatus GetStatus()
    {
        return GameConstants.UnitStatus.Break;
    }
    public override void OnInitialize()
    {

    }
    public override void OnEnter()
    {
        // 重置计时
        m_UnitCore.GetBasicSystem().GetDynamicData().m_CurBreakTime = 0.0f;
        // 事件
        BreakEventData data = new BreakEventData();
        data.m_bBreak = true;
        m_UnitCore.GetEventSystem().Dispatch(CustomEventData.EventType.BreakEvent, data);
        // 反馈
        m_UnitCore.GetAttachment().m_BreakFeedback?.PlayFeedback(new FeedbackParam() { m_bIsPlayerControl = m_UnitCore.GetBasicSystem().IsControlledByPlayer()});
        // 门控：禁止移动/开火/技能/转身
        m_UnitCore.GetActionAbilitySystem().Apply((int)(
            ActionAbilitySystem.AbilityAction.Move |
            ActionAbilitySystem.AbilityAction.Turn |
            ActionAbilitySystem.AbilityAction.Fire |
            ActionAbilitySystem.AbilityAction.UseSkill |
            ActionAbilitySystem.AbilityAction.Think),
            ActionAbilitySystem.AbilityOp.Block);
    }

    public override void OnExit()
    {
        // 事件
        BreakEventData data = new BreakEventData();
        data.m_bBreak = false;
        m_UnitCore.GetEventSystem().Dispatch(CustomEventData.EventType.BreakEvent, data);
        // 反馈
        m_UnitCore.GetAttachment().m_BreakFeedback?.Stop();
        // 门控解除（留给 Revive 或状态切换时机）
        m_UnitCore.GetActionAbilitySystem().Apply((int)(
            ActionAbilitySystem.AbilityAction.Move |
            ActionAbilitySystem.AbilityAction.Turn |
            ActionAbilitySystem.AbilityAction.Fire |
            ActionAbilitySystem.AbilityAction.UseSkill |
            ActionAbilitySystem.AbilityAction.Think),
            ActionAbilitySystem.AbilityOp.Unblock);
    }

    public override void OnUpdate(float dt)
    {
        m_UnitCore.GetBasicSystem().GetDynamicData().m_CurBreakTime += dt;
        if (m_UnitCore.GetBasicSystem().GetDynamicData().m_CurBreakTime > m_UnitCore.GetUnitData().m_BreakDuration)
        {
            // 超时自动回到 Healthy
            m_UnitCore.GetBasicSystem().ChangeStatus(GameConstants.UnitStatus.Healthy);
        }
    }
}

