//-----------------------------------
// GlobalGameManager
//-----------------------------------
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GlobalGameManager : MonoBehaviour
{
    public static GlobalGameManager Instance { get; private set; }

    public GlobalGameUpgradeManager m_GlobalGameUpgradeManager;
    public GlobalGameShopManager m_GlobalGameShopManager;
    public GlobalSystemUpgradeManager m_GlobalSystemUpgradeManager;
    public GlobalGameEconomyManager m_GlobalGameEconomyManager;
    public GlobalGameMailboxManager m_GlobalGameMailboxManager;
    public GlobalGameRaidManager m_GlobalGameRaidManager;
    public GlobalGameTaskManager m_GlobalGameTaskManager;
    public GlobalGameTradeManager m_GlobalGameTradeManager;
    public GlobalGameRewardManager m_GlobalGameRewardManager;
    //-----------------------------------
    // Awake：单例；重复创建时仅初始化已有实例
    //-----------------------------------
    void Awake()
    {
        if (Instance != null)
        {
            Instance.Initialize();
            Destroy(gameObject);
            return;
        }
        Instance = this;
        Initialize();
    }

    //-----------------------------------
    // Initialize：建立池
    //-----------------------------------
    protected void Initialize()
    {

    }

    public void PostLoadProfile()
    {
        m_GlobalGameUpgradeManager = new GlobalGameUpgradeManager();
        m_GlobalGameShopManager = new GlobalGameShopManager();
        m_GlobalSystemUpgradeManager = new GlobalSystemUpgradeManager();
        m_GlobalGameEconomyManager = new GlobalGameEconomyManager();
        m_GlobalGameMailboxManager = new GlobalGameMailboxManager();
        m_GlobalGameRaidManager = new GlobalGameRaidManager();
        m_GlobalGameTaskManager = new GlobalGameTaskManager();
        m_GlobalGameTradeManager = new GlobalGameTradeManager();
        m_GlobalGameRewardManager = new GlobalGameRewardManager();

        m_GlobalGameUpgradeManager.PostLoadProfile();
        m_GlobalSystemUpgradeManager.PostLoadProfile();
        m_GlobalGameShopManager.PostLoadProfile();
        m_GlobalGameEconomyManager.PostLoadProfile();
        m_GlobalGameMailboxManager.PostLoadProfile();
        m_GlobalGameRaidManager.PostLoadProfile();
        m_GlobalGameTaskManager.PostLoadProfile();
        m_GlobalGameTradeManager.PostLoadProfile();
        m_GlobalGameRewardManager.PostLoadProfile();
    }
}
