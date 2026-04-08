using UnityEngine;
public partial class GlobalDebugManager
{
    // -----------------------------------
    // 任务调试命令
    // -----------------------------------
    private void Mission_List(string[] args)
    {
        GlobalTaskDatabase list = GlobalStaticDataManager.Instance?.m_GlobalTaskDatabase;
        Debug.Log("[MissionDebug] Candidates:");
        for (int i = 0; i < list.GetAll().Count; i++)
        {
            DataAssetTask md = list.GetAll()[i];
            if (md != null) Debug.Log($"  {i}. {md.AssetGuid}");
        }
    }
    private void Mission_Load(string[] args)
    {
        if (args.Length < 1)
        {
            Debug.Log("Usage: mission.load <MissionId | index>");
            return;
        }

        LevelMissionManager mgr = LevelMissionManager.Instance;
        GlobalTaskDatabase list = GlobalStaticDataManager.Instance?.m_GlobalTaskDatabase;

        if (mgr == null) { Debug.LogError("[MissionDebug] LevelMissionManager not found in scene."); return; }
        if (list == null) { Debug.LogError("[MissionDebug] MissionDataList not found."); return; }

        DataAssetTask data = null;
        // 支持用下标或 MissionId
        if (int.TryParse(args[0], out int idx))
        {
            if (list.GetAll() != null &&
                idx >= 0 && idx < list.GetAll().Count)
                data = list.GetAll()[idx];
        }
        else
        {
            data = list.GetAll().Find(m => m != null && m.AssetGuid == args[0]);
        }

        if (data == null)
        {
            Debug.LogError($"[MissionDebug] Mission not found: {args[0]}");
            return;
        }
        mgr.LoadMission(data);
        //mgr.StartMission(data); // 显式开始
    }

   
    private void Mission_Stop(string[] args)
    {
        LevelMissionManager mgr = LevelMissionManager.Instance;
        if (mgr == null) { Debug.LogError("[MissionDebug] LevelMissionManager not found."); return; }
        mgr.StopMission();
        Debug.Log("[MissionDebug] Mission stopped.");
    }
    private void Mission_Status(string[] args)
    {
        LevelMissionManager mgr = LevelMissionManager.Instance;
        if (mgr == null) { Debug.LogError("[MissionDebug] LevelMissionManager not found."); return; }
        // 若你已添加 GetRuntimeStatus()（见下文审阅建议），直接调用；否则打印基础信息：
        string status = (mgr.m_ActiveMainMissionData != null)
            ? $"Active: {mgr.m_ActiveMainMissionData.AssetGuid}"
            : "Active: <none>";
        Debug.Log($"[MissionDebug] {status}");
    }
    private void Mission_Phase(string[] args)
    {
        LevelMissionManager mgr = LevelMissionManager.Instance;
        if (mgr == null) { Debug.LogError("[MissionDebug] LevelMissionManager not found."); return; }
        // 若你已添加 GetPhase()（见下文审阅建议），可以：
        // Debug.Log($"[MissionDebug] Phase: {mgr.GetPhase()}");
        Debug.Log("[MissionDebug] (tip) 可在 LevelMissionManager 暴露 GetPhase() 以便此命令输出更详细。");
    }
    private void Mission_RollSide(string[] args)
    {
        LevelMissionManager mgr = LevelMissionManager.Instance;
        if (mgr == null) { Debug.LogError("[MissionDebug] LevelMissionManager not found."); return; }
        // 若你已添加 TryRollSideObjective()（见下文审阅建议），直接调用；否则用 m_MissionRuntime?.TryRollSideObjective() 的透传方法
        // mgr.TryRollSideObjective();
        Debug.Log("[MissionDebug] (tip) 可在 LevelMissionManager 暴露 TryRollSideObjective() 以便此命令生效。");
    }
    private void SpawnWave(string[] args)
    {
        if (args.Length == 2)
        {
            string scheduleID = args[0];
            string teamGroup = args[1];
            //LevelCombatLevelManager.Instance.m_LevelCombatSpawn.SpawnWave(scheduleID, teamGroup);
        }
    }
    private void Load_Plan(string[] args)
    {
        Mission_Load(args);
        PlanChunk(args);
    }
    private void PlanChunk(string[] args)
    {
        GlobalTaskDatabase list = GlobalStaticDataManager.Instance?.m_GlobalTaskDatabase;
        LevelMissionManager mgr = LevelMissionManager.Instance;
        MissionRuntime mr = mgr.GetCurMissionRuntime();
        LevelChunkManager.Instance.PlanChunk(mr);
        mgr.StartMission(mr.GetMissionData());
    }

    private void PlanMissionChunk(string[] args)
    {
        LevelMissionManager mgr = LevelMissionManager.Instance;
        MissionRuntime mr = mgr.GetCurMissionRuntime();
        LevelChunkManager.Instance.PlanChunk(mr);
    }
    private void ClearChunk(string[] args)
    {
        LevelChunkManager.Instance.Clear();
    }
}
