using System.Collections.Generic;
using UnityEngine;

public class UIPanelBlackMarket : UIPanelBase
{
    [SerializeField]
    private MenuWidget m_TopMenuWidget;

    [SerializeField]
    private MenuWidget m_SecMenuWidget;

    [SerializeField] private ShopSellPromptPanel m_SellPromptPanel;
    [SerializeField] private ShopBuyPromptPanel m_BuyPromptPanel;
    [SerializeField] private UpgradeTreePanel m_UpgradeTreePanel;

    private UpgradableSystemType m_ShopType;
    public void ShowPanel(bool b)
    {
        if(b)
        {
            m_GenericPanel.ShowFade(0.5f);
            SystemUIManager.Instance.m_CommonPanel.Bind(SystemUIManager.SubPanelEnum.BlackMarketPanel, "blackmarket");

            m_SellPromptPanel.CloseShop();
            m_BuyPromptPanel.CloseShop();
            m_UpgradeTreePanel.HidePanel();

            m_TopMenuWidget.SelectIndex(0, true);
            m_SecMenuWidget.SelectIndex(0, true);
        }
        else
        {
            m_GenericPanel.HideFade(0.5f);
        }
    }
    public void ShowPanelBuy(UpgradableSystemType type)
    {
        m_GenericPanel.ShowInstant();
        m_BuyPromptPanel.ShowShop(GlobalStaticDataManager.Instance.m_GlobalShopDatabase.GetByGuid("BlackMarket_A"));
        m_SellPromptPanel.CloseShop();
        m_UpgradeTreePanel.HidePanel();
    }
    public void ShowPanelSell()
    {
        m_GenericPanel.ShowInstant();
        m_SellPromptPanel.ShowSell(GlobalProfileManager.Instance.ActiveProfile.m_Backpack);
        m_BuyPromptPanel.CloseShop();
        m_UpgradeTreePanel.HidePanel();
    }

    public void ShowUpgrade(UpgradableSystemType type)
    {
        m_GenericPanel.ShowInstant();
        m_UpgradeTreePanel.Bind(type);
        m_UpgradeTreePanel.ShowPanel();
        m_SellPromptPanel.CloseShop();
        m_BuyPromptPanel.CloseShop();
    }
    public void Awake()
    {
        BuildTopMenu();
        BuildSecMenu();
    }
    private void BuildTopMenu()
    {
        List<TaskMenuEntryData> entries = new List<TaskMenuEntryData>();

        TaskMenuEntryData e1 = new TaskMenuEntryData();
        e1.m_Id = "blackmarketA";
        e1.m_Title = "blackmarketA";
        e1.m_ShowBadge = false;
        //e1.m_UserData = TaskBoardTab.Contract;
        entries.Add(e1);

        TaskMenuEntryData e2 = new TaskMenuEntryData();
        e2.m_Id = "blackmarketB";
        e2.m_Title = "blackmarketB";
        e2.m_ShowBadge = false;
        //e2.m_UserData = TaskBoardTab.Intel;
        entries.Add(e2);

        TaskMenuEntryData e3 = new TaskMenuEntryData();
        e3.m_Id = "blackmarketC";
        e3.m_Title = "blackmarketC";
        e3.m_ShowBadge = false;
        //e3.m_UserData = TaskBoardTab.Intel;
        entries.Add(e3);

        TaskMenuEntryData e4 = new TaskMenuEntryData();
        e4.m_Id = "blackmarketD";
        e4.m_Title = "blackmarketD";
        e4.m_ShowBadge = false;
        //e3.m_UserData = TaskBoardTab.Intel;
        entries.Add(e4);

        m_TopMenuWidget.Bind(entries, OnTopButtonSelected, false);
    }
    private void BuildSecMenu()
    {
        List<TaskMenuEntryData> entries = new List<TaskMenuEntryData>();

        TaskMenuEntryData e1 = new TaskMenuEntryData();
        e1.m_Id = "buy";
        e1.m_Title = "buy";
        e1.m_ShowBadge = false;
        //e1.m_UserData = TaskBoardTab.Contract;
        entries.Add(e1);

        TaskMenuEntryData e2 = new TaskMenuEntryData();
        e2.m_Id = "sell";
        e2.m_Title = "sell";
        e2.m_ShowBadge = false;
        //e2.m_UserData = TaskBoardTab.Intel;
        entries.Add(e2);

        TaskMenuEntryData e3 = new TaskMenuEntryData();
        e3.m_Id = "upgrade";
        e3.m_Title = "upgrade";
        e3.m_ShowBadge = false;
        //e3.m_UserData = TaskBoardTab.Intel;
        entries.Add(e3);

        m_SecMenuWidget.Bind(entries, OnSecButtonSelected, false);
    }

    private void OnTopButtonSelected(TaskMenuEntryData entry)
    {
        if (entry == null)
            return;

        Debug.Log("点击了菜单: " + entry.m_Title + " id=" + entry.m_Id);

        if (entry.m_Id == "blackmarketA")
        {
            m_ShopType = UpgradableSystemType.BlackMarket_A;
        }
        else if (entry.m_Id == "blackmarketB")
        {
            m_ShopType = UpgradableSystemType.BlackMarket_B;
        }
        else if (entry.m_Id == "blackmarketC")
        {
            m_ShopType = UpgradableSystemType.BlackMarket_C;
        }
        else if (entry.m_Id == "blackmarketD")
        {
            m_ShopType = UpgradableSystemType.BlackMarket_D;
        }
        m_SecMenuWidget.SelectIndex(0, true);
    }
    private void OnSecButtonSelected(TaskMenuEntryData entry)
    {
        if (entry == null)
            return;

        Debug.Log("点击了菜单: " + entry.m_Title + " id=" + entry.m_Id);

        if (entry.m_Id == "buy")
        {
            ShowPanelBuy(m_ShopType);
        }
        else if (entry.m_Id == "sell")
        {
            ShowPanelSell();
        }
        else if (entry.m_Id == "upgrade")
        {
            ShowUpgrade(m_ShopType);
        }
    }
}
