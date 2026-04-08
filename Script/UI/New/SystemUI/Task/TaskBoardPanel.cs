//-----------------------------------
// TaskBoardPanel
//-----------------------------------
using System;
using System.Collections.Generic;
using UnityEngine;

public class TaskBoardPanel : UIPanelBase
{
    public enum TaskBoardTab
    {
        Mainline = 0,
        Contract = 1,
        Intel = 2,
        Explore = 3
    }

    [Header("Menus")]
    [SerializeField]
    private MenuWidget m_TabMenuWidget;

    [SerializeField]
    private MenuWidget m_TaskListMenuWidget;

    [SerializeField]
    private MenuWidget m_ActiveContractMenuWidget;

    [Header("Info")]
    [SerializeField]
    private TaskInfoWidget m_TaskInfoWidget;

    [Header("Buttons")]
    [SerializeField]
    private GenericButton m_AcceptContractButton;

    [SerializeField]
    private GenericButton m_CancelContractButton;

    [SerializeField]
    private GenericButton m_ExecuteTaskButton;

    [Header("Open")]
    [SerializeField]
    private TaskBoardTab m_DefaultTab = TaskBoardTab.Mainline;

    private TaskBoardTab m_CurrentTab = TaskBoardTab.Mainline;
    private TaskBoardSelectionContext m_CurrentSelection;
    private bool m_TabMenuInitialized = false;
    private bool m_Started = false;

    private GlobalGameTaskManager TaskMgr
    {
        get
        {
            if (GlobalGameManager.Instance == null)
                return null;

            return GlobalGameManager.Instance.m_GlobalGameTaskManager;
        }
    }

    private PlayerProfileRuntime Profile
    {
        get
        {
            if (GlobalProfileManager.Instance == null)
                return null;

            return GlobalProfileManager.Instance.ActiveProfile;
        }
    }

    //-----------------------------------
    // Unity
    //-----------------------------------
    protected virtual void Awake()
    {
        if (m_AcceptContractButton != null)
            m_AcceptContractButton.m_OnSelect = OnClickAcceptContract;

        if (m_CancelContractButton != null)
            m_CancelContractButton.m_OnSelect = OnClickCancelContract;

        if (m_ExecuteTaskButton != null)
            m_ExecuteTaskButton.m_OnSelect = OnClickExecuteTask;
    }

    private void Start()
    {
        m_Started = true;
        TryRefreshPanelData(false);
    }

    private void OnEnable()
    {
        if (!m_Started)
            return;

        TryRefreshPanelData(false);
    }

    //-----------------------------------
    // Public
    //-----------------------------------
    public void ShowPanel(bool b)
    {
        if(b)
        {
            if (!TryPrepareTaskSystem())
                return;

            BuildTabMenuIfNeeded();
            EnsureValidCurrentTab();

            if (m_TabMenuWidget != null)
                m_TabMenuWidget.SelectById(m_CurrentTab.ToString(), false);

            RefreshTaskListMenu(null, true);
            RefreshActiveContractMenu(null, false);

            m_GenericPanel.ShowFade(0.5f);
            SystemUIManager.Instance.m_CommonPanel.Bind(SystemUIManager.SubPanelEnum.TaskPanel, "task");
        }
        else
        {
            m_GenericPanel.HideFade(0.5f);
        }
    }

    public void ClosePanel()
    {
        if (m_GenericPanel != null)
            m_GenericPanel.HideFade();
    }

    public void RefreshPanelData()
    {
        TryRefreshPanelData(true);
    }

    //-----------------------------------
    // Refresh
    //-----------------------------------
    private bool TryRefreshPanelData(bool forceSelectSomething)
    {
        if (!TryPrepareTaskSystem())
            return false;

        BuildTabMenuIfNeeded();
        EnsureValidCurrentTab();

        if (m_TabMenuWidget != null)
            m_TabMenuWidget.SelectById(m_CurrentTab.ToString(), false);

        string preferTaskMenuId = null;
        string preferActiveOfferId = null;

        if (m_CurrentSelection != null)
        {
            if (m_CurrentSelection.m_IsAcceptedContract)
                preferActiveOfferId = m_CurrentSelection.m_MenuId;
            else
                preferTaskMenuId = m_CurrentSelection.m_MenuId;
        }

        bool autoSelectTask = forceSelectSomething &&
                              string.IsNullOrEmpty(preferTaskMenuId) &&
                              string.IsNullOrEmpty(preferActiveOfferId);

        RefreshTaskListMenu(preferTaskMenuId, autoSelectTask);
        RefreshActiveContractMenu(preferActiveOfferId, !string.IsNullOrEmpty(preferActiveOfferId));

        if (m_CurrentSelection == null && forceSelectSomething)
        {
            if (m_TaskListMenuWidget != null && m_TaskListMenuWidget.GetEntryCount() > 0)
            {
                m_TaskListMenuWidget.SelectIndex(0, true);
            }
            else if (m_ActiveContractMenuWidget != null && m_ActiveContractMenuWidget.GetEntryCount() > 0)
            {
                m_ActiveContractMenuWidget.SelectIndex(0, true);
            }
        }

        return true;
    }

    private bool TryPrepareTaskSystem()
    {
        if (TaskMgr == null)
            return false;

        if (Profile == null)
            return false;

        TaskMgr.PostLoadProfile();
        TaskMgr.EnsureSupplyForToday();
        return true;
    }

    //-----------------------------------
    // Tab
    //-----------------------------------
    private void BuildTabMenuIfNeeded()
    {
        if (m_TabMenuInitialized)
            return;

        List<TaskMenuEntryData> entries = new List<TaskMenuEntryData>();

        entries.Add(BuildTabEntry(TaskBoardTab.Mainline, "主线"));
        entries.Add(BuildTabEntry(TaskBoardTab.Contract, "合同"));
        entries.Add(BuildTabEntry(TaskBoardTab.Intel, "情报"));
        entries.Add(BuildTabEntry(TaskBoardTab.Explore, "探索"));

        m_TabMenuWidget.Bind(entries, OnTabSelected, true);
        m_TabMenuInitialized = true;
    }

    private TaskMenuEntryData BuildTabEntry(TaskBoardTab tab, string title)
    {
        TaskMenuEntryData entry = new TaskMenuEntryData();
        entry.m_Id = tab.ToString();
        entry.m_Title = title;
        entry.m_ShowBadge = false;
        entry.m_UserData = tab;
        return entry;
    }

    private void OnTabSelected(TaskMenuEntryData entry)
    {
        if (entry == null)
            return;

        TaskBoardTab tab = (TaskBoardTab)entry.m_UserData;
        SelectTab(tab);
    }

    private void SelectTab(TaskBoardTab tab)
    {
        m_CurrentTab = tab;
        m_CurrentSelection = null;

        if (m_TabMenuWidget != null)
            m_TabMenuWidget.SelectById(tab.ToString(), false);

        RefreshTaskListMenu(null, true);
        RefreshActiveContractMenu(null, false);
    }

    private void EnsureValidCurrentTab()
    {
        if (GetTabEntryCount(m_CurrentTab) > 0)
            return;

        if (GetTabEntryCount(m_DefaultTab) > 0)
        {
            m_CurrentTab = m_DefaultTab;
            return;
        }

        if (GetTabEntryCount(TaskBoardTab.Contract) > 0)
        {
            m_CurrentTab = TaskBoardTab.Contract;
            return;
        }

        if (GetTabEntryCount(TaskBoardTab.Explore) > 0)
        {
            m_CurrentTab = TaskBoardTab.Explore;
            return;
        }

        if (GetTabEntryCount(TaskBoardTab.Intel) > 0)
        {
            m_CurrentTab = TaskBoardTab.Intel;
            return;
        }

        if (GetTabEntryCount(TaskBoardTab.Mainline) > 0)
        {
            m_CurrentTab = TaskBoardTab.Mainline;
            return;
        }

        m_CurrentTab = m_DefaultTab;
    }

    private int GetTabEntryCount(TaskBoardTab tab)
    {
        if (TaskMgr == null)
            return 0;

        if (tab == TaskBoardTab.Mainline)
        {
            if (GlobalStaticDataManager.Instance == null)
                return 0;

            MainlineTaskSequence sequence = GlobalStaticDataManager.Instance.m_MainlineTaskSequence;
            if (sequence == null || sequence.m_Mainline == null || sequence.m_Mainline.Count <= 0)
                return 0;

            PlayerProfileRuntime profile = Profile;
            if (profile == null)
                return 0;

            int unlockedMaxIndex = Mathf.Clamp(profile.m_TaskProgress.m_MainlineIndex, 0, sequence.m_Mainline.Count - 1);
            return unlockedMaxIndex + 1;
        }

        if (tab == TaskBoardTab.Contract)
            return TaskMgr.GetContractAvailable().Count;

        if (tab == TaskBoardTab.Intel)
            return TaskMgr.GetIntelActive().Count;

        if (tab == TaskBoardTab.Explore)
            return TaskMgr.GetExploreAvailables().Count;

        return 0;
    }

    //-----------------------------------
    // Menu Refresh
    //-----------------------------------
    private void RefreshTaskListMenu(string preferMenuId, bool autoSelectFirst)
    {
        List<TaskMenuEntryData> entries = BuildEntriesForCurrentTab();
        m_TaskListMenuWidget.Bind(entries, OnTaskListSelected, false);

        bool selected = false;

        if (!string.IsNullOrEmpty(preferMenuId))
            selected = m_TaskListMenuWidget.SelectById(preferMenuId, true);

        if (!selected && autoSelectFirst)
            selected = m_TaskListMenuWidget.SelectIndex(0, true);

        if (!selected)
        {
            if (m_CurrentSelection == null || !m_CurrentSelection.m_IsAcceptedContract)
            {
                m_CurrentSelection = null;
                RefreshInfoAndButtons();
            }
        }
    }

    private void RefreshActiveContractMenu(string preferOfferId, bool notify)
    {
        List<TaskMenuEntryData> entries = BuildActiveContractEntries();
        m_ActiveContractMenuWidget.Bind(entries, OnActiveContractSelected, false);

        bool selected = false;

        if (!string.IsNullOrEmpty(preferOfferId))
            selected = m_ActiveContractMenuWidget.SelectById(preferOfferId, notify);

        if (!selected)
            m_ActiveContractMenuWidget.ClearSelection();
    }

    private List<TaskMenuEntryData> BuildEntriesForCurrentTab()
    {
        if (m_CurrentTab == TaskBoardTab.Mainline) return BuildMainlineEntries();
        if (m_CurrentTab == TaskBoardTab.Contract) return BuildAvailableContractEntries();
        if (m_CurrentTab == TaskBoardTab.Intel) return BuildIntelEntries();
        return BuildExploreEntries();
    }

    private List<TaskMenuEntryData> BuildMainlineEntries()
    {
        List<TaskMenuEntryData> result = new List<TaskMenuEntryData>();

        if (GlobalStaticDataManager.Instance == null)
            return result;

        MainlineTaskSequence sequence = GlobalStaticDataManager.Instance.m_MainlineTaskSequence;
        if (sequence == null || sequence.m_Mainline == null || sequence.m_Mainline.Count <= 0)
            return result;

        PlayerProfileRuntime profile = Profile;
        if (profile == null)
            return result;

        TaskProgressState state = profile.m_TaskProgress;
        int totalCount = sequence.m_Mainline.Count;
        int unlockedMaxIndex = Mathf.Clamp(state.m_MainlineIndex, 0, totalCount - 1);

        for (int i = 0; i <= unlockedMaxIndex; i++)
        {
            DataAssetTask task = sequence.m_Mainline[i];
            if (task == null)
                continue;

            TaskBoardSelectionContext ctx = new TaskBoardSelectionContext();
            ctx.m_SourceTab = TaskBoardTab.Mainline;
            ctx.m_MenuId = task.AssetGuid;
            ctx.m_TaskType = TaskType.Mainline;
            ctx.m_Task = task;
            ctx.m_Offer = null;
            ctx.m_IsAcceptedContract = false;

            TaskMenuEntryData entry = new TaskMenuEntryData();
            entry.m_Id = ctx.m_MenuId;
            entry.m_Title = (i < state.m_MainlineIndex ? "[已完成] " : "[当前] ") + task.m_TitleText;
            entry.m_ShowBadge = i == state.m_MainlineIndex;
            entry.m_UserData = ctx;

            result.Add(entry);
        }

        return result;
    }

    private List<TaskMenuEntryData> BuildAvailableContractEntries()
    {
        List<TaskMenuEntryData> result = new List<TaskMenuEntryData>();
        List<TaskOfferRecord> offers = TaskMgr.GetContractAvailable();

        for (int i = 0; i < offers.Count; i++)
        {
            TaskOfferRecord offer = offers[i];
            if (offer == null)
                continue;

            DataAssetTask task = TaskMgr.GetTaskData(offer);
            if (task == null)
                continue;

            TaskBoardSelectionContext ctx = new TaskBoardSelectionContext();
            ctx.m_SourceTab = TaskBoardTab.Contract;
            ctx.m_MenuId = offer.m_OfferId;
            ctx.m_TaskType = TaskType.Contract;
            ctx.m_Task = task;
            ctx.m_Offer = offer;
            ctx.m_IsAcceptedContract = false;

            TaskMenuEntryData entry = new TaskMenuEntryData();
            entry.m_Id = ctx.m_MenuId;
            entry.m_Title = BuildOfferTitle(task.m_TitleText, offer.m_ExpireDay);
            entry.m_ShowBadge = false;
            entry.m_UserData = ctx;

            result.Add(entry);
        }

        return result;
    }

    private List<TaskMenuEntryData> BuildIntelEntries()
    {
        List<TaskMenuEntryData> result = new List<TaskMenuEntryData>();
        List<TaskOfferRecord> offers = TaskMgr.GetIntelActive();

        for (int i = 0; i < offers.Count; i++)
        {
            TaskOfferRecord offer = offers[i];
            if (offer == null)
                continue;

            DataAssetTask task = TaskMgr.GetTaskData(offer);
            if (task == null)
                continue;

            TaskBoardSelectionContext ctx = new TaskBoardSelectionContext();
            ctx.m_SourceTab = TaskBoardTab.Intel;
            ctx.m_MenuId = offer.m_OfferId;
            ctx.m_TaskType = TaskType.Intel;
            ctx.m_Task = task;
            ctx.m_Offer = offer;
            ctx.m_IsAcceptedContract = false;

            TaskMenuEntryData entry = new TaskMenuEntryData();
            entry.m_Id = ctx.m_MenuId;
            entry.m_Title = BuildOfferTitle(task.m_TitleText, offer.m_ExpireDay);
            entry.m_ShowBadge = false;
            entry.m_UserData = ctx;

            result.Add(entry);
        }

        return result;
    }

    private List<TaskMenuEntryData> BuildExploreEntries()
    {
        List<TaskMenuEntryData> result = new List<TaskMenuEntryData>();
        List<TaskOfferRecord> offers = TaskMgr.GetExploreAvailables();

        for (int i = 0; i < offers.Count; i++)
        {
            TaskOfferRecord offer = offers[i];
            if (offer == null)
                continue;

            DataAssetTask task = TaskMgr.GetTaskData(offer);
            if (task == null)
                continue;

            TaskBoardSelectionContext ctx = new TaskBoardSelectionContext();
            ctx.m_SourceTab = TaskBoardTab.Explore;
            ctx.m_MenuId = offer.m_OfferId;
            ctx.m_TaskType = TaskType.Explore;
            ctx.m_Task = task;
            ctx.m_Offer = offer;
            ctx.m_IsAcceptedContract = false;

            TaskMenuEntryData entry = new TaskMenuEntryData();
            entry.m_Id = ctx.m_MenuId;
            entry.m_Title = task.m_TitleText;
            entry.m_ShowBadge = false;
            entry.m_UserData = ctx;

            result.Add(entry);
        }

        return result;
    }

    private List<TaskMenuEntryData> BuildActiveContractEntries()
    {
        List<TaskMenuEntryData> result = new List<TaskMenuEntryData>();
        List<TaskOfferRecord> offers = TaskMgr.GetContractActive();

        for (int i = 0; i < offers.Count; i++)
        {
            TaskOfferRecord offer = offers[i];
            if (offer == null)
                continue;

            DataAssetTask task = TaskMgr.GetTaskData(offer);
            if (task == null)
                continue;

            TaskBoardSelectionContext ctx = new TaskBoardSelectionContext();
            ctx.m_SourceTab = TaskBoardTab.Contract;
            ctx.m_MenuId = offer.m_OfferId;
            ctx.m_TaskType = TaskType.Contract;
            ctx.m_Task = task;
            ctx.m_Offer = offer;
            ctx.m_IsAcceptedContract = true;

            TaskMenuEntryData entry = new TaskMenuEntryData();
            entry.m_Id = ctx.m_MenuId;
            entry.m_Title = "[已接] " + BuildOfferTitle(task.m_TitleText, offer.m_ExpireDay);
            entry.m_ShowBadge = false;
            entry.m_UserData = ctx;

            result.Add(entry);
        }

        return result;
    }

    private string BuildOfferTitle(string title, int expireDay)
    {
        if (expireDay < 0)
            return title;

        return title + "  D" + expireDay;
    }

    //-----------------------------------
    // Selection
    //-----------------------------------
    private void OnTaskListSelected(TaskMenuEntryData entry)
    {
        TaskBoardSelectionContext ctx = entry != null ? entry.m_UserData as TaskBoardSelectionContext : null;
        m_CurrentSelection = ctx;

        if (m_ActiveContractMenuWidget != null)
            m_ActiveContractMenuWidget.ClearSelection();

        RefreshInfoAndButtons();
    }

    private void OnActiveContractSelected(TaskMenuEntryData entry)
    {
        TaskBoardSelectionContext ctx = entry != null ? entry.m_UserData as TaskBoardSelectionContext : null;
        m_CurrentSelection = ctx;

        if (m_TaskListMenuWidget != null)
            m_TaskListMenuWidget.ClearSelection();

        RefreshInfoAndButtons();
    }

    //-----------------------------------
    // Info + Buttons
    //-----------------------------------
    private void RefreshInfoAndButtons()
    {
        if (m_CurrentSelection == null || m_CurrentSelection.m_Task == null)
        {
            if (m_TaskInfoWidget != null)
                m_TaskInfoWidget.Clear();

            SetButtonVisible(m_AcceptContractButton, false);
            SetButtonVisible(m_CancelContractButton, false);
            SetButtonVisible(m_ExecuteTaskButton, false);
            return;
        }

        if (m_TaskInfoWidget != null)
            m_TaskInfoWidget.Bind(m_CurrentSelection.m_Task);

        if (m_CurrentSelection.m_TaskType == TaskType.Mainline)
        {
            SetButtonVisible(m_AcceptContractButton, false);
            SetButtonVisible(m_CancelContractButton, false);
            SetButtonVisible(m_ExecuteTaskButton, true);
            return;
        }

        if (m_CurrentSelection.m_TaskType == TaskType.Contract)
        {
            if (m_CurrentSelection.m_IsAcceptedContract)
            {
                SetButtonVisible(m_AcceptContractButton, false);
                SetButtonVisible(m_CancelContractButton, true);
                SetButtonVisible(m_ExecuteTaskButton, true);
            }
            else
            {
                SetButtonVisible(m_AcceptContractButton, true);
                SetButtonVisible(m_CancelContractButton, false);
                SetButtonVisible(m_ExecuteTaskButton, false);
            }
            return;
        }

        if (m_CurrentSelection.m_TaskType == TaskType.Intel)
        {
            SetButtonVisible(m_AcceptContractButton, false);
            SetButtonVisible(m_CancelContractButton, false);
            SetButtonVisible(m_ExecuteTaskButton, true);
            return;
        }

        if (m_CurrentSelection.m_TaskType == TaskType.Explore)
        {
            SetButtonVisible(m_AcceptContractButton, false);
            SetButtonVisible(m_CancelContractButton, false);
            SetButtonVisible(m_ExecuteTaskButton, true);
            return;
        }

        SetButtonVisible(m_AcceptContractButton, false);
        SetButtonVisible(m_CancelContractButton, false);
        SetButtonVisible(m_ExecuteTaskButton, false);
    }

    private void SetButtonVisible(GenericButton button, bool visible)
    {
        if (button != null)
            button.gameObject.SetActive(visible);
    }

    //-----------------------------------
    // Buttons
    //-----------------------------------
    private void OnClickAcceptContract()
    {
        if (m_CurrentSelection == null)
            return;

        if (m_CurrentSelection.m_TaskType != TaskType.Contract)
            return;

        if (m_CurrentSelection.m_IsAcceptedContract)
            return;

        if (m_CurrentSelection.m_Offer == null)
            return;

        string offerId = m_CurrentSelection.m_Offer.m_OfferId;
        string reason;
        bool ok = TaskMgr.TryAcceptContract(offerId, out reason);
        if (!ok)
        {
            Debug.LogWarning("[TaskBoardPanel] Accept contract failed. reason=" + reason);
            return;
        }

        RefreshTaskListMenu(null, false);
        RefreshActiveContractMenu(offerId, true);
    }

    private void OnClickCancelContract()
    {
        if (m_CurrentSelection == null)
            return;

        if (m_CurrentSelection.m_TaskType != TaskType.Contract)
            return;

        if (!m_CurrentSelection.m_IsAcceptedContract)
            return;

        if (m_CurrentSelection.m_Offer == null)
            return;

        string reason;
        bool ok = TaskMgr.TryAbandonContract(m_CurrentSelection.m_Offer.m_OfferId, out reason);
        if (!ok)
        {
            Debug.LogWarning("[TaskBoardPanel] Cancel contract failed. reason=" + reason);
            return;
        }

        m_CurrentSelection = null;
        RefreshTaskListMenu(null, true);
        RefreshActiveContractMenu(null, false);
    }

    private void OnClickExecuteTask()
    {
        if (m_CurrentSelection == null || m_CurrentSelection.m_Task == null)
            return;

        if (m_CurrentSelection.m_TaskType == TaskType.Mainline)
        {
            StartSelectedTask(m_CurrentSelection.m_Task, null);
            return;
        }

        if (m_CurrentSelection.m_TaskType == TaskType.Contract)
        {
            if (!m_CurrentSelection.m_IsAcceptedContract)
                return;

            StartSelectedTask(m_CurrentSelection.m_Task, m_CurrentSelection.m_Offer);
            return;
        }

        if (m_CurrentSelection.m_TaskType == TaskType.Intel)
        {
            StartSelectedTask(m_CurrentSelection.m_Task, m_CurrentSelection.m_Offer);
            return;
        }

        if (m_CurrentSelection.m_TaskType == TaskType.Explore)
        {
            HandleExploreAction();
            return;
        }
    }

    private void HandleExploreAction()
    {
        if (m_CurrentSelection.m_Offer == null)
            return;

        string offerId = m_CurrentSelection.m_Offer.m_OfferId;

        TaskOfferRecord consumedOffer;
        string reason;
        bool ok = TaskMgr.TryConsumeExplore(offerId, out consumedOffer, out reason);
        if (!ok)
        {
            Debug.LogWarning("[TaskBoardPanel] Consume explore failed. reason=" + reason);
            return;
        }

        DataAssetTask task = m_CurrentSelection.m_Task;

        RefreshTaskListMenu(null, true);
        RefreshActiveContractMenu(null, false);

        StartSelectedTask(task, consumedOffer);
    }

    //-----------------------------------
    // Start Task
    //-----------------------------------
    protected virtual void StartSelectedTask(DataAssetTask task, TaskOfferRecord offer)
    {
        string offerId = offer != null ? offer.m_OfferId : "<mainline>";
        Debug.Log("[TaskBoardPanel] StartSelectedTask title=" + task.m_TitleText + " offerId=" + offerId);

        GameMain.Instance.StartDelayedTimeCall(1.0f, () =>
        {
            GlobalGameTaskManager tm = GlobalGameManager.Instance.m_GlobalGameTaskManager;
            if (task.m_TaskType == TaskType.Explore)
            {
                TaskOfferRecord offer;
                string reason;
                bool ok = tm.TryConsumeExplore(offerId, out offer, out reason);

                if (ok)
                {
                    Debug.Log("[Task] Explore ok=true offerId=" + offerId + " .");
                    RefreshPanelData();
                }
                else
                {
                    Debug.Log("[Task] Explore ok=false offerId=" + offerId + " reason=" + reason);
                }
            }
            else if (task.m_TaskType == TaskType.Contract)
            {
                string reason;
                bool ok = tm.ResolveActiveOfferRaidResult(offerId, true, out reason, 0.5f);

                if (ok)
                {
                    Debug.Log("[Task] Contract ok=true offerId=" + offerId + " .");
                    RefreshPanelData();
                }
                else
                {
                    Debug.Log("[Task] Contract ok=false offerId=" + offerId + " reason=" + reason);
                }
            }
            else if (task.m_TaskType == TaskType.Mainline)
            {
                string reason;
                bool ok = tm.ResolveMainlineRaidResult(true, out reason, 0.5f);

                if (ok)
                {
                    Debug.Log("[Task] Mainline ok=true offerId=" + offerId + " .");
                    RefreshPanelData();
                }
                else
                {
                    Debug.Log("[Task] Mainline ok=false offerId=" + offerId + " reason=" + reason);
                }
            }
            else if (task.m_TaskType == TaskType.Intel)
            {
                string reason;
                bool ok = tm.ResolveActiveOfferRaidResult(offerId, true, out reason, 0.5f);

                if (ok)
                {
                    Debug.Log("[Task] Intel ok=true offerId=" + offerId + " .");
                    RefreshPanelData();
                }
                else
                {
                    Debug.Log("[Task] Intel ok=false offerId=" + offerId + " reason=" + reason);
                }
            }
            
        });

        

        
        // 这里接你的真实出击入口
    }
}