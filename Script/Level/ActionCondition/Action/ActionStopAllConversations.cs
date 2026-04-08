using UnityEngine;

public class ActionStopAllConversations : ActionBase
{
    public override void StartExecute(ConditionBase condition)
    {
        LevelConversationManager.Instance.StopAllConversations();
    }
    public override bool IsComplete()
    {
        return true;
    }
    public override void UpdateExecute()
    {

    }
    public override void EndExecute()
    {

    }
}