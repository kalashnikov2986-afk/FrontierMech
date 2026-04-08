using System.Collections.Generic;
using UnityEngine;

public class UIPanelLobby : UIPanelBase
{
    [SerializeField]
    private MenuWidget m_TopMenuWidget;
    public void ShowPanel(bool v)
    {
        if(v)
            m_GenericPanel.ShowFade(0.5f);
        else
            m_GenericPanel.HideFade(0.5f);
    }
    public void Start()
    {
        BuildMenu();
    }
    private void BuildMenu()
    {
        List<TaskMenuEntryData> entries = new List<TaskMenuEntryData>();

        TaskMenuEntryData e1 = new TaskMenuEntryData();
        e1.m_Id = "task";
        e1.m_Title = "task";
        e1.m_ShowBadge = false;
        //e1.m_UserData = TaskBoardTab.Contract;
        entries.Add(e1);

        TaskMenuEntryData e2 = new TaskMenuEntryData();
        e2.m_Id = "storage";
        e2.m_Title = "storage";
        e2.m_ShowBadge = false;
        //e2.m_UserData = TaskBoardTab.Intel;
        entries.Add(e2);

        TaskMenuEntryData e3 = new TaskMenuEntryData();
        e3.m_Id = "shop";
        e3.m_Title = "shop";
        e3.m_ShowBadge = false;
        //e3.m_UserData = TaskBoardTab.Intel;
        entries.Add(e3);

        TaskMenuEntryData e4 = new TaskMenuEntryData();
        e4.m_Id = "workshop";
        e4.m_Title = "workshop";
        e4.m_ShowBadge = false;
        //e3.m_UserData = TaskBoardTab.Intel;
        entries.Add(e4);

        TaskMenuEntryData e5 = new TaskMenuEntryData();
        e5.m_Id = "blackmarket";
        e5.m_Title = "blackmarket";
        e5.m_ShowBadge = false;
        //e3.m_UserData = TaskBoardTab.Intel;
        entries.Add(e5);

        TaskMenuEntryData e6 = new TaskMenuEntryData();
        e6.m_Id = "upgrade";
        e6.m_Title = "upgrade";
        e6.m_ShowBadge = false;
        //e3.m_UserData = TaskBoardTab.Intel;
        entries.Add(e6);

        //TaskMenuEntryData e7 = new TaskMenuEntryData();
        //e7.m_Id = "exit";
        //e7.m_Title = "exit";
        //e7.m_ShowBadge = false;
        //e3.m_UserData = TaskBoardTab.Intel;
        //entries.Add(e7);

        m_TopMenuWidget.Bind(entries, OnButtonSelected, false);
    }

    private void OnButtonSelected(TaskMenuEntryData entry)
    {
        if (entry == null)
            return;

        Debug.Log("µã»÷ÁË²Ëµ¥: " + entry.m_Title + " id=" + entry.m_Id);

        if (entry.m_Id == "task")
        {
            SystemUIManager.Instance.ShowLobbySubPanel(SystemUIManager.SubPanelEnum.TaskPanel);
        }
        else if (entry.m_Id == "storage")
        {
            SystemUIManager.Instance.ShowLobbySubPanel(SystemUIManager.SubPanelEnum.StoragePanel);
        }
        else if (entry.m_Id == "shop")
        {
            SystemUIManager.Instance.ShowLobbySubPanel(SystemUIManager.SubPanelEnum.ShopPanel);
        }
        else if (entry.m_Id == "workshop")
        {
            SystemUIManager.Instance.ShowLobbySubPanel(SystemUIManager.SubPanelEnum.WorkshopPanel);
        }
        else if (entry.m_Id == "blackmarket")
        {
            SystemUIManager.Instance.ShowLobbySubPanel(SystemUIManager.SubPanelEnum.BlackMarketPanel);
        }
        else if (entry.m_Id == "upgrade")
        {
            SystemUIManager.Instance.ShowLobbySubPanel(SystemUIManager.SubPanelEnum.UpgradePanel);
        }
        else if (entry.m_Id == "exit")
        {
            SystemUIManager.Instance.ShowLobby();
        }
    }
}
