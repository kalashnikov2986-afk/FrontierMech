using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// ConversationDatabase
//-----------------------------------
[CreateAssetMenu(fileName = "ConversationDatabase", menuName = "ScriptableObjects/Global/ConversationDatabase")]
public class GlobalConversationDatabase : DatabaseBase<DataAssetConversation>
{
    protected override string GetGuid(DataAssetConversation data)
    {
        return data.AssetGuid;
    }
}
