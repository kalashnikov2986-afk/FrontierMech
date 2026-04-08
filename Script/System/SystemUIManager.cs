using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//-------------------------------
// SystemUIManager
//-------------------------------
public class SystemUIManager : MonoBehaviour
{
    public TaskBoardPanel m_TaskPanel;
    public UIPanelLobby m_LobbyPanel;
    public UIPanelStorage m_SystemStoragePanel;
    
    public UIPanelShop m_ShopPanel;
    public UIPanelUpgrade m_UpgradePanel;
    public UIPanelWorkshop m_WorkshopPanel;
    public UIPanelBlackMarket m_BlackMarketPanel;

    public UIPanelMailbox m_MailboxPanel;
    public UIPanelCommon m_CommonPanel;

    public UIPanelMain m_MainPanel;

    public enum SubPanelEnum
    {
        LobbyPanel,
        TaskPanel,
        StoragePanel,
        ShopPanel,
        BlackMarketPanel,
        WorkshopPanel,
        UpgradePanel,
        MailboxPanel,
    }
    public static SystemUIManager Instance { get; private set; } // 单例模式

    void Awake()
    {
        // 初始化单例
        if (Instance == null)
        {
            Instance = this;
            Initialize();
        }
        else
        {
            Instance.Initialize();
        }
    }
    protected void Initialize()
    {
    
    }
    public void ShowLobbySubPanel(SubPanelEnum subPanel)
    {
        if(subPanel == SubPanelEnum.TaskPanel)
        {
            m_TaskPanel.ShowPanel(true);
            m_LobbyPanel.ShowPanel(false);
            m_SystemStoragePanel.ShowPanel(false);
            m_ShopPanel.ShowPanel(false);
            m_UpgradePanel.ShowPanel(false);
            m_WorkshopPanel.ShowPanel(false);
            m_BlackMarketPanel.ShowPanel(false);
            m_MailboxPanel.ShowPanel(false);

            SystemUIManager.Instance.m_CommonPanel.Bind(SystemUIManager.SubPanelEnum.TaskPanel, "task");
        }
        else if(subPanel == SubPanelEnum.StoragePanel)
        {
            m_TaskPanel.ShowPanel(false);
            m_LobbyPanel.ShowPanel(false);
            m_SystemStoragePanel.ShowPanel(true);
            m_ShopPanel.ShowPanel(false);
            m_UpgradePanel.ShowPanel(false);
            m_WorkshopPanel.ShowPanel(false);
            m_BlackMarketPanel.ShowPanel(false);
            m_MailboxPanel.ShowPanel(false);

            SystemUIManager.Instance.m_CommonPanel.Bind(SystemUIManager.SubPanelEnum.StoragePanel, "storage");
        }
        else if(subPanel == SubPanelEnum.ShopPanel)
        {
            m_TaskPanel.ShowPanel(false);
            m_LobbyPanel.ShowPanel(false);
            m_SystemStoragePanel.ShowPanel(false);
            m_ShopPanel.ShowPanel(true);
            m_UpgradePanel.ShowPanel(false);
            m_WorkshopPanel.ShowPanel(false);
            m_BlackMarketPanel.ShowPanel(false);
            m_MailboxPanel.ShowPanel(false);

            SystemUIManager.Instance.m_CommonPanel.Bind(SystemUIManager.SubPanelEnum.ShopPanel, "shop");
        }
        else if(subPanel == SubPanelEnum.UpgradePanel)
        {
            m_TaskPanel.ShowPanel(false);
            m_LobbyPanel.ShowPanel(false);
            m_SystemStoragePanel.ShowPanel(false);
            m_ShopPanel.ShowPanel(false);
            m_UpgradePanel.ShowPanel(true);
            m_WorkshopPanel.ShowPanel(false);
            m_BlackMarketPanel.ShowPanel(false);
            m_MailboxPanel.ShowPanel(false);

            SystemUIManager.Instance.m_CommonPanel.Bind(SystemUIManager.SubPanelEnum.UpgradePanel, "upgrade");
        }
        else if(subPanel == SubPanelEnum.WorkshopPanel)
        {
            m_TaskPanel.ShowPanel(false);
            m_LobbyPanel.ShowPanel(false);
            m_SystemStoragePanel.ShowPanel(false);
            m_ShopPanel.ShowPanel(false);
            m_UpgradePanel.ShowPanel(false);
            m_WorkshopPanel.ShowPanel(true);
            m_BlackMarketPanel.ShowPanel(false);
            m_MailboxPanel.ShowPanel(false);

            SystemUIManager.Instance.m_CommonPanel.Bind(SystemUIManager.SubPanelEnum.WorkshopPanel, "workshop");
        }
        else if(subPanel == SubPanelEnum.BlackMarketPanel)
        {
            m_TaskPanel.ShowPanel(false);
            m_LobbyPanel.ShowPanel(false);
            m_SystemStoragePanel.ShowPanel(false);
            m_ShopPanel.ShowPanel(false);
            m_UpgradePanel.ShowPanel(false);
            m_WorkshopPanel.ShowPanel(false);
            m_BlackMarketPanel.ShowPanel(true);
            m_MailboxPanel.ShowPanel(false);

            SystemUIManager.Instance.m_CommonPanel.Bind(SystemUIManager.SubPanelEnum.BlackMarketPanel, "blackmarket");
        }
        else if(subPanel == SubPanelEnum.MailboxPanel)
        {
            m_TaskPanel.ShowPanel(false);
            m_LobbyPanel.ShowPanel(false);
            m_SystemStoragePanel.ShowPanel(false);
            m_ShopPanel.ShowPanel(false);
            m_UpgradePanel.ShowPanel(false);
            m_WorkshopPanel.ShowPanel(false);
            m_BlackMarketPanel.ShowPanel(false);
            m_MailboxPanel.ShowPanel(true);

            SystemUIManager.Instance.m_CommonPanel.Bind(SystemUIManager.SubPanelEnum.MailboxPanel, "mailbox");
        }
    }
    public void ShowLobby()
    {
        m_MainPanel.ShowPanel(false);

        m_LobbyPanel.ShowPanel(true);
        m_CommonPanel.ShowPanel(true);

        m_TaskPanel.ShowPanel(false);
        m_SystemStoragePanel.ShowPanel(false);
        m_ShopPanel.ShowPanel(false);
        m_UpgradePanel.ShowPanel(false);
        m_WorkshopPanel.ShowPanel(false);
        m_BlackMarketPanel.ShowPanel(false);
        m_MailboxPanel.ShowPanel(false);

        SystemUIManager.Instance.m_CommonPanel.Bind(SystemUIManager.SubPanelEnum.LobbyPanel, "lobby");
    }

    public void ShowMain()
    {
        m_MainPanel.ShowPanel(true);

        m_LobbyPanel.ShowPanel(false);
        m_CommonPanel.ShowPanel(false);

        m_TaskPanel.ShowPanel(false);
        m_SystemStoragePanel.ShowPanel(false);
        m_ShopPanel.ShowPanel(false);
        m_UpgradePanel.ShowPanel(false);
        m_WorkshopPanel.ShowPanel(false);
        m_BlackMarketPanel.ShowPanel(false);
        m_MailboxPanel.ShowPanel(false);
    }
}
