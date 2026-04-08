using System;
using System.Collections.Generic;
using UnityEngine;

//----------------------------------------------
//静态数据管理器 - 负责加载和提供所有静态 Asset 数据
//----------------------------------------------
public class GlobalStaticDataManager : MonoBehaviour
{
    public static GlobalStaticDataManager Instance { get; private set; }
 
    [Header("配置资源")]
    public GlobalUnitDatabase m_GlobalUnitDatabase;
    public GlobalPlayerWeaponDatabase m_GlobalPlayerWeaponDatabase;
    public GlobalWaveScheduleDatabase m_GlobalWaveScheduleDatabase;
    public GlobalTeamDatabase m_GlobalTeamDatabase;
    public GlobalTeamGroupDatabase m_GlobalTeamGroupDatabase;
    public GlobalBuffDatabase m_GlobalBuffDatabase;
    public GlobalLootDatabase m_GlobalLootDatabase;
    public GlobalLootGroupDatabase m_GlobalLootGroupDatabase;
    public GlobalLootBoxTemplateDatabase m_GlobalLootBoxTemplateDatabase;
    public GlobalSpawnRegionDatabase m_GlobalSpawnRegionDatabase;
    public GlobalInventoryDatabase m_GlobalInventoryDatabase;
    public GlobalConversationDatabase m_GlobalConversationDatabase;
    public GlobalUpgradeTreeDatabase m_GlobalUpgradeTreeDatabase;
    public GlobalRecipeDatabase m_GlobalRecipeDatabase;

    //task
    public GlobalTaskDatabase m_GlobalTaskDatabase;
    public GlobalTaskDatabase m_GlobalContractTaskDatabase;
    public GlobalTaskDatabase m_GlobalExploreTaskDatabase;
    public GlobalTaskDatabase m_GlobalIntelTaskDatabase;

    public GlobalShopDatabase m_GlobalShopDatabase;
    //public GlobalWorkshopDatabase m_GlobalWorkshopDatabase;
    public GlobalShopOfferDatabase m_GlobalShopOfferDatabase;

    //reward
    public GlobalRewardDatabase m_GlobalRewardDatabase;
    public GlobalRewardGroupDatabase m_GlobalRewardGroupDatabase;

    public GlobalChunkDatabase m_GlobalChunkDatabaseObjective;
    public GlobalChunkDatabase m_GlobalChunkDatabaseConnection;

    public AIDirectorDataAsset m_AIDirectorAsset;

    public MainlineTaskSequence m_MainlineTaskSequence;
    
    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        InitAllStaticData();
    }
    //----------------------------------------------
    //InitAllStaticData
    //----------------------------------------------
    private void InitAllStaticData()
    {
        m_GlobalUnitDatabase.BuildIndex();
        m_GlobalPlayerWeaponDatabase.BuildIndex();
        m_GlobalWaveScheduleDatabase.BuildIndex();
        m_GlobalTeamDatabase.BuildIndex();
        m_GlobalTeamGroupDatabase.BuildIndex();
        m_GlobalBuffDatabase.BuildIndex();
        m_GlobalLootDatabase.BuildIndex();
        m_GlobalLootGroupDatabase.BuildIndex();
        m_GlobalLootBoxTemplateDatabase.BuildIndex();
        m_GlobalSpawnRegionDatabase.BuildIndex();
        m_GlobalInventoryDatabase.BuildIndex();
        m_GlobalConversationDatabase.BuildIndex();
        m_GlobalUpgradeTreeDatabase.BuildIndex();
        m_GlobalRecipeDatabase.BuildIndex();
        m_GlobalTaskDatabase.BuildIndex();
        m_GlobalContractTaskDatabase.BuildIndex();
        m_GlobalExploreTaskDatabase.BuildIndex();
        m_GlobalIntelTaskDatabase.BuildIndex();
        m_GlobalShopDatabase.BuildIndex();
        m_GlobalShopOfferDatabase.BuildIndex();
        m_GlobalRewardDatabase.BuildIndex();
        m_GlobalRewardGroupDatabase.BuildIndex();
    }
}
