using System;
using System.Collections.Generic;

[Serializable]
public class SaveInventoryDTO
{
    // 容器实例 GUID
    public string m_InstanceGuid;
    // 引用静态数据 GUID
    public string m_StaticInventoryGuid;
    // 容器角色标识（例如 Stash／Backpack／Mech）
    public string m_Role;
    public int m_ExtraSlotCount = 0;       // 从升级/扩展获得
    public float m_ExtraWeightLimit = 0f;  // 从升级／增益获得
    public bool m_IsSearched = true;       // 是否已搜索（用于某些特殊容器）

    // 槽位数据（一个物品堆栈或 null）
    public SaveLootDTO[] m_Slots;
}
