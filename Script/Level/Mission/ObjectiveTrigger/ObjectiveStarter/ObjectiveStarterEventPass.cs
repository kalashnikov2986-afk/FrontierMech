using System.Collections.Generic;
using UnityEngine;
public class ObjectiveStarterEventPass : ObjectiveStarterBase
{
    //public string m_EventName; // 要监听的全局事件名称

    [SerializeField]
    private FeedbackPlayer m_UnlockFeedback;

    private bool m_Unlocked = false;
   
    public override bool IsPassable()
    {
        return m_Unlocked;
    }
    public override void OnFinished(ObjectiveFinisherBase.ObjectiveFinisherState st)
    {

    }
    public override ObjectiveStarterType GetObjectiveStarterType()
    {
        return ObjectiveStarterType.EventPass;
    }

    public override void Complete()
    {
        base.Complete();
        m_Unlocked = true;
    }

    public override void ResetStarter()
    {
        base.ResetStarter();
        m_Unlocked = false;
    }

    public override void OnStarterTriggerEnter()
    {
        base.OnStarterTriggerEnter();
    }
}
