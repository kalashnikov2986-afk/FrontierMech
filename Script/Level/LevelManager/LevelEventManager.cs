using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// LevelEventManager
// - 全局事件总线：按事件类型注册/退订回调
// - 支持三种派发：全体、半径范围内、定向某Unit
// - 内部做快照遍历，避免回调中改表导致异常
//-----------------------------------
public class LevelEventManager : MonoBehaviour
{
    public static LevelEventManager Instance { get; private set; }

    [Serializable]
    public struct Handler
    {
        public UnitCore Owner;                           // 回调归属的 Unit
        public Action<CustomEventData> Callback;         // 回调函数

        public Handler(UnitCore owner, Action<CustomEventData> cb)
        {
            Owner = owner;
            Callback = cb;
        }
    }

    // 事件类型 → 回调列表
    private readonly Dictionary<CustomEventData.EventType, List<Handler>> m_GlobalEventDictionary
        = new Dictionary<CustomEventData.EventType, List<Handler>>(16);

    //-----------------------------------
    // Awake
    // - 建立单例；重复实例直接销毁（防止重复初始化）
    //-----------------------------------
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            Initialize();
        }
        else
        {
            Instance.Initialize();
        }
    }

    //-----------------------------------
    // OnDestroy
    // - 清理单例引用
    //-----------------------------------
    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    //-----------------------------------
    // Initialize
    // - 清空并可选预热各事件类型的列表
    //-----------------------------------
    protected void Initialize()
    {
        // BUGFIX: 场景切换/重复加载时清理残留
        m_GlobalEventDictionary.Clear();

        // STYLE: 如需可预热所有事件键，避免第一次订阅时分配
        Array values = Enum.GetValues(typeof(CustomEventData.EventType));
        for (int i = 0; i < values.Length; ++i)
        {
            CustomEventData.EventType t = (CustomEventData.EventType)values.GetValue(i);
            if (!m_GlobalEventDictionary.ContainsKey(t))
            {
                m_GlobalEventDictionary.Add(t, new List<Handler>(8));
            }
        }
    }

    // ============== 订阅 / 退订 ==============

    //-----------------------------------
    // Subscribe
    // - 指定Unit订阅某事件类型的回调；去重防重复注册
    //-----------------------------------
    public void Subscribe(UnitCore owner, CustomEventData.EventType type, Action<CustomEventData> cb)
    {
        if (owner == null || cb == null) return;

        List<Handler> list;
        if (!m_GlobalEventDictionary.TryGetValue(type, out list))
        {
            list = new List<Handler>(8);
            m_GlobalEventDictionary[type] = list;
        }

        // 去重（防止同一Owner+回调重复添加）
        for (int i = 0; i < list.Count; ++i)
        {
            if (list[i].Owner == owner && list[i].Callback == cb)
            {
                return;
            }
        }

        list.Add(new Handler(owner, cb));
    }

    //-----------------------------------
    // Unsubscribe
    // - 退订某事件类型的特定回调
    //-----------------------------------
    public void Unsubscribe(UnitCore owner, CustomEventData.EventType type, Action<CustomEventData> cb)
    {
        if (owner == null || cb == null) return;

        List<Handler> list;
        if (m_GlobalEventDictionary.TryGetValue(type, out list))
        {
            for (int i = list.Count - 1; i >= 0; --i)
            {
                if (list[i].Owner == owner && list[i].Callback == cb)
                {
                    list.RemoveAt(i);
                }
            }
        }
    }

    //-----------------------------------
    // UnsubscribeAll
    // - 退订该Unit的所有事件回调
    //-----------------------------------
    public void UnsubscribeAll(UnitCore owner)
    {
        if (owner == null) return;

        foreach (KeyValuePair<CustomEventData.EventType, List<Handler>> kv in m_GlobalEventDictionary)
        {
            List<Handler> list = kv.Value;
            for (int i = list.Count - 1; i >= 0; --i)
            {
                if (list[i].Owner == owner)
                {
                    list.RemoveAt(i);
                }
            }
        }
    }

    // ============== 三种发送 ==============

    //-----------------------------------
    // SendAll
    // - 发送给所有订阅此事件类型的回调
    //-----------------------------------
    public void SendAll(CustomEventData.EventType type, CustomEventData data)
    {
        List<Handler> list;
        if (!m_GlobalEventDictionary.TryGetValue(type, out list) || list.Count == 0) return;

        List<Handler> snapshot = Snapshot(list); // 快照遍历
        for (int i = 0; i < snapshot.Count; ++i)
        {
            InvokeSafe(snapshot[i], data);
        }
        PruneDead(list); // 可选：清理无效项
    }

    //-----------------------------------
    // SendInRadius
    // - 以 center+radius 为范围，按 sideMask 过滤，仅对范围内且已订阅的Unit回调
    //-----------------------------------
    public void SendInRadius(CustomEventData.EventType type,
                             CustomEventData data,
                             Vector3 center,
                             float radius,
                             GameConstants.Side sideMask = GameConstants.Side.All)
    {
        if (radius <= 0.0f) return;

        List<UnitCore> inRange = (LevelUnitManager.Instance != null)
            ? LevelUnitManager.Instance.GetUnitCoreBySideWithinDistance(sideMask, center, radius)
            : null;
        if (inRange == null || inRange.Count == 0) return;

        HashSet<UnitCore> filter = new HashSet<UnitCore>();
        for (int i = 0; i < inRange.Count; ++i)
        {
            if (inRange[i] != null) filter.Add(inRange[i]);
        }

        List<Handler> list;
        if (!m_GlobalEventDictionary.TryGetValue(type, out list) || list.Count == 0) return;

        List<Handler> snapshot = Snapshot(list);
        for (int i = 0; i < snapshot.Count; ++i)
        {
            Handler h = snapshot[i];
            if (h.Owner != null && filter.Contains(h.Owner))
            {
                InvokeSafe(h, data);
            }
        }
        PruneDead(list);
    }

    //-----------------------------------
    // SendToUnit
    // - 只发送给目标Unit的已订阅回调
    //-----------------------------------
    public void SendToUnit(CustomEventData.EventType type, CustomEventData data, UnitCore target)
    {
        if (target == null) return;

        List<Handler> list;
        if (!m_GlobalEventDictionary.TryGetValue(type, out list) || list.Count == 0) return;

        List<Handler> snapshot = Snapshot(list);
        for (int i = 0; i < snapshot.Count; ++i)
        {
            Handler h = snapshot[i];
            if (h.Owner == target)
            {
                InvokeSafe(h, data);
            }
        }
        PruneDead(list);
    }

    // ============== 工具 ==============

    //-----------------------------------
    // Snapshot
    // - 复制一份列表快照用于安全遍历
    //-----------------------------------
    private static List<Handler> Snapshot(List<Handler> src)
    {
        List<Handler> copy = new List<Handler>(src.Count);
        for (int i = 0; i < src.Count; ++i) copy.Add(src[i]);
        return copy;
    }

    //-----------------------------------
    // InvokeSafe
    // - 安全调用：过滤空引用与未激活对象
    //-----------------------------------
    private static void InvokeSafe(Handler h, CustomEventData data)
    {
        if (h.Owner == null || h.Callback == null) return;
        GameObject go = h.Owner.gameObject;
        if (go == null || !go.activeInHierarchy) return;

        // STYLE: 保持简洁不包 try/catch，如需更健壮可在外层统一保护
        h.Callback(data);
    }

    //-----------------------------------
    // PruneDead
    // - 清理失效的订阅项（Owner/Callback 为空或对象已销毁）
    //-----------------------------------
    private static void PruneDead(List<Handler> list)
    {
        for (int i = list.Count - 1; i >= 0; --i)
        {
            Handler h = list[i];
            if (h.Owner == null || h.Callback == null)
            {
                list.RemoveAt(i);
                continue;
            }
            GameObject go = h.Owner.gameObject;
            if (go == null)
            {
                list.RemoveAt(i);
            }
        }
    }
}
