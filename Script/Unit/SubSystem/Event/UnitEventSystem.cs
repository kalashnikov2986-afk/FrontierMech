using System;
using System.Collections.Generic;
using UnityEngine.Events;

// -----------------------------
// 基于 UnityEvent 的轻量单位内事件总线（单 Unit 级）
// -----------------------------
public class UnitEventSystem : UnitSystemBase
{
    protected Dictionary<CustomEventData.EventType, Action<CustomEventData>> m_Handlers;
    protected override void OnInitialize()
    {
        
    }
    protected override void OnUninitialize()
    {
        //if (m_Handlers != null)
        //{
        //    m_Handlers.Clear();
        //    m_Handlers = null;
        //}
    }
    protected override void OnUnitSystemAwake()
    {
        base.OnUnitSystemAwake();
        EnsureDictionaryInitialized();
    }
    // -----------------------------
    // 订阅 / 退订 / 分发
    // -----------------------------
    public void Subscribe(CustomEventData.EventType eventName, Action<CustomEventData> listener)
    {
        if (listener == null) return;
        EnsureDictionaryInitialized();

        Action<CustomEventData> existed;
        if (m_Handlers.TryGetValue(eventName, out existed))
        {
            existed += listener;
            m_Handlers[eventName] = existed;
        }
        else
        {
            m_Handlers[eventName] = listener;
        }
    }
    public void Unsubscribe(CustomEventData.EventType eventName,  Action<CustomEventData> listener)
    {
        if (listener == null || m_Handlers == null) return;

        Action<CustomEventData> existed;
        if (m_Handlers.TryGetValue(eventName, out existed))
        {
            existed -= listener;
            if (existed == null) m_Handlers.Remove(eventName);
            else m_Handlers[eventName] = existed;
        }
    }
    public void Dispatch(CustomEventData.EventType eventName, CustomEventData eventData)
    {
        if (m_Handlers == null) return;

        Action<CustomEventData> cb;
        if (m_Handlers.TryGetValue(eventName, out cb) && cb != null)
        {
            // 避免单个监听抛异常影响其他
            try { cb(eventData); }
            catch (Exception e) { UnityEngine.Debug.LogException(e); }
        }
    }
    // -----------------------------
    // 内部工具
    // -----------------------------
    private void EnsureDictionaryInitialized()
    {
        if (m_Handlers == null)
        {
            m_Handlers = new Dictionary<CustomEventData.EventType, Action<CustomEventData>>(16);
        }
    }
}
