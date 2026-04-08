using System;

//-----------------------------------
// QuickbarRuntime
//-----------------------------------
public class QuickbarRuntime
{
    public const int SlotCount = 8;

    [Serializable]
    public struct BindingData
    {
        public string m_ItemInstanceGuid;      // 当前绑定实例
        public string m_PreferredStaticGuid;   // 同类续绑用
    }

    private BindingData[] m_Bindings;

    private static QuickbarRuntime s_Instance;
    public static QuickbarRuntime Instance
    {
        get
        {
            if (s_Instance == null)
                s_Instance = new QuickbarRuntime();
            return s_Instance;
        }
    }

    private QuickbarRuntime()
    {
        EnsureSize();
    }

    private void EnsureSize()
    {
        if (m_Bindings == null || m_Bindings.Length != SlotCount)
            m_Bindings = new BindingData[SlotCount];
    }

    public BindingData GetBinding(int slotIndex)
    {
        EnsureSize();
        if (slotIndex < 0 || slotIndex >= SlotCount)
            return default(BindingData);
        return m_Bindings[slotIndex];
    }

    public void ClearSlot(int slotIndex)
    {
        EnsureSize();
        if (slotIndex < 0 || slotIndex >= SlotCount)
            return;

        m_Bindings[slotIndex].m_ItemInstanceGuid = null;
        m_Bindings[slotIndex].m_PreferredStaticGuid = null;
    }

    public void Reset()
    {
        EnsureSize();
        for (int i = 0; i < SlotCount; i++)
            ClearSlot(i);
    }

    //-----------------------------------
    // 新增：快捷栏内部交换（仅交换绑定数据）
    //-----------------------------------
    public void SwapSlots(int a, int b)
    {
        EnsureSize();
        if (a < 0 || a >= SlotCount) return;
        if (b < 0 || b >= SlotCount) return;
        if (a == b) return;

        BindingData tmp = m_Bindings[a];
        m_Bindings[a] = m_Bindings[b];
        m_Bindings[b] = tmp;
    }

    //-----------------------------------
    // 新增：移动（from -> to），to 原内容被覆盖
    //-----------------------------------
    public void MoveSlot(int from, int to)
    {
        EnsureSize();
        if (from < 0 || from >= SlotCount) return;
        if (to < 0 || to >= SlotCount) return;
        if (from == to) return;

        m_Bindings[to] = m_Bindings[from];
        ClearSlot(from);
    }

    //-----------------------------------
    // 绑定：仅 CanUse + 必须是玩家拥有
    //-----------------------------------
    public bool BindItem(int slotIndex, LootDataInstance item, PlayerQuickbarItemResolver resolver)
    {
        EnsureSize();

        if (slotIndex < 0 || slotIndex >= SlotCount)
            return false;
        if (item == null || item.GetStaticData() == null)
            return false;
        if (resolver == null)
            return false;

        if (!item.CanUse())
            return false;

        if (!resolver.IsPlayerOwnedItem(item))
            return false;

        string instanceGuid = item.GetInstanceGuid();
        string staticGuid = item.GetStaticData().AssetGuid;
        if (string.IsNullOrEmpty(instanceGuid) || string.IsNullOrEmpty(staticGuid))
            return false;

        m_Bindings[slotIndex].m_ItemInstanceGuid = instanceGuid;
        m_Bindings[slotIndex].m_PreferredStaticGuid = staticGuid;
        return true;
    }

    public bool TryUseSlot(int slotIndex, PlayerQuickbarItemResolver resolver, Action finishCB)
    {
        EnsureSize();

        if (resolver == null)
            return false;
        if (slotIndex < 0 || slotIndex >= SlotCount)
            return false;

        BindingData b = m_Bindings[slotIndex];
        if (string.IsNullOrEmpty(b.m_ItemInstanceGuid))
            return false;

        string boundGuid = b.m_ItemInstanceGuid;

        LootDataInstance item = resolver.ResolveByInstanceGuid(boundGuid);
        if (item == null || item.GetStaticData() == null)
        {
            TryAutoRebindSameType(slotIndex, resolver, boundGuid);
            return false;
        }

        if (!resolver.IsPlayerOwnedItem(item))
            return false;

        if (!item.CanUse())
            return false;

        item.Use(finishCB);

        LootDataInstance after = resolver.ResolveByInstanceGuid(boundGuid);
        if (after == null || after.GetCount() <= 0)
            TryAutoRebindSameType(slotIndex, resolver, boundGuid);

        return true;
    }

    public void ValidateAll(PlayerQuickbarItemResolver resolver)
    {
        EnsureSize();
        if (resolver == null)
            return;

        for (int i = 0; i < SlotCount; i++)
            ValidateSlot(i, resolver);
    }

    public void ValidateSlot(int slotIndex, PlayerQuickbarItemResolver resolver)
    {
        EnsureSize();
        if (resolver == null)
            return;
        if (slotIndex < 0 || slotIndex >= SlotCount)
            return;

        BindingData b = m_Bindings[slotIndex];
        if (string.IsNullOrEmpty(b.m_ItemInstanceGuid))
            return;

        LootDataInstance item = resolver.ResolveByInstanceGuid(b.m_ItemInstanceGuid);
        if (item != null && item.GetStaticData() != null && item.CanUse() && resolver.IsPlayerOwnedItem(item))
            return;

        TryAutoRebindSameType(slotIndex, resolver, b.m_ItemInstanceGuid);
    }

    private void TryAutoRebindSameType(int slotIndex, PlayerQuickbarItemResolver resolver, string excludeInstanceGuid)
    {
        BindingData b = m_Bindings[slotIndex];

        if (string.IsNullOrEmpty(b.m_PreferredStaticGuid))
        {
            ClearSlot(slotIndex);
            return;
        }

        LootDataInstance rep = resolver.FindReplacementUsableByStaticGuid(b.m_PreferredStaticGuid, excludeInstanceGuid);
        if (rep == null)
        {
            ClearSlot(slotIndex);
            return;
        }

        m_Bindings[slotIndex].m_ItemInstanceGuid = rep.GetInstanceGuid();
    }
    public void SetBindingForLoad(int slotIndex, string instanceGuid, string preferredStaticGuid)
    {
        EnsureSize();
        if (slotIndex < 0 || slotIndex >= SlotCount)
            return;

        m_Bindings[slotIndex].m_ItemInstanceGuid = string.IsNullOrEmpty(instanceGuid) ? null : instanceGuid;
        m_Bindings[slotIndex].m_PreferredStaticGuid = string.IsNullOrEmpty(preferredStaticGuid) ? null : preferredStaticGuid;
    }
}
