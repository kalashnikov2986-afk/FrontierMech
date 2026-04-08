using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// LootInventorySceneBootstrap_IntoManager
// - 仅测试用途：把场景中的 Inventory/Loot GO 绑定到工程静态数据
// - 并将生成的 DataInstance 注册进 LevelCombatLevelManager.Instance.m_LevelCombatLoot
// - 只暴露 4 个字段（你要求的）
//-----------------------------------
public class LootInventoryTester : MonoBehaviour
{
    [Header("Scene Objects (Placed in Scene)")]
    public List<InventoryGameObject> m_InventoryGameObject = new List<InventoryGameObject>();
    public List<LootGameObject> m_LootGameObject = new List<LootGameObject>();

    [Header("Static Data (Project Assets)")]
    public List<DataAssetInventory> m_InventoryStatic = new List<DataAssetInventory>();
    public List<DataAssetLoot> m_LootStatic = new List<DataAssetLoot>();

    private void Start()
    {
        BindInventories();
        BindLoots();
    }

    //-----------------------------------
    // 容器：创建实例 → 绑定 GO → 注册到 m_LevelCombatLoot
    //-----------------------------------
    private void BindInventories()
    {
        int staticCount = m_InventoryStatic != null ? m_InventoryStatic.Count : 0;
        if (m_InventoryGameObject == null || m_InventoryGameObject.Count == 0 || staticCount == 0)
            return;

        LevelCombatLevelManager mgr = LevelCombatLevelManager.Instance;
        LevelCombatLoot lootSys = mgr != null ? mgr.m_LevelCombatLoot : null;

        for (int i = 0; i < m_InventoryGameObject.Count; i++)
        {
            InventoryGameObject igo = m_InventoryGameObject[i];
            if (!igo) continue;

            // 若已绑定数据，直接走注册（便于手动预绑的场景）
            InventoryDataInstance exist = igo.GetInstanceData();
            if (exist != null)
            {
                exist.EnsureGuid();
                lootSys?.AddContainer(exist); // 注册到关卡战利品系统
                continue;
            }

            // 用索引轮转静态模板，方便批量测试
            DataAssetInventory invStatic = m_InventoryStatic[i % staticCount];
            if (!invStatic) continue;

            // 1) 创建实例数据（记得生成 Guid）
            InventoryDataInstance invData = new InventoryDataInstance();
            invData.SetStaticData(invStatic);
            // 2) 写入场景位姿（若你的 InventoryDataInstance 已提供该接口）
            //    若暂未实现，可先注释，无伤大雅。
            //if (HasWorldPlacementAPI(invData))
            {
                Vector3 pos = igo.transform.position;
                Vector3 euler = igo.transform.rotation.eulerAngles;
                invData.SetWorldPlacement(pos, euler);
            }

            // 3) 绑定到场景外壳
            igo.BindData(invData);

            // 4) 注册到 LevelCombatLoot（走正常流程）
            lootSys?.AddContainer(invData);
        }
    }

    //-----------------------------------
    // 散落物：创建实例 → 绑定 GO → 注册到 m_LevelCombatLoot
    //-----------------------------------
    private void BindLoots()
    {
        int staticCount = m_LootStatic != null ? m_LootStatic.Count : 0;
        if (m_LootGameObject == null || m_LootGameObject.Count == 0 || staticCount == 0)
            return;

        LevelCombatLevelManager mgr = LevelCombatLevelManager.Instance;
        LevelCombatLoot lootSys = mgr != null ? mgr.m_LevelCombatLoot : null;

        for (int i = 0; i < m_LootGameObject.Count; i++)
        {
            LootGameObject lgo = m_LootGameObject[i];
            if (!lgo) continue;

            // 已有数据则直接注册
            LootDataInstance exist = lgo.GetInstanceData();
            if (exist != null)
            {
                exist.EnsureGuid();
                lootSys?.AddLooseItem(exist);
                continue;
            }

            DataAssetLoot lootStatic = m_LootStatic[i % staticCount];
            if (!lootStatic) continue;

            // 1) 创建实例（此处 count=1、durability=0 作为测试默认）
            LootDataInstance lootData = new LootDataInstance(lootStatic, 1, 0f, true);
            //lootData.SetStaticData(lootStatic);
            // 如果是带内置容器的道具，可以在这里顺便初始化内嵌 Inventory（空容器即可）
            if (lootStatic.HasInnerInventory())
            {
                InventoryDataInstance innerInv = lootData.GetOrCreateInnerInventory();
            }
            // 2) 写入场景位姿（若 LootDataInstance 有世界放置API）
            //if (HasWorldPlacementAPI(lootData))
            if (lootStatic.GetMaxDurability() > 0f) // 简单判断一下
            {
                lootData.SetDurability(lootStatic.GetMaxDurability());
            }
            else if(lootStatic.GetMaxStack() > 1)
            {
                lootData.SetCount(lootStatic.GetMaxStack());
            }
            {
                Vector3 pos = lgo.transform.position;
                Vector3 euler = lgo.transform.rotation.eulerAngles;
                lootData.PlaceInWorld(pos, euler);
            }

            // 3) 绑定 GO
            lgo.BindData(lootData);

            // 4) 注册到 LevelCombatLoot（走正常流程）
            lootSys?.AddLooseItem(lootData);
        }
    }
}
