using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
public partial class GlobalDebugManager
{
    private TaskOfferRecord m_LastExploreOffer;
    private GlobalGameTaskManager GetTaskMgr()
    {
        return GlobalGameManager.Instance.m_GlobalGameTaskManager;
    }

    private PlayerProfileRuntime GetProfile()
    {
        return GlobalProfileManager.Instance.ActiveProfile;
    }

    //-----------------------------------
    // task_next_day [days]
    //-----------------------------------
    private void Task_NextDay(string[] args)
    {
        int days = 1;
        if (args.Length >= 1)
        {
            int.TryParse(args[0], out days);
            if (days <= 0) days = 1;
        }

        GlobalGameTaskManager tm = GetTaskMgr();
        for (int i = 0; i < days; i++)
        {
            tm.AdvanceDayAfterRaid();
        }

        PlayerProfileRuntime p = GetProfile();
        Debug.Log("[Task] NextDay days=" + days + " -> Day=" + p.m_TaskProgress.m_Day);
    }

    //-----------------------------------
    // task_accept_contract <offerId>
    //-----------------------------------
    private void Task_AcceptContract(string[] args)
    {
        if (args.Length < 1)
        {
            Debug.LogError("[Task] usage: task_accept_contract <offerId>");
            return;
        }

        string offerId = args[0];
        GlobalGameTaskManager tm = GetTaskMgr();

        string reason;
        bool ok = tm.TryAcceptContract(offerId, out reason);
        Debug.Log("[Task] AcceptContract offerId=" + offerId + " ok=" + ok + " reason=" + reason);
    }

    //-----------------------------------
    // task_cancel_contract <offerId>
    //-----------------------------------
    private void Task_CancelContract(string[] args)
    {
        if (args.Length < 1)
        {
            Debug.LogError("[Task] usage: task_cancel_contract <offerId>");
            return;
        }

        string offerId = args[0];
        GlobalGameTaskManager tm = GetTaskMgr();

        string reason;
        bool ok = tm.TryAbandonContract(offerId, out reason);
        Debug.Log("[Task] CancelContract offerId=" + offerId + " ok=" + ok + " reason=" + reason);
    }

    //-----------------------------------
    // task_add_intel <taskGuid | seedInt>
    //-----------------------------------
    private void Task_AddIntel(string[] args)
    {
        if (args.Length < 1)
        {
            Debug.LogError("[Task] usage: task_add_intel <taskGuid | seedInt>");
            return;
        }

        GlobalGameTaskManager tm = GetTaskMgr();

        string offerId;
        string reason;
        bool ok;

        int seed;
        if (int.TryParse(args[0], out seed))
        {
            ok = tm.TryCreateIntelLeadBySeed(seed, out offerId, out reason);
            Debug.Log("[Task] AddIntel bySeed seed=" + seed + " ok=" + ok + " offerId=" + offerId + " reason=" + reason);
        }
        else
        {
            string taskGuid = args[0];
            ok = tm.TryCreateIntelLeadByTaskGuid(taskGuid, out offerId, out reason);
            Debug.Log("[Task] AddIntel byTask taskGuid=" + taskGuid + " ok=" + ok + " offerId=" + offerId + " reason=" + reason);
        }
    }

    //-----------------------------------
    // task_complete_main
    //-----------------------------------
    private void Task_CompleteMain(string[] args)
    {
        bool success = true;

        GlobalGameTaskManager tm = GetTaskMgr();
        PlayerProfileRuntime p = GetProfile();

        int dayBefore = p.m_TaskProgress.m_Day;

        string reason;
        float completeLevel = 0.5f;
        if (args.Length >= 2)
        {
            float.TryParse(args[0], out completeLevel);
        }
        if (args.Length >= 1)
        {
            int v;
            if (int.TryParse(args[1], out v)) success = (v != 0);
        }
        bool ok = tm.ResolveMainlineRaidResult(success, out reason, completeLevel);

        int dayAfter = p.m_TaskProgress.m_Day;
        Debug.Log("[Task] CompleteMain success=" + success +
                  " ok=" + ok +
                  " reason=" + reason +
                  " Day " + dayBefore + " -> " + dayAfter);
    }

    private void Task_CompleteOffer(string[] args)
    {
        if (args.Length < 1)
        {
            Debug.LogError("[Task] usage: task_complete_offer <offerId> [0|1]");
            return;
        }

        string offerId = args[0];

        float completeLevel = 0.5f;
        if (args.Length >= 3) {
            float.TryParse(args[1], out completeLevel);
        }

        bool success = true;
        if (args.Length >= 2)
        {
            int v;
            if (int.TryParse(args[1], out v)) success = (v != 0);
        }

        GlobalGameTaskManager tm = GetTaskMgr();
        PlayerProfileRuntime p = GetProfile();

        int dayBefore = p.m_TaskProgress.m_Day;

        // 1) 如果它在“可接合同池”，提示先接取
        if (FindOfferId(tm.GetContractAvailable(), offerId) != null)
        {
            Debug.LogWarning("[Task] offerId is in ContractAvailable. Accept it first: task_accept_contract " + offerId);
            return;
        }

        // 2) Active(Contract/Intel) -> 直接结算
        if (FindOfferId(tm.GetContractActive(), offerId) != null ||
            FindOfferId(tm.GetIntelActive(), offerId) != null)
        {
            string reason;
            bool ok = tm.ResolveActiveOfferRaidResult(offerId, success, out reason, completeLevel);

            int dayAfter = p.m_TaskProgress.m_Day;
            Debug.Log("[Task] CompleteOffer(Active) offerId=" + offerId +
                      " success=" + success +
                      " ok=" + ok +
                      " reason=" + reason +
                      " Day " + dayBefore + " -> " + dayAfter);
            return;
        }

        // 3) Explore：一条指令模拟“点击探索+出击结算”
        {
            TaskOfferRecord offer;
            string reasonStart;
            bool okStart = tm.TryConsumeExplore(offerId, out offer, out reasonStart);
            if (!okStart)
            {
                Debug.Log("[Task] CompleteOffer ExploreStart failed. offerId=" + offerId + " reason=" + reasonStart);
                return;
            }

            string reasonEnd;
            bool okEnd = tm.ResolveExploreRaidResult(offer, success, out reasonEnd, completeLevel);

            int dayAfter = p.m_TaskProgress.m_Day;
            Debug.Log("[Task] CompleteOffer(Explore) offerId=" + offerId +
                      " success=" + success +
                      " startOk=" + okStart +
                      " endOk=" + okEnd +
                      " startReason=" + reasonStart +
                      " endReason=" + reasonEnd +
                      " Day " + dayBefore + " -> " + dayAfter);
            return;
        }
    }

    private TaskOfferRecord FindOfferId(List<TaskOfferRecord> list, string offerId)
    {
        if (list == null) return null;
        for (int i = 0; i < list.Count; i++)
        {
            TaskOfferRecord o = list[i];
            if (o != null && string.Equals(o.m_OfferId, offerId, StringComparison.Ordinal))
                return o;
        }
        return null;
    }
    //-----------------------------------
    // task_consume_explore <offerId>
    // - 仅模拟“点击探索”：扣 AcquireCost + 从 ExploreAvailables 移除
    // - 保存到 m_LastExploreOffer，供后续 task_resolve_explore 使用
    //-----------------------------------
    private void Task_ConsumeExplore(string[] args)
    {
        if (args.Length < 1)
        {
            Debug.LogError("[Task] usage: task_consume_explore <offerId>");
            return;
        }

        string offerId = args[0];
        GlobalGameTaskManager tm = GetTaskMgr();

        TaskOfferRecord offer;
        string reason;
        bool ok = tm.TryConsumeExplore(offerId, out offer, out reason);

        if (ok)
        {
            m_LastExploreOffer = offer;
            Debug.Log("[Task] ConsumeExplore ok=true offerId=" + offerId + " -> saved as lastExplore.");
        }
        else
        {
            Debug.Log("[Task] ConsumeExplore ok=false offerId=" + offerId + " reason=" + reason);
        }
    }
    //-----------------------------------
    // task_resolve_explore [0|1]
    // - 结算上一次 consume 的探索（成功发奖/失败不发），且推进 Day
    //-----------------------------------
    private void Task_ResolveExplore(string[] args)
    {
        bool success = true;
        if (args.Length >= 1)
        {
            int v;
            if (int.TryParse(args[0], out v)) success = (v != 0);
        }

        if (m_LastExploreOffer == null)
        {
            Debug.LogWarning("[Task] ResolveExplore: lastExplore is null. Run task_consume_explore first.");
            return;
        }

        GlobalGameTaskManager tm = GetTaskMgr();
        PlayerProfileRuntime p = GetProfile();

        int dayBefore = p.m_TaskProgress.m_Day;

        float completeLevel = 0.5f;
        if (args.Length >= 2)
        {
            float.TryParse(args[1], out completeLevel);
        }

        string reason;
        bool ok = tm.ResolveExploreRaidResult(m_LastExploreOffer, success, out reason, completeLevel);

        int dayAfter = p.m_TaskProgress.m_Day;
        Debug.Log("[Task] ResolveExplore success=" + success +
                  " ok=" + ok +
                  " reason=" + reason +
                  " Day " + dayBefore + " -> " + dayAfter);

        m_LastExploreOffer = null; // 用完清掉，避免误结算两次
    }
    //-----------------------------------
    // task_dump
    //-----------------------------------
    private void Task_Dump(string[] args)
    {
        PlayerProfileRuntime p = GetProfile();
        TaskProgressState ps = p.m_TaskProgress;
        GlobalGameTaskManager tm = GetTaskMgr();

        tm.EnsureSupplyForToday();

        StringBuilder sb = new StringBuilder(4096);
        sb.AppendLine("[TaskDump]");
        sb.AppendLine("Day=" + ps.m_Day +
                      " SupplyGeneratedDay=" + ps.m_SupplyGeneratedDay +
                      " SupplySeed=" + ps.m_SupplySeed);
        sb.AppendLine("StoryChapter(ProgressTier)=" + p.m_StoryChapter +
                      " MainlineIndex=" + ps.m_MainlineIndex);

        DataAssetTask main = tm.GetCurrentMainlineTask();
        if (main != null) sb.AppendLine("Main=" + main.AssetGuid + " title=" + main.m_TitleText);
        else sb.AppendLine("Main=<FINISHED>");

        sb.AppendLine("ContractAvail=" + ps.m_ContractAvailable.Count +
                      " ContractActive=" + ps.m_ContractActive.Count +
                      " IntelActive=" + ps.m_IntelActive.Count +
                      " ExploreAvail=" + ps.m_ExploreAvailables.Count);

        // ---- Contract Available
        sb.AppendLine("-- ContractAvailable --");
        for (int i = 0; i < ps.m_ContractAvailable.Count; i++)
        {
            TaskOfferRecord o = ps.m_ContractAvailable[i];
            if (o == null) continue;

            DataAssetTask t = tm.GetTaskData(o);
            string title = (t != null) ? t.m_TitleText : "<TASK_MISSING>";

            sb.AppendLine("  [" + i + "] offerId=" + o.m_OfferId +
                          " task=" + o.m_TaskGuid +
                          " title=" + title +
                          " createdDay=" + o.m_CreatedDay +
                          " expireDay=" + o.m_ExpireDay +
                          " seed=" + o.m_Seed);
        }

        // ---- Explore Available
        sb.AppendLine("-- ExploreAvailables --");
        for (int i = 0; i < ps.m_ExploreAvailables.Count; i++)
        {
            TaskOfferRecord o = ps.m_ExploreAvailables[i];
            if (o == null) continue;

            DataAssetTask t = tm.GetTaskData(o);
            string title = (t != null) ? t.m_TitleText : "<TASK_MISSING>";

            sb.AppendLine("  [" + i + "] offerId=" + o.m_OfferId +
                          " task=" + o.m_TaskGuid +
                          " title=" + title +
                          " createdDay=" + o.m_CreatedDay +
                          " expireDay=" + o.m_ExpireDay +
                          " seed=" + o.m_Seed);
        }

        // ---- Contract Active
        sb.AppendLine("-- ContractActive --");
        for (int i = 0; i < ps.m_ContractActive.Count; i++)
        {
            TaskOfferRecord o = ps.m_ContractActive[i];
            if (o == null) continue;

            DataAssetTask t = tm.GetTaskData(o);
            string title = (t != null) ? t.m_TitleText : "<TASK_MISSING>";

            sb.AppendLine("  [" + i + "] offerId=" + o.m_OfferId +
                          " task=" + o.m_TaskGuid +
                          " title=" + title +
                          " createdDay=" + o.m_CreatedDay +
                          " expireDay=" + o.m_ExpireDay +
                          " seed=" + o.m_Seed);
        }

        // ---- Intel Active
        sb.AppendLine("-- IntelActive --");
        for (int i = 0; i < ps.m_IntelActive.Count; i++)
        {
            TaskOfferRecord o = ps.m_IntelActive[i];
            if (o == null) continue;

            DataAssetTask t = tm.GetTaskData(o);
            string title = (t != null) ? t.m_TitleText : "<TASK_MISSING>";

            sb.AppendLine("  [" + i + "] offerId=" + o.m_OfferId +
                          " task=" + o.m_TaskGuid +
                          " title=" + title +
                          " createdDay=" + o.m_CreatedDay +
                          " expireDay=" + o.m_ExpireDay +
                          " seed=" + o.m_Seed);
        }

        Debug.Log(sb.ToString());
    }
   
}
