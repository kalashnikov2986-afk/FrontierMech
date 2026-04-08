using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// ConversationDatabase
//-----------------------------------
[CreateAssetMenu(fileName = "ConversationDatabase", menuName = "ScriptableObjects/Global/ConversationDatabase")]
public class ConversationDatabase : ScriptableObject
{
    [Header("所有对话资产（Inspector 拖拽）")]
    [SerializeField]
    private List<DataAssetConversation> m_AllConversations = new List<DataAssetConversation>();

    [NonSerialized]
    private Dictionary<string, DataAssetConversation> m_ConversationByGuid =
        new Dictionary<string, DataAssetConversation>();

    //-----------------------------------
    // 构建索引
    //-----------------------------------
    public void BuildIndex()
    {
        if (m_ConversationByGuid == null)
        {
            m_ConversationByGuid = new Dictionary<string, DataAssetConversation>();
        }
        else
        {
            m_ConversationByGuid.Clear();
        }

        for (int i = 0; i < m_AllConversations.Count; i++)
        {
            DataAssetConversation asset = m_AllConversations[i];
            if (asset == null)
            {
                continue;
            }

            // 这里的 guid 实际就是“资产文件名ID”
            string guid = asset.AssetGuid;
            if (string.IsNullOrEmpty(guid))
            {
                Debug.LogWarning("[ConversationDatabase] ConversationAsset ID 为空：" + asset.name);
                continue;
            }

            if (m_ConversationByGuid.ContainsKey(guid))
            {
                Debug.LogWarning("[ConversationDatabase] 重复 ID（通常是资产重名）：" + guid + "，对象：" + asset.name);
                continue;
            }

            m_ConversationByGuid.Add(guid, asset);
        }
    }

    //-----------------------------------
    // GUID/ID 查找接口
    //-----------------------------------
    public DataAssetConversation GetByGuid(string guid)
    {
        if (string.IsNullOrEmpty(guid))
        {
            Debug.LogWarning("[ConversationDatabase] guid/id 为空。");
            return null;
        }

        if (m_ConversationByGuid == null || m_ConversationByGuid.Count == 0)
        {
            BuildIndex();
        }

        DataAssetConversation result;
        if (m_ConversationByGuid.TryGetValue(guid, out result))
        {
            return result;
        }

        Debug.LogWarning("[ConversationDatabase] 未找到 ConversationAsset，ID=" + guid);
        return null;
    }

    public List<DataAssetConversation> GetAllConversations()
    {
        return m_AllConversations;
    }
}
