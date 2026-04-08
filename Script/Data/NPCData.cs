using System;
using UnityEngine;

//-----------------------------------------------
//  NPC 数据静态类
//  定义 NPC 的基础属性和外观信息
//-----------------------------------------------
[CreateAssetMenu(fileName = "NPCDataAsset", menuName = "ScriptableObjects/Story/NPCDataAsset", order = 1)]
[Serializable] // 允许对象序列化
public class NPCDataAsset : ScriptableObject
{
    public string m_NPCNameKey; // NPC 名称的唯一键，用于本地化或标识
    public Sprite m_CombatPortrait; // NPC 的战斗肖像，用于 UI 显示
}
