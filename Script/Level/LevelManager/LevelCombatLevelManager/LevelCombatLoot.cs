using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// LevelCombatLoot
//-----------------------------------
public class LevelCombatLoot
{
    private readonly LevelCombatLevelManager m_Manager;
    //-----------------------------------
    // 运行时实例
    //-----------------------------------
    private readonly Dictionary<string, InventoryDataInstance> m_ContainersById =
        new Dictionary<string, InventoryDataInstance>();

    private readonly Dictionary<string, LootDataInstance> m_LooseItemsById =
        new Dictionary<string, LootDataInstance>();

    public LevelCombatLoot(LevelCombatLevelManager manager)
    {
        m_Manager = manager;
    }
 
    //-----------------------------------
    // 对外查询接口（供交互/生成用）
    //-----------------------------------
    public InventoryDataInstance GetContainer(string id)
    {
        InventoryDataInstance data;
        if (m_ContainersById.TryGetValue(id, out data))
            return data;
        return null;
    }

    public LootDataInstance GetLooseItem(string id)
    {
        LootDataInstance data;
        if (m_LooseItemsById.TryGetValue(id, out data))
            return data;
        return null;
    }

    public void AddContainer(InventoryDataInstance container)
    {
        m_ContainersById[container.GetInstanceGuid()] = container;
    }
    public void AddLooseItem(LootDataInstance loot)
    {
        m_LooseItemsById[loot.GetInstanceGuid()] = loot;
    }

    public IReadOnlyDictionary<string, InventoryDataInstance> GetAllContainers()
    {
        return m_ContainersById;
    }

    public IReadOnlyDictionary<string, LootDataInstance> GetAllLooseItems()
    {
        return m_LooseItemsById;
    }

    //-----------------------------------
    // 运行时修改接口（拾取 / 清除）
    //-----------------------------------
    public bool RemoveLooseItem(LootDataInstance loot)
    {
        return m_LooseItemsById.Remove(loot.GetInstanceGuid());
    }

    // 之后可以加：
    // - 标记容器已被搜索/清空
    // - 刷新随机战利品
    // - 存档/读档序列化

    public void OpenInventoryGameObject(InventoryGameObject inventoryGameObject)
    {
        ItemPromptPanel ItemPanel = LevelUIManager.Instance.m_CommonUI.m_ItemPromptPanel;
        if (ItemPanel.IsAnimating()) { return; }
        ItemPanel.Show_Backpack_To_LootContainer(inventoryGameObject.GetData());
        if (ItemPanel.IsShown())
        {
            GameMain.Instance.PauseGame(false);
            ItemPanel.HidePop(0.5f);
            LevelPostProcessManager.Instance.SetMenuOpen(false);
            LevelUIManager.Instance.m_CommonUI.m_QuickbarPanel.transform.SetParent(LevelUIManager.Instance.m_CommonUI.transform);
            GameMain.Instance.RequestLockCursor(true, GameMain.LockLevel.ItemPanel);
            GameMain.Instance.RequestBlockInput(false, GameMain.LockLevel.ItemPanel);
        }

        else
        {
            GameMain.Instance.PauseGame(true);
            LevelPostProcessManager.Instance.SetMenuOpen(true);
            LevelUIManager.Instance.m_CommonUI.m_QuickbarPanel.transform.SetParent(ItemPanel.GetRoot());
            ItemPanel.ShowPop(0.5f);
            GameMain.Instance.RequestLockCursor(false, GameMain.LockLevel.ItemPanel);
            GameMain.Instance.RequestBlockInput(true, GameMain.LockLevel.ItemPanel);
        }
    }
    public bool PickLootGameObject(LootGameObject lootGameObject)
    {
        int count = lootGameObject.GetInstanceData().GetCount();
        int count_picked = GlobalProfileManager.Instance.ActiveProfile.m_Backpack.AutoPlace(lootGameObject.GetInstanceData());
        if(count - count_picked == 0)
        {
            RemoveLooseItem(lootGameObject.GetInstanceData());
            return true;
        }
        return false;
    }

    public void CreateLootGameObjectByDataInstance(LootDataInstance item, Vector3 pos, Quaternion rot)
    {
        GenericObjectHandle handler = GenericPoolingManager.Instance.GetItem(GenericPoolingManager.GenericType.Item, item.GetStaticData().GetResGuid());
        LootGameObject loot = handler.GetComponent<LootGameObject>();
        loot.gameObject.SetActive(true);
        loot.SetPosition(pos);
        loot.SetRotation(rot);
        
        loot.BindData(item);
        // 4) 注册到 LevelCombatLoot（走正常流程）
        AddLooseItem(item);
    }
}
