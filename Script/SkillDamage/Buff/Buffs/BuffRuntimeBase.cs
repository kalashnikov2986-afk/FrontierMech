using System.Collections.Generic;
using UnityEngine;
public abstract class BuffRuntimeBase
{
    protected float m_ElapsedTime;
    protected float m_IntervalTime;
    private bool m_InstantApplied; // 瞬时只执行一次的保护
    protected DataAssetBuff m_BuffData;
    protected UnitCore m_Dealer;
    protected UnitCore m_Target;
    public GameConstants.BuffType GetBuffType()
    {
        return m_BuffData.m_BuffType;
    }

    public BuffRuntimeBase(UnitCore dealer, UnitCore target, DataAssetBuff buffData)
    {
        m_Dealer = dealer;
        m_Target = target;
        m_BuffData = buffData;
        m_ElapsedTime = 0f;
        m_IntervalTime = 0f;
        m_InstantApplied = false;
    }

    public virtual void OnBuffStartFeedbackCreaterStart(GenericObjectHandle handle) { }
    public virtual void OnBuffStartFeedbackCreaterEnd(GenericObjectHandle handle) { }
    public virtual void OnBuffApplyFeedbackCreaterStart(GenericObjectHandle handle) { }
    public virtual void OnBuffApplyFeedbackCreaterEnd(GenericObjectHandle handle) { }
    public virtual void OnBuffEndFeedbackCreaterStart(GenericObjectHandle handle) { }
    public virtual void OnBuffEndFeedbackCreaterEnd(GenericObjectHandle handle) { }
    public virtual void StartBuff()
    {
        // BUFF发起动态Feedback
        if (m_BuffData.m_BuffStartFeedbackCreater.m_CreaterType == FeedbackPlayerCreater.FeedbackPlayerCreaterType.Open)
            m_BuffData.m_BuffStartFeedbackCreater.PlayFeedbackPlayer(m_Target, GetAttachNode(), Vector3.zero, OnBuffStartFeedbackCreaterStart, OnBuffStartFeedbackCreaterEnd);
        // BUFF发起角色Feedback
        m_Target.GetSkillSystem().PlayUnitSkillFeedback(m_BuffData.m_UnitStartFeedbackName);

        m_Target?.GetEventSystem().Dispatch(CustomEventData.EventType.BuffEvent, new BuffEvent() { m_OpType = BuffEvent.BuffOpType.Start, m_Buff = this, m_Caster = m_Dealer, m_Receiver = m_Target});
        if (m_Target != m_Dealer)
            m_Dealer?.GetEventSystem().Dispatch(CustomEventData.EventType.BuffEvent, new BuffEvent() { m_OpType = BuffEvent.BuffOpType.Start, m_Buff = this, m_Caster = m_Dealer, m_Receiver = m_Target });
    }
    protected Transform GetAttachNode()
    {
        UnitCore unit = null;
        if (m_Target != null)
            unit = m_Target;
        if (unit == null && m_Dealer != null)
            unit = m_Dealer;
        Transform attachNode = null;
        if (unit != null && m_BuffData.m_AttachedNode != GameConstants.BodyPartIndex.None)
            attachNode = unit.GetAttachment().GetMuzzle(m_BuffData.m_AttachedNode);
        if (attachNode == null && unit != null)
            attachNode = unit.GetAttachment().m_CenterNode;
        return attachNode;
    }
    public DataAssetBuff GetBuffData()
    {
        return m_BuffData;
    }
    public virtual bool UpdateBuff(float deltaTime)
    {
        m_ElapsedTime += deltaTime;
        if (m_BuffData.m_Interval > 0f)
        {
            m_IntervalTime -= deltaTime;
            if (m_IntervalTime <= 0f)
            {
                ApplyBuff();
                m_IntervalTime += m_BuffData.m_Interval; // 用 += 防止极端低帧率丢 Tick
            }
        }
        else if(!m_InstantApplied)
        {
            ApplyBuff();
            m_InstantApplied = true;
        }
        return m_ElapsedTime >= m_BuffData.m_Duration;
    }

    protected virtual void ApplyBuff()
    {
        // BUFF应用动态Feedback
        if (m_BuffData.m_BuffApplyFeedbackCreater.m_CreaterType == FeedbackPlayerCreater.FeedbackPlayerCreaterType.Open)
            m_BuffData.m_BuffApplyFeedbackCreater.PlayFeedbackPlayer(m_Target, GetAttachNode(), Vector3.zero, OnBuffApplyFeedbackCreaterStart, OnBuffApplyFeedbackCreaterEnd);
        // BUFF应用角色Feedback
        m_Target.GetSkillSystem().PlayUnitSkillFeedback(m_BuffData.m_UnitApplyFeedbackName);

        m_Target?.GetEventSystem().Dispatch(CustomEventData.EventType.BuffEvent, new BuffEvent() { m_OpType = BuffEvent.BuffOpType.Apply, m_Buff = this, m_Caster = m_Dealer, m_Receiver = m_Target });
        if (m_Target != m_Dealer)
            m_Dealer?.GetEventSystem().Dispatch(CustomEventData.EventType.BuffEvent, new BuffEvent() { m_OpType = BuffEvent.BuffOpType.Apply, m_Buff = this, m_Caster = m_Dealer, m_Receiver = m_Target });
    }
    public virtual void EndBuff()
    {
        // BUFF结束动态Feedback
        if (m_BuffData.m_BuffEndFeedbackCreater.m_CreaterType == FeedbackPlayerCreater.FeedbackPlayerCreaterType.Open)
            m_BuffData.m_BuffEndFeedbackCreater.PlayFeedbackPlayer(m_Target, GetAttachNode(), Vector3.zero, OnBuffEndFeedbackCreaterStart, OnBuffEndFeedbackCreaterEnd);
        // BUFF结束角色Feedback
        m_Target.GetSkillSystem().PlayUnitSkillFeedback(m_BuffData.m_UnitEndFeedbackName);

        m_Target?.GetEventSystem().Dispatch(CustomEventData.EventType.BuffEvent, new BuffEvent() { m_OpType = BuffEvent.BuffOpType.End, m_Buff = this, m_Caster = m_Dealer, m_Receiver = m_Target });
        if (m_Target != m_Dealer)
            m_Dealer?.GetEventSystem().Dispatch(CustomEventData.EventType.BuffEvent, new BuffEvent() { m_OpType = BuffEvent.BuffOpType.End, m_Buff = this, m_Caster = m_Dealer, m_Receiver = m_Target });
    }
    public float GetDuration()
    {
        return m_BuffData.m_Duration;
    }
}
