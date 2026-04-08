using UnityEngine;

//-----------------------------------
// ConversationAsset
//-----------------------------------
[CreateAssetMenu(fileName = "DataAssetConversation_", menuName = "ScriptableObjects/Story/DataAssetConversation")]
public class DataAssetConversation : GuidAssetBase
{
    //-----------------------------------
    // 对话数据
    //-----------------------------------
    public Conversation m_ConversationData;
}
