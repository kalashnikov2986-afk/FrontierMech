using System;
using System.Collections.Generic;
using UnityEngine;

public class UIPanelWorkshop : UIPanelBase
{
    [SerializeField]
    private MenuWidget m_TopMenuWidget;

    [SerializeField]
    private MenuWidget m_SecMenuWidget;

    [SerializeField] private ShopBuyPromptPanel m_ComposePromptPanel;
    [SerializeField] private UpgradeTreePanel m_UpgradeTreePanel;
    
    private UpgradableSystemType m_ShopType;
    public void ShowPanel(bool b)
    {
        if(b)
        {
            m_GenericPanel.ShowFade(0.5f);
            SystemUIManager.Instance.m_CommonPanel.Bind(SystemUIManager.SubPanelEnum.WorkshopPanel, "workshop");

            m_ComposePromptPanel.CloseShop();
            m_UpgradeTreePanel.HidePanel();
            m_TopMenuWidget.SelectIndex(0, true);
            m_SecMenuWidget.SelectIndex(0, true);
        }
        else
        {
            m_GenericPanel.HideFade(0.5f);
        }
    }
    public void ShowCompose(UpgradableSystemType type)
    {
        m_GenericPanel.ShowInstant();
        m_ComposePromptPanel.ShowShop(GlobalStaticDataManager.Instance.m_GlobalShopDatabase.GetByGuid(type.ToString()));
        m_UpgradeTreePanel.HidePanel();
    }
    public void ShowUpgrade(UpgradableSystemType type)
    {
        m_GenericPanel.ShowInstant();
        m_UpgradeTreePanel.Bind(type);
        m_UpgradeTreePanel.ShowPanel();
        m_ComposePromptPanel.CloseShop();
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
        e1.m_Id = "weapon";
        e1.m_Title = "weapon";
        e1.m_ShowBadge = false;
        //e1.m_UserData = TaskBoardTab.Contract;
        entries.Add(e1);

        TaskMenuEntryData e2 = new TaskMenuEntryData();
        e2.m_Id = "equipment";
        e2.m_Title = "equipment";
        e2.m_ShowBadge = false;
        //e2.m_UserData = TaskBoardTab.Intel;
        entries.Add(e2);

        TaskMenuEntryData e3 = new TaskMenuEntryData();
        e3.m_Id = "medical";
        e3.m_Title = "medical";
        e3.m_ShowBadge = false;
        //e3.m_UserData = TaskBoardTab.Intel;
        entries.Add(e3);

        TaskMenuEntryData e4 = new TaskMenuEntryData();
        e4.m_Id = "general";
        e4.m_Title = "general";
        e4.m_ShowBadge = false;
        //e3.m_UserData = TaskBoardTab.Intel;
        entries.Add(e4);

        m_TopMenuWidget.Bind(entries, OnTopButtonSelected, false);
    }
    private void BuildSecMenu()
    {
        List<TaskMenuEntryData> entries = new List<TaskMenuEntryData>();

        TaskMenuEntryData e1 = new TaskMenuEntryData();
        e1.m_Id = "compose";
        e1.m_Title = "compose";
        e1.m_ShowBadge = false;
        //e1.m_UserData = TaskBoardTab.Contract;
        entries.Add(e1);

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

        if (entry.m_Id == "weapon")
        { 
            m_ShopType = UpgradableSystemType.WorkshopWeapon;
        }
        else if (entry.m_Id == "equipment")
        {
            m_ShopType = UpgradableSystemType.WorkshopEquipment;
        }
        else if (entry.m_Id == "medical")
        {
            m_ShopType = UpgradableSystemType.WorkshopMedical;
        }
        else if (entry.m_Id == "general")
        {
            m_ShopType = UpgradableSystemType.WorkshopGeneral;
        }
        m_SecMenuWidget.SelectIndex(0, true);
    }
    private void OnSecButtonSelected(TaskMenuEntryData entry)
    {
        if (entry == null)
            return;

        Debug.Log("点击了菜单: " + entry.m_Title + " id=" + entry.m_Id);

        if (entry.m_Id == "compose")
        {
            ShowCompose(m_ShopType);
        }
        else if (entry.m_Id == "upgrade")
        {
            ShowUpgrade(m_ShopType);
        }
    }
}
