using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------------------
//  对话系统数据类
//  定义对话和对话行的数据结构
//-----------------------------------------------
[Serializable]
public class Conversation
{
    public string m_ConversationName; // 对话的唯一名称（可读标识）
    public List<DialogLine> m_DialogLines; // 对话中的多行对话列表
}

//-----------------------------------------------
//  对话行数据类
//  定义单行对话的属性
//-----------------------------------------------
[Serializable]
public class DialogLine
{
    public NPCDataAsset m_NPCAsset; // 关联的 NPC 数据资产（用于显示头像和名称）
    public string m_TextKey;        // 对话内容的唯一键（支持本地化）
    public float m_TimeLength;      // 对话行的持续时间
    public float m_WaitAfterSeconds; // 本行结束后额外等待时间（可为 0）
}