using System.Collections.Generic;
using UnityEngine;

public class UIPanelMain : UIPanelBase
{
    [SerializeField]
    private MenuWidget m_MainMenuWidget;
    public void Start()
    {
        BuildMenu();
    }
    public void ShowPanel(bool v)
    {
        if (v)
        {
            m_GenericPanel.ShowFade(0.5f);
        }
        else
        {
            m_GenericPanel.HideFade(0.5f);
        }
    }
    private void BuildMenu()
    {
        List<TaskMenuEntryData> entries = new List<TaskMenuEntryData>();

        TaskMenuEntryData e1 = new TaskMenuEntryData();
        e1.m_Id = "newgame";
        e1.m_Title = "newgame";
        e1.m_ShowBadge = false;
        //e1.m_UserData = TaskBoardTab.Contract;
        entries.Add(e1);

        TaskMenuEntryData e2 = new TaskMenuEntryData();
        e2.m_Id = "options";
        e2.m_Title = "options";
        e2.m_ShowBadge = false;
        //e2.m_UserData = TaskBoardTab.Intel;
        entries.Add(e2);

        TaskMenuEntryData e3 = new TaskMenuEntryData();
        e3.m_Id = "credits";
        e3.m_Title = "credits";
        e3.m_ShowBadge = false;
        //e3.m_UserData = TaskBoardTab.Intel;
        entries.Add(e3);

        TaskMenuEntryData e4 = new TaskMenuEntryData();
        e4.m_Id = "exit";
        e4.m_Title = "exit";
        e4.m_ShowBadge = false;
        //e3.m_UserData = TaskBoardTab.Intel;
        entries.Add(e4);

        m_MainMenuWidget.Bind(entries, OnButtonSelected, false);
    }

    private void OnButtonSelected(TaskMenuEntryData entry)
    {
        if (entry == null)
            return;

        Debug.Log("µã»÷ÁË²Ëµ¥: " + entry.m_Title + " id=" + entry.m_Id);

        if (entry.m_Id == "newgame")
        {
            SystemUIManager.Instance.ShowLobby();
        }
        else if (entry.m_Id == "options")
        {
            
        }
        else if (entry.m_Id == "credits")
        {

        }
        else if (entry.m_Id == "exit")
        {

        }
    }
}
