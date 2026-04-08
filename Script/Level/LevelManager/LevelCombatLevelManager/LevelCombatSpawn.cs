using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// LevelCombatSpawn
//-----------------------------------
public class LevelCombatSpawn
{
    private readonly LevelCombatLevelManager m_Manager;

    //private readonly List<WaveSpawnerBase> m_ActiveSpawners = new List<WaveSpawnerBase>();

    public LevelCombatSpawn(LevelCombatLevelManager manager)
    {
        m_Manager = manager;
    }

    public void SpawnSupplyDrop(string supplyID, GameObject dropPodPrefab, Vector3 pt, Action<InventoryGameObject> callback)
    {
        // 与原实现一致：用 Manager（MonoBehaviour）启动协程
        GameMain.Instance.StartCoroutine(SpawnSupplyDropRoutine(supplyID, dropPodPrefab, pt, callback));
    }
    public InventoryGameObject SpawnSupply(string supplyID, Vector3 pt)
    {
        //-----------------------------------
        // 1) 查 LootBoxTemplate（新的数据库索引）
        //-----------------------------------
        DataAssetLootBoxTemplate lootBoxTemplate =
            GlobalStaticDataManager.Instance.m_GlobalLootBoxTemplateDatabase.GetByGuid(supplyID);

        if (lootBoxTemplate == null)
        {
            Debug.LogWarning("[SupplyDropSpawner] LootBoxTemplate not found, supplyID=" + supplyID);
            return null;
        }

        //-----------------------------------
        // 2) 从 Template 取容器静态数据
        //-----------------------------------
        DataAssetInventory invStatic = lootBoxTemplate.GetInventoryStatic();
        if (invStatic == null)
        {
            Debug.LogWarning("[SupplyDropSpawner] InventoryStatic is null, supplyID=" + supplyID);
            return null;
        }

        //-----------------------------------
        // 3) 创建容器数据实例
        //-----------------------------------
        InventoryDataInstance invData = new InventoryDataInstance();
        invData.SetStaticData(invStatic);
        invData.SetSearched(false);
        invData.SetWorldPlacement(pt, Vector3.zero);

        //-----------------------------------
        // 4) 实例化容器外壳
        //-----------------------------------
        GameObject prefab = PrefabManager.Instance.GetPrefab(PrefabGroup.LootInventory, invStatic.m_ResName);
        if (prefab == null)
        {
            Debug.LogWarning("[SupplyDropSpawner] Container prefab not found, resName=" + invStatic.m_ResName);
            return null;
        }

        GameObject go = GameObject.Instantiate(prefab, pt, Quaternion.identity, null);

        InventoryGameObject igo = go.GetComponentInChildren<InventoryGameObject>();
        if (igo == null)
        {
            Debug.LogWarning("[SupplyDropSpawner] InventoryGameObject missing on prefab=" + prefab.name);
            GameObject.Destroy(go);
            return null;
        }

        //-----------------------------------
        // 5) 绑定数据
        //-----------------------------------
        igo.BindData(invData);

        //-----------------------------------
        // 6) 注册到关卡容器字典
        //-----------------------------------
        LevelCombatLevelManager.Instance.m_LevelCombatLoot.AddContainer(invData);

        //-----------------------------------
        // 7) 生成战利品
        //-----------------------------------
        int seed = 1234;
        System.Random random = new System.Random(seed);

        invData.GenerateLootFromTemplate(lootBoxTemplate, random);

        return igo;
    }

    private IEnumerator SpawnSupplyDropRoutine(string supplyID, GameObject dropPodPrefab, Vector3 pt, Action<InventoryGameObject> callback)
    {
        float elapsed = 0f;
        float timewait = 0f;
        Vector3 dropDir = Vector3.down;

        // 实例化 DropPod
        GameObject pod = GameObject.Instantiate(dropPodPrefab, pt, Quaternion.identity);
        DropPod podScript = pod.GetComponent<DropPod>();
        if (podScript != null)
        {
            podScript.StartDrop(pt, dropDir, () =>
            {
                InventoryGameObject supply = SpawnSupply(supplyID, pt);
                callback?.Invoke(supply);
            }, out float duration);

            if (timewait < duration) timewait = duration;

            // 原注释保持
            // LevelUIManager.Instance.m_CombatUI.m_CombatMiniMap.GetMinimap().PlayPrediction(pt, duration);
        }

        while (elapsed < timewait)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }
    }

    //-----------------------------------
    // 通过 Droppod 来延时执行（建塔/升级落地演出）
    //-----------------------------------
    public void SpawnTeamWithDropPod(GameObject dropPodPrefab, Vector3 targetPoint, Vector3 dropDir, Action onLanded)
    {
        if (dropPodPrefab == null)
        {
            Debug.LogWarning("DropPod prefab is null.");
            return;
        }

        GameObject podInstance = GameObject.Instantiate(dropPodPrefab, targetPoint, Quaternion.identity);
        DropPod dropPod = podInstance.GetComponent<DropPod>();
        if (dropPod != null)
        {
            dropPod.StartDrop(targetPoint, dropDir.normalized, onLanded, out float duration);
            // LevelUIManager.Instance?.m_CombatUI?.m_CombatMiniMap?.GetMinimap()?.PlayPrediction(targetPoint, duration);
        }
        else
        {
            Debug.LogError("DropPod component missing on prefab!");
            GameObject.Destroy(podInstance);
        }
    }

    internal void SpawnSupplyDrop(string v, object m_SupplyDropPrefab, Vector3 m_Pos, Action<InventoryGameObject> value)
    {
        throw new NotImplementedException();
    }
}