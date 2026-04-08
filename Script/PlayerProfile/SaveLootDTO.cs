using System;

[Serializable]
public class SaveLootDTO
{
    // 物品实例 GUID
    public string m_InstanceGuid;
    // 引用静态物品 GUID
    public string m_StaticLootGuid;
    // 动态状态字段
    public int m_Count;
    public float m_Durability;
    // 内嵌容器（可选；仅当 LootDataStatic.HasInnerInventory() 为 true 时才会使用）
    public string m_InnerInventoryGuid;
    public bool m_IsSearched;
    //[NonSerialized]
    //public SaveInventoryDTO m_InnerInventory;
}