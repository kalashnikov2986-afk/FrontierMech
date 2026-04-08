//-----------------------------------
// TaskMenuEntryData
//-----------------------------------
using System;

[Serializable]
public class TaskMenuEntryData
{
    public string m_Id;
    public string m_Title;
    public bool m_ShowBadge = false;
    public object m_UserData;
}

//-----------------------------------
// TaskBoardSelectionContext
//-----------------------------------
[Serializable]
public class TaskBoardSelectionContext
{
    public TaskBoardPanel.TaskBoardTab m_SourceTab;
    public string m_MenuId;

    public TaskType m_TaskType;
    public DataAssetTask m_Task;
    public TaskOfferRecord m_Offer;

    public bool m_IsAcceptedContract;
}