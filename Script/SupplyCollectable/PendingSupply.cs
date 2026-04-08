/*
using System;
using System.Collections.Generic;
using UnityEngine;

//-------------------------------
// 战斗任务管理类
//-------------------------------
public class PendingSupply
{
    public Dictionary<string, int> m_RecipeDict = new Dictionary<string, int>();
    public int m_BaseCoreNum;//合成芯片材料
    public int m_PropertyCoreNum;
    public int m_SkillCoreNum;
    public int m_RareCoreNum;

    public void Clear()
    {
        m_RecipeDict.Clear();
        m_BaseCoreNum = 0;
        m_PropertyCoreNum = 0;
        m_SkillCoreNum = 0;
        m_RareCoreNum = 0;
    }

    public void CopyTo(PendingSupply pendingSupply)
    {
        pendingSupply.m_RecipeDict = new Dictionary<string, int>();
        foreach(KeyValuePair<string, int> kv in m_RecipeDict)
        {
            pendingSupply.m_RecipeDict[kv.Key] = kv.Value;
        }
        pendingSupply.m_BaseCoreNum = m_BaseCoreNum;
        pendingSupply.m_PropertyCoreNum = m_PropertyCoreNum;
        pendingSupply.m_SkillCoreNum = m_SkillCoreNum;
        pendingSupply.m_RareCoreNum = m_RareCoreNum;
    }
}
*/