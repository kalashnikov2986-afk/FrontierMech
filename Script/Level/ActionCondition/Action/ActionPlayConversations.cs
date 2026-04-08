using UnityEngine;

//-----------------------------------
// ActionPlayConversations
// 播放一段对话
//-----------------------------------
public class ActionPlayConversations : ActionBase
{
    public DataAssetConversation ConversationToPlay;

    public override void StartExecute(ConditionBase condition)
    {
        if (ConversationToPlay != null)
            LevelConversationManager.Instance.StartConversation(ConversationToPlay.m_ConversationData);
        else
            Debug.LogError("No Conversation assigned!");
    }

    // 未等待结束，持续占用状态
    public override bool IsComplete() { return false; }

    public override void UpdateExecute() { }
    public override void EndExecute() { }
}
