using System;
using System.Collections.Generic;
using UnityEngine;

public enum ItemPropGroup
{
    Basic = 0,
    Effects = 10,
    Attributes = 20,
    Extra = 100,
}

[Serializable]
public struct ItemPropRow
{
    public ItemPropGroup m_Group;
    public int m_Order;

    public string m_Name;
    public string m_Value;

    // 可选：把“(+5)(x1.2)”这种附加信息塞这里（你也可直接拼到 Value）
    public string m_Extra;

    public ItemPropRow(ItemPropGroup group, int order, string name, string value, string extra = null)
    {
        m_Group = group;
        m_Order = order;
        m_Name = name;
        m_Value = value;
        m_Extra = extra;
    }
}

[Serializable]
public class ItemPromptProtocol
{
    // Header
    public Sprite m_Icon;
    public string m_Title;
    public string m_Desc;

    // 常用头部字段（不是每个对象都有，空字符串即可）
    public string m_WeightText;     // "2.5kg"
    public string m_CountText;      // "x3"
    public Color m_RarityColor;     // 可选：用于标题染色

    // Rows（复用外部 list，避免内部频繁 new）
    public readonly List<ItemPropRow> m_Rows = new List<ItemPropRow>(32);

    public void Reset()
    {
        m_Icon = null;
        m_Title = string.Empty;
        m_Desc = string.Empty;
        m_WeightText = string.Empty;
        m_CountText = string.Empty;
        m_RarityColor = Color.white;
        m_Rows.Clear();
    }

    public void SortRows()
    {
        m_Rows.Sort(static (a, b) =>
        {
            int g = ((int)a.m_Group).CompareTo((int)b.m_Group);
            if (g != 0) return g;
            return a.m_Order.CompareTo(b.m_Order);
        });
    }
}
