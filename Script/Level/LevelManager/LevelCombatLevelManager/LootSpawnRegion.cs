using System;
using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class LootSpawnRegion : MonoBehaviour
{
    //-----------------------------------
    // 内部 Spawn 点数据（不占 GameObject）
    //-----------------------------------
    [Serializable]
    public class LootSpawnPointData
    {
        public Vector3 m_LocalPosition = Vector3.zero;
        public Vector3 m_LocalEulerAngles = Vector3.zero;

        [Range(0.0f, 1.0f)]
        public float m_BaseSpawnProbability = 1.0f;

        [SpawnRegionKey]
        public string m_SpawnRegionGuid;
    }

    //-----------------------------------
    // Region 基本配置
    //-----------------------------------
    [Header("Region Identity")]
    [SerializeField] private int m_RegionId = 0;

    [Header("Region Container Budget")]
    [SerializeField] private int m_MinContainers = 0;
    [SerializeField] private int m_MaxContainers = 3;

    [Header("Spawn Points")]
    [SerializeField] private List<LootSpawnPointData> m_SpawnPoints = new List<LootSpawnPointData>();

    [Header("Debug Gizmos")]
    [SerializeField] private bool m_DrawGizmos = true;
    [SerializeField] private Color m_GizmoColor = Color.yellow;
    [SerializeField] private float m_GizmoSize = 1.0f;

    //-----------------------------------
    // 对外访问
    //-----------------------------------
    public int RegionId
    {
        get { return m_RegionId; }
    }

    public int MinContainers
    {
        get { return m_MinContainers; }
    }

    public int MaxContainers
    {
        get { return m_MaxContainers; }
    }

    public List<LootSpawnPointData> SpawnPoints
    {
        get { return m_SpawnPoints; }
    }

    //-----------------------------------
    // 由 LootSpawnerSystem 调用
    // 在本 Region 内按权重选择若干点实例化箱子
    //-----------------------------------
    public void SpawnContainers(System.Random random,
                               int raidSeed,
                               Transform parentRoot)
    {
        if (m_SpawnPoints == null || m_SpawnPoints.Count == 0)
        {
            return;
        }

        int minCount = m_MinContainers;
        int maxCount = m_MaxContainers;

        if (minCount < 0)
        {
            minCount = 0;
        }

        if (maxCount < minCount)
        {
            maxCount = minCount;
        }

        if (maxCount > m_SpawnPoints.Count)
        {
            maxCount = m_SpawnPoints.Count;
        }

        if (maxCount <= 0)
        {
            return;
        }

        int targetCount = random.Next(minCount, maxCount + 1);
        if (targetCount <= 0)
        {
            return;
        }

        List<int> availableIndices = new List<int>();
        for (int i = 0; i < m_SpawnPoints.Count; i++)
        {
            availableIndices.Add(i);
        }

        for (int spawnIndex = 0; spawnIndex < targetCount; spawnIndex++)
        {
            if (availableIndices.Count == 0)
            {
                break;
            }

            int chosenIndex = ChooseIndexWeighted(availableIndices, random);

            if (chosenIndex < 0)
            {
                break;
            }

            LootSpawnPointData point = m_SpawnPoints[chosenIndex];

            // 实例化箱子
            SpawnSingleContainer(point, chosenIndex, random, raidSeed, parentRoot);

            // 该点用掉后移除
            availableIndices.Remove(chosenIndex);
        }
    }

    //-----------------------------------
    // 实例化单个箱子
    //-----------------------------------
    private void SpawnSingleContainer(LootSpawnPointData point,
                                      int pointIndex,
                                      System.Random random,
                                      int raidSeed,
                                      Transform parentRoot)
    {
        if (point == null)
        {
            return;
        }
        DataAssetLootBoxTemplate lootBoxTemplate = ResolveTemplate(point, random);
        /*
        if (string.IsNullOrEmpty(point.m_LootBoxTemplateGuid))
        {
            Debug.LogWarningFormat(this,
                "[LootSpawnRegion] Region {0} 的 SpawnPoint {1} 未设置 m_LootBoxTemplateGuid。",
                m_RegionId, pointIndex);
            return;
        }

        //-----------------------------------
        // 1) 查 LootBoxTemplate
        //-----------------------------------
        DataAssetLootBoxTemplate lootBoxTemplate =
            GlobalStaticDataManager.Instance.m_GlobalLootBoxTemplateDatabase.GetByGuid(point.m_LootBoxTemplateGuid);

        if (lootBoxTemplate == null)
        {
            Debug.LogWarningFormat(this,
                "[LootSpawnRegion] Region {0} 的 SpawnPoint {1} 找不到 LootBoxTemplate，Guid={2}",
                m_RegionId, pointIndex, point.m_LootBoxTemplateGuid);
            return;
        }
        */
        //-----------------------------------
        // 2) 取容器静态数据
        //-----------------------------------
        DataAssetInventory invStatic = lootBoxTemplate.GetInventoryStatic();
        if (invStatic == null)
        {
            Debug.LogWarningFormat(this,
                "[LootSpawnRegion] Region {0} 的 SpawnPoint {1} 的 LootBoxTemplate 未设置 InventoryStatic。",
                m_RegionId, pointIndex);
            return;
        }

        //-----------------------------------
        // 3) 计算世界位姿
        //-----------------------------------
        Transform regionTransform = transform;

        Vector3 worldPos = regionTransform.TransformPoint(point.m_LocalPosition);
        Quaternion localRot = Quaternion.Euler(point.m_LocalEulerAngles);
        Quaternion worldRot = regionTransform.rotation * localRot;

        //-----------------------------------
        // 4) 创建实例数据
        //-----------------------------------
        InventoryDataInstance invData = new InventoryDataInstance();
        invData.SetStaticData(invStatic);
        invData.SetSearched(false);
        invData.SetWorldPlacement(worldPos, worldRot.eulerAngles);

        //-----------------------------------
        // 5) 实例化容器外壳
        //-----------------------------------
        GameObject prefab = PrefabManager.Instance.GetPrefab(PrefabGroup.LootInventory, invStatic.m_ResName);
        if (prefab == null)
        {
            Debug.LogWarningFormat(this,
                "[LootSpawnRegion] Region {0} 的 SpawnPoint {1} 找不到容器 Prefab，resName={2}",
                m_RegionId, pointIndex, invStatic.m_ResName);
            return;
        }

        GameObject instance = GameObject.Instantiate(
            prefab,
            worldPos,
            worldRot,
            parentRoot
        );

        if (instance == null)
        {
            Debug.LogWarningFormat(this,
                "[LootSpawnRegion] Region {0} 的 SpawnPoint {1} 容器实例化失败。",
                m_RegionId, pointIndex);
            return;
        }

        //-----------------------------------
        // 6) 绑定到场景外壳
        //-----------------------------------
        InventoryGameObject igo = instance.GetComponentInChildren<InventoryGameObject>();
        if (igo == null)
        {
            Debug.LogWarningFormat(this,
                "[LootSpawnRegion] Region {0} 的 SpawnPoint {1} 的 prefab={2} 缺少 InventoryGameObject。",
                m_RegionId, pointIndex, prefab.name);
            GameObject.Destroy(instance);
            return;
        }

        igo.BindData(invData);

        //-----------------------------------
        // 7) 注册到关卡 Loot 容器管理
        //-----------------------------------
        LevelCombatLevelManager.Instance.m_LevelCombatLoot.AddContainer(invData);

        //-----------------------------------
        // 8) 构造稳定 seed，并生成内容
        //-----------------------------------
        int containerSeed = raidSeed
                            ^ (m_RegionId * 73856093)
                            ^ (pointIndex * 19349663);

        invData.GenerateLootFromTemplateWithSeed(lootBoxTemplate, containerSeed);
    }

    //-----------------------------------
    // 按权重在 availableIndices 中选一个点的索引
    //-----------------------------------
    private int ChooseIndexWeighted(List<int> availableIndices, System.Random random)
    {
        float totalWeight = 0.0f;

        for (int i = 0; i < availableIndices.Count; i++)
        {
            int index = availableIndices[i];
            if (index < 0 || index >= m_SpawnPoints.Count)
            {
                continue;
            }

            LootSpawnPointData point = m_SpawnPoints[index];
            if (point == null)
            {
                continue;
            }

            float weight = GetPointWeight(point);
            if (weight <= 0.0f)
            {
                continue;
            }

            totalWeight += weight;
        }

        if (totalWeight <= 0.0f)
        {
            return -1;
        }

        float roll = (float)(random.NextDouble() * totalWeight);
        float accum = 0.0f;

        for (int i = 0; i < availableIndices.Count; i++)
        {
            int index = availableIndices[i];
            if (index < 0 || index >= m_SpawnPoints.Count)
            {
                continue;
            }

            LootSpawnPointData point = m_SpawnPoints[index];
            if (point == null)
            {
                continue;
            }

            float weight = GetPointWeight(point);
            if (weight <= 0.0f)
            {
                continue;
            }

            accum += weight;
            if (roll <= accum)
            {
                return index;
            }
        }

        // 保险：总归给一个合法的
        if (availableIndices.Count > 0)
        {
            return availableIndices[availableIndices.Count - 1];
        }

        return -1;
    }

    //-----------------------------------
    // 点的最终权重 = BaseSpawnProbability * TierWeight
    //-----------------------------------
    private float GetPointWeight(LootSpawnPointData point)
    {
        return point.m_BaseSpawnProbability;
    }
    private DataAssetLootBoxTemplate ResolveTemplate(LootSpawnPointData point, System.Random random)
    {
        if (point == null || String.IsNullOrEmpty(point.m_SpawnRegionGuid))
        {
            return null;
        }

        // 新配置优先
        DataAssetSpawnRegion sr = GlobalStaticDataManager.Instance.m_GlobalSpawnRegionDatabase.GetByGuid(point.m_SpawnRegionGuid);
        if (sr == null)
        {
            Debug.LogError("[LootSpawnRegion] ResolveTemplate failed: can't find SpawnRegion with guid=" + point.m_SpawnRegionGuid);
        }
        List<DataAssetSpawnRegion.LootBoxTemplateWeightEntry> lootBoxTemplates =  sr.m_LootBoxTemplates;
        if (lootBoxTemplates != null && lootBoxTemplates.Count > 0)
        {
            float totalWeight = 0.0f;
            for (int i = 0; i < lootBoxTemplates.Count; i++)
            {
                DataAssetSpawnRegion.LootBoxTemplateWeightEntry entry = lootBoxTemplates[i];
                if (entry == null)
                {
                    continue;
                }

                if (string.IsNullOrEmpty(entry.m_LootBoxTemplateGuid))
                {
                    continue;
                }

                if (entry.m_Weight <= 0.0f)
                {
                    continue;
                }

                totalWeight += entry.m_Weight;
            }

            if (totalWeight > 0.0f)
            {
                float roll = (float)(random.NextDouble() * totalWeight);
                float accum = 0.0f;

                for (int i = 0; i < lootBoxTemplates.Count; i++)
                {
                    DataAssetSpawnRegion.LootBoxTemplateWeightEntry entry = lootBoxTemplates[i];
                    if (entry == null)
                    {
                        continue;
                    }

                    if (string.IsNullOrEmpty(entry.m_LootBoxTemplateGuid))
                    {
                        continue;
                    }

                    if (entry.m_Weight <= 0.0f)
                    {
                        continue;
                    }

                    accum += entry.m_Weight;
                    if (roll <= accum)
                    {
                        return GlobalStaticDataManager.Instance.m_GlobalLootBoxTemplateDatabase.GetByGuid(entry.m_LootBoxTemplateGuid);
                    }
                }
            }
        }

        return null;
    }
    //-----------------------------------
    // Gizmo 可视化
    //-----------------------------------
    private void OnDrawGizmos()
    {
        if (!m_DrawGizmos || m_SpawnPoints == null)
        {
            return;
        }

        Transform regionTransform = transform;

        //=========================
        // 1) Region 本体的 Gizmo
        //=========================
        Gizmos.color = m_GizmoColor;
        float regionSize = m_GizmoSize * 1.5f;
        Gizmos.DrawWireCube(regionTransform.position, Vector3.one * regionSize);

#if UNITY_EDITOR
        // 在 Region 上方标个名：Region X
        Handles.color = m_GizmoColor;
        Vector3 labelPosRegion = regionTransform.position + Vector3.up * (regionSize * 0.7f);
        Handles.Label(labelPosRegion, string.Format("Region {0}", m_RegionId));
#endif

        //=========================
        // 2) SpawnPoint 的 Gizmo
        //=========================

        // 先保存一下原来的 matrix，防止污染
        Matrix4x4 oldMatrix = Gizmos.matrix;

        for (int i = 0; i < m_SpawnPoints.Count; i++)
        {
            LootSpawnPointData point = m_SpawnPoints[i];
            if (point == null)
            {
                continue;
            }

            Vector3 localPos = point.m_LocalPosition;
            Quaternion localRot = Quaternion.Euler(point.m_LocalEulerAngles);

            // 使用 Region 的矩阵 * 每个点的局部矩阵
            Matrix4x4 matrix =
                regionTransform.localToWorldMatrix *
                Matrix4x4.TRS(localPos, localRot, Vector3.one);

            // 让后续的 Gizmos 操作都在这个局部坐标系下
            Gizmos.matrix = matrix;
            
            float pointSize = Mathf.Max(0.8f, m_GizmoSize * 5.0f);

            // 2.1 小方块（代表点的“位置”，颜色和 Region 区分开）
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(Vector3.zero, Vector3.one * pointSize);

            // 2.2 画一套“迷你坐标轴”代表这个点的朝向
            float axisLen = pointSize * 1.6f;

            // X - 红
            Gizmos.color = Color.red;
            Gizmos.DrawLine(Vector3.zero, Vector3.right * axisLen);
            // Y - 绿
            Gizmos.color = Color.green;
            Gizmos.DrawLine(Vector3.zero, Vector3.up * axisLen);
            // Z - 蓝
            Gizmos.color = Color.blue;
            Gizmos.DrawLine(Vector3.zero, Vector3.forward * axisLen);

#if UNITY_EDITOR
            // 2.3 在世界空间标个编号，方便识别
            Vector3 worldPos = matrix.MultiplyPoint3x4(Vector3.zero);
            Vector3 labelPos = worldPos + Vector3.up * (axisLen * 0.7f);

            Handles.color = Color.white;
            Handles.Label(labelPos, string.Format("#{0}", i));
#endif
        }

        // 恢复 Gizmos.matrix
        Gizmos.matrix = oldMatrix;
    }
}
