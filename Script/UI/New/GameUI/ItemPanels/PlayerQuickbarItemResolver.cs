using System.Collections.Generic;

//-----------------------------------
// PlayerQuickbarItemResolver
// - 输入：玩家“根容器”列表（Backpack / Secure / Mech / Train / Turrets 等）
// - 内部：递归遍历每个容器中的 item，若 item.HasInnerInventory() 则继续遍历子容器
// - 提供：
//   1) instanceGuid -> LootDataInstance
//   2) staticGuid -> 找可用同类替代（优先数量多）
//   3) IsPlayerOwnedItem：判定 item 是否属于玩家树（避免箱子物品被绑）
//-----------------------------------
public class PlayerQuickbarItemResolver
{
    private readonly List<InventoryDataInstance> m_PlayerRootInventories = new List<InventoryDataInstance>();

    // 用于判定“玩家拥有”的 inventory guid 集
    private readonly HashSet<string> m_PlayerInventoryGuidSet = new HashSet<string>();

    public void SetPlayerRootInventories(List<InventoryDataInstance> roots)
    {
        m_PlayerRootInventories.Clear();
        m_PlayerInventoryGuidSet.Clear();

        if (roots == null)
            return;

        for (int i = 0; i < roots.Count; i++)
        {
            InventoryDataInstance inv = roots[i];
            if (inv == null)
                continue;

            m_PlayerRootInventories.Add(inv);

            string guid = inv.GetInstanceGuid();
            if (!string.IsNullOrEmpty(guid))
                m_PlayerInventoryGuidSet.Add(guid);
        }

        // 同时把所有子容器 guid 也记进 set（用于 IsPlayerOwnedItem）
        HashSet<string> visited = new HashSet<string>();
        for (int i = 0; i < m_PlayerRootInventories.Count; i++)
            CollectAllInventoryGuidsRecursive(m_PlayerRootInventories[i], visited);
    }

    public bool IsPlayerOwnedItem(LootDataInstance item)
    {
        if (item == null)
            return false;

        InventoryDataInstance inv = item.GetInventoryDataInstance();
        if (inv == null)
            return false;

        string invGuid = inv.GetInstanceGuid();
        if (string.IsNullOrEmpty(invGuid))
            return false;

        return m_PlayerInventoryGuidSet.Contains(invGuid);
    }

    public LootDataInstance ResolveByInstanceGuid(string instanceGuid)
    {
        if (string.IsNullOrEmpty(instanceGuid))
            return null;

        for (int i = 0; i < m_PlayerRootInventories.Count; i++)
        {
            LootDataInstance found = ResolveInInventoryTree(m_PlayerRootInventories[i], instanceGuid, new HashSet<string>());
            if (found != null)
                return found;
        }
        return null;
    }

    public LootDataInstance FindReplacementUsableByStaticGuid(string staticGuid, string excludeInstanceGuid)
    {
        if (string.IsNullOrEmpty(staticGuid))
            return null;

        LootDataInstance best = null;
        int bestCount = -1;

        for (int i = 0; i < m_PlayerRootInventories.Count; i++)
        {
            FindBestReplacementInTree(
                m_PlayerRootInventories[i],
                staticGuid,
                excludeInstanceGuid,
                ref best,
                ref bestCount,
                new HashSet<string>());
        }

        return best;
    }

    // -------------------------
    // 递归：按 instanceGuid 查
    // -------------------------
    private LootDataInstance ResolveInInventoryTree(InventoryDataInstance inv, string instanceGuid, HashSet<string> visitedInvGuids)
    {
        if (inv == null)
            return null;

        string invGuid = inv.GetInstanceGuid();
        if (!string.IsNullOrEmpty(invGuid))
        {
            if (visitedInvGuids.Contains(invGuid))
                return null;
            visitedInvGuids.Add(invGuid);
        }

        int n = inv.GetSlotCount();
        for (int s = 0; s < n; s++)
        {
            LootDataInstance item = inv.GetItemAt(s);
            if (item == null)
                continue;

            if (item.GetInstanceGuid() == instanceGuid)
                return item;

            if (item.HasInnerInventory())
            {
                InventoryDataInstance inner = item.GetOrCreateInnerInventory();
                LootDataInstance innerFound = ResolveInInventoryTree(inner, instanceGuid, visitedInvGuids);
                if (innerFound != null)
                    return innerFound;
            }
        }

        return null;
    }

    // -------------------------
    // 递归：找同类可用替代（优先数量大）
    // -------------------------
    private void FindBestReplacementInTree(
        InventoryDataInstance inv,
        string staticGuid,
        string excludeInstanceGuid,
        ref LootDataInstance best,
        ref int bestCount,
        HashSet<string> visitedInvGuids)
    {
        if (inv == null)
            return;

        string invGuid = inv.GetInstanceGuid();
        if (!string.IsNullOrEmpty(invGuid))
        {
            if (visitedInvGuids.Contains(invGuid))
                return;
            visitedInvGuids.Add(invGuid);
        }

        int n = inv.GetSlotCount();
        for (int s = 0; s < n; s++)
        {
            LootDataInstance item = inv.GetItemAt(s);
            if (item == null || item.GetStaticData() == null)
                continue;

            if (item.GetStaticData().AssetGuid == staticGuid)
            {
                if (item.CanUse())
                {
                    string insGuid = item.GetInstanceGuid();
                    if (string.IsNullOrEmpty(excludeInstanceGuid) || insGuid != excludeInstanceGuid)
                    {
                        int count = item.GetCount();
                        if (count > bestCount)
                        {
                            bestCount = count;
                            best = item;
                        }
                    }
                }
            }

            if (item.HasInnerInventory())
            {
                InventoryDataInstance inner = item.GetOrCreateInnerInventory();
                FindBestReplacementInTree(inner, staticGuid, excludeInstanceGuid, ref best, ref bestCount, visitedInvGuids);
            }
        }
    }

    private void CollectAllInventoryGuidsRecursive(InventoryDataInstance inv, HashSet<string> visited)
    {
        if (inv == null)
            return;

        string invGuid = inv.GetInstanceGuid();
        if (!string.IsNullOrEmpty(invGuid))
        {
            if (visited.Contains(invGuid))
                return;
            visited.Add(invGuid);
            m_PlayerInventoryGuidSet.Add(invGuid);
        }

        int n = inv.GetSlotCount();
        for (int s = 0; s < n; s++)
        {
            LootDataInstance item = inv.GetItemAt(s);
            if (item == null)
                continue;

            if (item.HasInnerInventory())
            {
                InventoryDataInstance inner = item.GetOrCreateInnerInventory();
                CollectAllInventoryGuidsRecursive(inner, visited);
            }
        }
    }
}
