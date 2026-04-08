//-----------------------------------
// LootBoxGenerateResult.cs
//-----------------------------------
using System;
using System.Collections.Generic;

[Serializable]
public class LootGeneratedEntry
{
    public DataAssetLoot m_ItemStatic;
    public int m_Count;
    public float m_Durability;
    //public string m_FromSlotKey;
}

[Serializable]
public class LootBoxGenerateResult
{
    public bool m_Success;
    public int m_TotalGeneratedEntryCount;
    public int m_TotalBudgetValue;
    public string m_ErrorMessage;
    public List<LootGeneratedEntry> m_Entries = new List<LootGeneratedEntry>();
}