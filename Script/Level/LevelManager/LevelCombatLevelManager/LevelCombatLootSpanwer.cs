using System;
using System.Collections.Generic;
using UnityEngine;

public class LevelCombatLootSpawner
{
    private readonly LevelCombatLevelManager m_Manager;
    public LevelCombatLootSpawner(LevelCombatLevelManager manager)
    {
        m_Manager = manager;
    }
    private int m_RaidSeed = 12345;

    private List<LootSpawnRegion> m_Regions;

    //private bool m_HasSpawned = false;

    //-----------------------------------
    // 外部接口
    //-----------------------------------
    public void SetRaidSeed(int raidSeed)
    {
        m_RaidSeed = raidSeed;
    }
    public void SpawnAllRegions(List<LootSpawnRegion> regions, Transform parentNode)
    {
        m_Regions = regions;

        if (m_Regions == null || m_Regions.Count == 0)
        {
            Debug.LogWarning("[LootSpawnerSystem] 没有任何 LootSpawnRegion。");
            return;
        }

        System.Random random = new System.Random(m_RaidSeed);

        for (int i = 0; i < m_Regions.Count; i++)
        {
            LootSpawnRegion region = m_Regions[i];
            if (region == null)
            {
                continue;
            }

            // 以 LootSpawnerSystem 自身为箱子 parent，也可以换成指定根节点
            region.SpawnContainers(
                random,
                m_RaidSeed,
                parentNode
            );
        }
    }
}
