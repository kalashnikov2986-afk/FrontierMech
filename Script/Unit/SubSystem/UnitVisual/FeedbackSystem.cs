using System.Collections.Generic;
using UnityEngine;

public class FeedbackSystem : UnitSystemBase
{
    protected HashSet<FeedbackPlayer> m_FeedbackPlayers = new HashSet<FeedbackPlayer>();

    protected override void OnInitialize()
    {
        m_UnitCore.GetAttachment().m_AppearFeedback?.PlayFeedback(new FeedbackParam());
        for (int i = 0; i < m_UnitCore.GetAttachment().m_DeadDisableCollider.Count; ++i)
        {
            m_UnitCore.GetAttachment().m_DeadDisableCollider[i].enabled = true;
        }
    }
    protected override void OnUninitialize()
    {
        for (int i = 0; i < m_UnitCore.GetAttachment().m_DeadDisableCollider.Count; ++i)
        {
            m_UnitCore.GetAttachment().m_DeadDisableCollider[i].enabled = false;
        }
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
    private void OnDead(CustomEventData arg)
    {
        DeadEventData evt = (DeadEventData)arg;
        if (evt.m_Phase == DeadEventData.Phase.PreDead)
        {
            StopAndRemoveAllFeedbackPlayer();
        }
    }
    private void OnDowned(CustomEventData arg)
    {
        DownedEventData evt = (DownedEventData)arg;
        StopAndRemoveAllFeedbackPlayer();
    }
    public void AddFeedbackPlayer(FeedbackPlayer fbp)
    {
        m_FeedbackPlayers.Add(fbp);
    }

    public void RemoveFeedbackPlayer(FeedbackPlayer fbp)
    {
        m_FeedbackPlayers.Remove(fbp);
        GenericPoolingManager.Instance.RecycleItem(fbp.GetComponent<GenericObjectHandle>());
    }
    public void StopAndRemoveAllFeedbackPlayer()
    {
        HashSet<FeedbackPlayer> CopyFeedbackPlayers = new HashSet<FeedbackPlayer>(m_FeedbackPlayers);
        foreach (FeedbackPlayer item in CopyFeedbackPlayers)
        {
            item.Stop();
            GenericPoolingManager.Instance.RecycleItem(item.GetComponent<GenericObjectHandle>());
        }
        m_FeedbackPlayers.Clear();
    }
}
