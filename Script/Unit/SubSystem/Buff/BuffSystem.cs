using System.Collections.Generic;
using UnityEngine;
public class BuffSystem : UnitSystemBase
{
    private List<BuffRuntimeBase> m_ActiveBuffs = new List<BuffRuntimeBase>();
    protected override void OnInitialize() { }
    protected override void OnUninitialize()
    {
        RemoveAllBuffs();
    }
    protected override void OnUnitSystemAwake()
    {
        base.OnUnitSystemAwake();
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.DeadEvent, OnDead);
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.DownedEvent, OnDowned);
    }
    protected override void OnUnitSystemDestroy()
    {
        base.OnUnitSystemDestroy();
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.DeadEvent, OnDead);
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.DownedEvent, OnDowned);
    }
    protected override void OnUnitSystemUpdate()
    {
        base.OnUnitSystemUpdate();
        float deltaTime = Time.deltaTime;
        for (int i = m_ActiveBuffs.Count - 1; i >= 0; i--)
        {
            if (m_ActiveBuffs[i].UpdateBuff(deltaTime))
            {
                BuffRuntimeBase buff = m_ActiveBuffs[i];
                m_ActiveBuffs.RemoveAt(i);
                buff.EndBuff();
            }
        }
        // --- Debug UI（持续显示：每帧重写） ---
        DrawBuffDebugUI();
    }
    public void AddBuff(BuffRuntimeBase buff)
    {
        RemoveBuffOfType(buff.GetBuffType());
        m_ActiveBuffs.Add(buff);
        buff.StartBuff();
    }
    public void RemoveBuffOfType(GameConstants.BuffType type)
    {
        for (int i = m_ActiveBuffs.Count - 1; i >= 0; i--)
        {
            if (m_ActiveBuffs[i].GetBuffType() == type)
            {
                BuffRuntimeBase buff = m_ActiveBuffs[i];
                m_ActiveBuffs.RemoveAt(i);
                buff.EndBuff();
            }
        }
    }
    private void RemoveAllBuffs()
    {
        List<BuffRuntimeBase> buffs = new List<BuffRuntimeBase>(m_ActiveBuffs);
        m_ActiveBuffs.Clear();
        for (int i = buffs.Count - 1; i >= 0; i--)
        {
            buffs[i].EndBuff();
        }
    }
    // 给 BasicSystem 收集 Buff modifiers
    public void CollectBuffModifiers(List<StatModifier> outList)
    {
        if (outList == null)
            return;

        for (int i = 0; i < m_ActiveBuffs.Count; i++)
        {
            BuffRuntimeBase b = m_ActiveBuffs[i];
            if (b != null)
            {
                List<StatModifier> mechMods = b.GetBuffData().GetStatModifiers();
                if (mechMods != null && mechMods.Count > 0)
                    outList.AddRange(mechMods);
            }
        }
    }
    // 事件回调
    private void OnDead(CustomEventData eventData)
    {
        DeadEventData evt = (DeadEventData)eventData;
        if(evt.m_Phase == DeadEventData.Phase.PreDead)
            RemoveAllBuffs();
    }
    private void OnDowned(CustomEventData eventData)
    {
        DownedEventData evt = (DownedEventData)eventData;
        RemoveAllBuffs();
    }

    public BuffRuntimeBase GetBuff(GameConstants.BuffType buffType)
    {
        for (int i = m_ActiveBuffs.Count - 1; i >= 0; i--)
        {
            if(m_ActiveBuffs[i].GetBuffType() == buffType)
            {
                return m_ActiveBuffs[i];
            }
        }
        return null;
    }
    private void DrawBuffDebugUI()
    {
        DebugSystem ds = m_UnitCore != null ? m_UnitCore.GetDebugSystem() : null;
        if (ds == null)
            return;

        if (GameConstants.Instance == null || !GameConstants.Instance.m_UnitDebugUI)
            return;

        ds.AddText("<color=\"yellow\">Buffs(" + m_ActiveBuffs.Count + "):</color>\n");

        for (int i = 0; i < m_ActiveBuffs.Count; i++)
        {
            BuffRuntimeBase b = m_ActiveBuffs[i];
            if (b == null)
                continue;

            ds.AddText(" - " + b.GetBuffType().ToString() + "\n");
        }
    }
}
