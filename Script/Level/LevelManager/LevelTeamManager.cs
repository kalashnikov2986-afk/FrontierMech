using UnityEngine;
using System.Collections.Generic;
using System;
using System.Collections;
using static DropPodBase;

//-----------------------------------
// SideTeams
// - 管理单个阵营的所有 AI 队伍容器
//-----------------------------------
[Serializable]
public class SideTeams
{
    public List<AITeam> m_Teams = new List<AITeam>();
}

//-----------------------------------
// LevelTeamManager
// - 关卡内队伍总管：创建/更新/移除/编队/空投生成
// - 已适配 bitmask 枚举 Side
//-----------------------------------
public class LevelTeamManager : MonoBehaviour
{
    public static LevelTeamManager Instance { get; private set; }

    // Dictionary 不需要暴露到 Inspector
    private Dictionary<GameConstants.Side, SideTeams> m_TeamSides = new Dictionary<GameConstants.Side, SideTeams>();

    // 固定支持的“单一”阵营（按位）
    private static readonly GameConstants.Side[] s_SingleSides =
    {
        GameConstants.Side.SideA,
        GameConstants.Side.SideB,
        GameConstants.Side.SideC,
        GameConstants.Side.Neutral
    };

    //-----------------------------------
    // Awake
    // - 单例初始化；重复实例销毁（防重复 Initialize）
    //-----------------------------------
    private void Awake()
    {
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

    //-----------------------------------
    // OnDestroy
    //-----------------------------------
    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    //-----------------------------------
    // Initialize
    // - 重置所有阵营容器（字典版）
    //-----------------------------------
    protected void Initialize()
    {
        m_TeamSides.Clear();
        for (int i = 0; i < s_SingleSides.Length; i++)
        {
            m_TeamSides.Add(s_SingleSides[i], new SideTeams());
        }
    }

    //-----------------------------------
    // Update
    // - 游戏进行阶段驱动各队伍 Update（拍快照防修改）
    //-----------------------------------
    protected void Update()
    {
        if (LevelCombatLevelManager.Instance == null ||
            LevelCombatLevelManager.Instance.m_LevelCombatPhaseSwitcher.GetCurPhaseEnum() != CombatLevelPhase.Phase.GamePlayPhase)
        {
            return;
        }
        if (GameMain.Instance != null && GameMain.Instance.IsPauseGame())
        {
            return;
        }

        foreach (KeyValuePair<GameConstants.Side, SideTeams> pair in m_TeamSides)
        {
            List<AITeam> teams = pair.Value != null ? pair.Value.m_Teams : null;
            if (teams == null || teams.Count == 0) continue;

            // BUGFIX: 拍快照，避免队伍在 Update 内增删导致遍历越界
            List<AITeam> snapshot = new List<AITeam>(teams);
            for (int j = 0; j < snapshot.Count; j++)
            {
                AITeam t = snapshot[j];
                if (t != null) t.Update();
            }
        }
    }

    //-----------------------------------
    // TeamDie
    // - 队伍死亡后从其阵营移除（支持 bitmask）
    //-----------------------------------
    public void TeamDie(AITeam team)
    {
        if (team == null) return;
        GameConstants.Side teamSide = team.GetSide();
        RemoveTeamFromSides(teamSide, team);
    }

    //-----------------------------------
    // ClearAllTeams
    //-----------------------------------
    public void ClearAllTeams()
    {
        foreach (KeyValuePair<GameConstants.Side, SideTeams> pair in m_TeamSides)
        {
            pair.Value.m_Teams.Clear();
        }
    }

    //-----------------------------------
    // GetTeams
    // - 获取指定阵营(可组合)的队伍列表（返回新List）
    // - 传 All / SideA|SideB 都可以
    //-----------------------------------
    public List<AITeam> GetTeams(GameConstants.Side sideMask)
    {
        List<AITeam> result = new List<AITeam>();
        if (sideMask == GameConstants.Side.None)
        {
            return result;
        }

        foreach (KeyValuePair<GameConstants.Side, SideTeams> pair in m_TeamSides)
        {
            if ((sideMask & pair.Key) != 0)
            {
                result.AddRange(pair.Value.m_Teams);
            }
        }
        return result;
    }

    //-----------------------------------
    // CreateTeam
    // - 创建空队伍并挂到指定阵营（单一阵营）
    // - 若给了组合位，会取第一个有效位并警告
    //-----------------------------------
    public AITeam CreateTeam(GameConstants.Side side, bool bAutoRemoveTeam)
    {
        AITeam team = new AITeam(bAutoRemoveTeam);
        GameConstants.Side finalSide = GetSingleSideOrFallback(side);
        EnsureSideContainer(finalSide).m_Teams.Add(team);
        return team;
    }

    //-----------------------------------
    // CreateTeamFromData
    //-----------------------------------
    public AITeam CreateTeamFromData(DataAssetTeam data, bool bAutoRemoveTeam)
    {
        if (data == null)
        {
            Debug.LogWarning("CreateTeamFromData: data is null");
            return null;
        }

        AITeam team = CreateTeam(data.m_Side, bAutoRemoveTeam);
        if (team == null) return null;

        team.SetTeamData(data);

        for (int n = 0; n < data.m_Members.Count; n++)
        {
            AIData aiData = data.m_Members[n];
            if (LevelUnitManager.Instance == null)
            {
                Debug.LogWarning("CreateTeamFromData: LevelUnitManager.Instance is null");
                continue;
            }

            UnitCore unitCore = LevelUnitManager.Instance.SpawnUnit(aiData.m_UnitToSpawn, Vector3.zero, Quaternion.identity, data.m_Side);
            if (unitCore == null)
            {
                Debug.LogWarning("CreateTeamFromData: SpawnUnit failed for index " + n);
                continue;
            }

            PawnAISystem pawnAI = unitCore.GetPawnAISystem();
            if (pawnAI != null)
            {
                pawnAI.SetAIData(aiData);
                team.AddMember(pawnAI);
                pawnAI.SetIndexInTeamData(n);
            }
        }
        return team;
    }

    //-----------------------------------
    // RemoveTeam
    // - 从所有命中的阵营容器中移除队伍并标记死亡
    //-----------------------------------
    public void RemoveTeam(AITeam team)
    {
        if (team == null) return;

        team.Dead(false);
        GameConstants.Side teamSide = team.GetSide();
        RemoveTeamFromSides(teamSide, team);
    }

    //-----------------------------------
    // SpawnTeamInst
    //-----------------------------------
    public AITeam SpawnTeamInst(DataAssetTeam teamData, Vector3 pt, Vector3 dir, List<Vector3> spawnPoints, Action<AITeam> callback = null, bool bAutoRemoveTeam = true)
    {
        AITeam team = CreateTeamFromData(teamData, bAutoRemoveTeam);
        if (team == null) return null;

        SetMemberFormationForTeam(team, pt, dir, spawnPoints);
        if (callback != null) callback(team);
        return team;
    }

    //-----------------------------------
    // SpawnTeamDrop
    //-----------------------------------
    public void SpawnTeamDrop(DataAssetTeam teamData, GameObject dropPodPrefab, Vector3 pt, Vector3 dir, List<Vector3> spawnPoints, Action<AITeam> callback, bool bAutoRemoveTeam = true)
    {
        StartCoroutine(SpawnTeamDropRoutine(teamData, dropPodPrefab, pt, dir, spawnPoints, callback, bAutoRemoveTeam));
    }

    //-----------------------------------
    // SpawnTeamDropRoutine
    //-----------------------------------
    private IEnumerator SpawnTeamDropRoutine(DataAssetTeam teamData, GameObject dropPodPrefab, Vector3 pt, Vector3 dir, List<Vector3> spawnPoints, Action<AITeam> callback, bool bAutoRemoveTeam = true)
    {
        if (teamData == null || dropPodPrefab == null)
        {
            Debug.LogWarning("SpawnTeamDropRoutine: invalid params");
            yield break;
        }

        int memberCount = teamData.m_Members != null ? teamData.m_Members.Count : 0;
        if (memberCount <= 0)
        {
            Debug.LogWarning("SpawnTeamDropRoutine: no members");
            yield break;
        }

        DropPodBase poddata = dropPodPrefab.GetComponent<DropPodBase>();
        if (poddata == null)
        {
            Debug.LogWarning("SpawnTeamDropRoutine: DropPodBase missing");
            yield break;
        }

        Vector3 dropDir = Vector3.down;

        if (poddata.m_DropBatchType == DropBatchType.EachPodForEachUnit)
        {
            if (spawnPoints == null || spawnPoints.Count == 0)
            {
                Debug.LogWarning("SpawnTeamDropRoutine: spawnPoints required for EachPodForEachUnit");
                yield break;
            }

            int podsToSpawn = Math.Min(spawnPoints.Count, memberCount);
            int landedCount = 0;
            float maxDuration = 0f;

            for (int i = 0; i < podsToSpawn; i++)
            {
                Vector3 targetPos = Utility.LocalToWorld(spawnPoints[i], pt, dir);
                GameObject pod = Instantiate(dropPodPrefab, targetPos, Quaternion.identity);
                DropPodBase podScript = pod.GetComponent<DropPodBase>();
                if (podScript != null)
                {
                    float duration;
                    podScript.StartDrop(targetPos, dropDir, () => { landedCount++; }, out duration);
                    if (duration > maxDuration) maxDuration = duration;
                }
            }

            float elapsed = 0f;
            while (landedCount < podsToSpawn || elapsed < maxDuration)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            AITeam team = SpawnTeamInst(teamData, pt, dir, spawnPoints, callback, bAutoRemoveTeam);
            yield break;
        }
        else if (poddata.m_DropBatchType == DropBatchType.OnePodForAll)
        {
            GameObject pod = Instantiate(dropPodPrefab, pt, Quaternion.identity);
            DropPodBase podScript = pod.GetComponent<DropPodBase>();
            if (podScript != null)
            {
                bool done = false;
                float duration;
                podScript.StartDrop(pt, dropDir, () =>
                {
                    done = true;
                    AITeam team = SpawnTeamInst(teamData, pt, dir, spawnPoints, callback, bAutoRemoveTeam);
                }, out duration);

                float elapsed = 0f;
                while (!done && elapsed < duration)
                {
                    elapsed += Time.deltaTime;
                    yield return null;
                }
            }
        }
    }

    //-----------------------------------
    // SetMemberFormationForTeam
    //-----------------------------------
    public static void SetMemberFormationForTeam(AITeam team, Vector3 centerPt, Vector3 dir, List<Vector3> spawnPoints)
    {
        if (team == null) return;

        List<PawnAISystem> members = team.GetAllMembers();
        if (members == null || members.Count == 0) return;

        List<Vector3> inPoses = new List<Vector3>(members.Count);
        List<Vector3> inDirs = new List<Vector3>(members.Count);
        for (int i = 0; i < members.Count; ++i)
        {
            inPoses.Add(centerPt);
            inDirs.Add(dir);
        }

        List<Vector3> outPoses;
        List<Vector3> outDirs;
        GetMemberFormationForTeam(team, centerPt, dir, inPoses, inDirs, out outPoses, out outDirs, GameConstants.m_DefaultFormationDistance);

        if (spawnPoints != null && spawnPoints.Count > 0)
        {
            int n = Math.Min(spawnPoints.Count, outPoses.Count);
            for (int i = 0; i < n; ++i)
            {
                outPoses[i] = Utility.LocalToWorld(spawnPoints[i], centerPt, dir);
                outDirs[i] = dir;
            }
        }

        for (int i = 0; i < members.Count && i < outPoses.Count; ++i)
        {
            PawnAISystem m = members[i];
            if (m == null || m.GetUnitCore() == null) continue;

            AIMovementSystem move = m.GetUnitCore().GetAIMovementSystem();
            if (move != null) move.SetPosition(outPoses[i]);

            m.GetUnitCore().transform.rotation = Quaternion.LookRotation(outDirs[i]);
        }
    }

    //-----------------------------------
    // SetMemberFormationForMember
    //-----------------------------------
    public static void SetMemberFormationForMember(
        AITeam team,
        int indexInTeamData,
        Transform centerPt,
        List<Vector3> spawnPoints)
    {
        if (team == null) return;

        PawnAISystem member = null;
        foreach (PawnAISystem m in team.GetAllMembers())
        {
            if (m != null && m.GetIndexInTeamData() == indexInTeamData)
            {
                member = m; break;
            }
        }
        if (member == null)
        {
            Debug.LogWarning("SetMemberFormationForMember: no member with index " + indexInTeamData);
            return;
        }

        Vector3 pos = centerPt ? centerPt.position : Vector3.zero;
        Vector3 dir = centerPt ? Utility.PlaneDirection(centerPt.forward) : Vector3.forward;

        Vector3 finalPos = pos;
        Vector3 finalDir = dir;

        if (spawnPoints != null && indexInTeamData >= 0 && indexInTeamData < spawnPoints.Count)
        {
            finalPos = centerPt ? centerPt.TransformPoint(spawnPoints[indexInTeamData]) : spawnPoints[indexInTeamData];
        }
        if (centerPt) finalDir = Utility.PlaneDirection(centerPt.forward);

        AIMovementSystem moveSys = member.GetUnitCore() != null ? member.GetUnitCore().GetAIMovementSystem() : null;
        if (moveSys != null) moveSys.SetPosition(finalPos);
        if (member.GetUnitCore() != null)
            member.GetUnitCore().transform.rotation = Quaternion.LookRotation(finalDir);
    }

    //-----------------------------------
    // GetMemberFormationForTeam
    //-----------------------------------
    public static void GetMemberFormationForTeam(
        AITeam team,
        Vector3 centerPt,
        Vector3 centerDir,
        List<Vector3> pts,
        List<Vector3> dirs,
        out List<Vector3> outPoses,
        out List<Vector3> outDirs,
        float radius)
    {
        outPoses = new List<Vector3>();
        outDirs = new List<Vector3>();
        if (team == null) return;

        List<PawnAISystem> members = team.GetAllMembers();
        if (members == null || members.Count == 0) return;

        List<Vector3> curPoses = new List<Vector3>(members.Count);
        for (int i = 0; i < members.Count; ++i)
        {
            PawnAISystem m = members[i];
            UnitCore uc = m != null ? m.GetUnitCore() : null;
            curPoses.Add(uc ? uc.transform.position : centerPt);
        }

        int rowNum = Utility.GetSquareRowNumber(curPoses.Count);
        Vector3 dir = Utility.PlaneDirection(centerDir);

        List<Vector3> outFormationPoses = FormationGenerator.GenerateRectangleFormation(
            curPoses, centerPt, dir, rowNum, radius);

        for (int i = 0; i < outFormationPoses.Count; ++i)
        {
            outPoses.Add(outFormationPoses[i]);
            outDirs.Add(dir);
        }
    }

    //-----------------------------------
    // RemoveTeamFromSides
    // - 按位掩码从所有命中的 Side 容器中删除
    //-----------------------------------
    private void RemoveTeamFromSides(GameConstants.Side sideMask, AITeam team)
    {
        if (team == null) return;
        foreach (KeyValuePair<GameConstants.Side, SideTeams> pair in m_TeamSides)
        {
            if ((sideMask & pair.Key) != 0)
            {
                pair.Value.m_Teams.Remove(team);
            }
        }
    }

    //-----------------------------------
    // EnsureSideContainer
    // - 确保单一 side 在字典中存在
    //-----------------------------------
    private SideTeams EnsureSideContainer(GameConstants.Side singleSide)
    {
        SideTeams container;
        if (!m_TeamSides.TryGetValue(singleSide, out container))
        {
            container = new SideTeams();
            m_TeamSides.Add(singleSide, container);
        }
        return container;
    }

    //-----------------------------------
    // GetSingleSideOrFallback
    // - 把可能是组合的 side 归一成单一 side
    //-----------------------------------
    private GameConstants.Side GetSingleSideOrFallback(GameConstants.Side side)
    {
        // 已经是单一位
        if (side != GameConstants.Side.None && (((int)side & ((int)side - 1)) == 0))
        {
            return side;
        }

        // 是组合/All/None → 取第一个存在的容器
        for (int i = 0; i < s_SingleSides.Length; i++)
        {
            if ((side & s_SingleSides[i]) != 0)
            {
                Debug.LogWarning("LevelTeamManager: CreateTeam got a combined side: " + side + ", using " + s_SingleSides[i]);
                return s_SingleSides[i];
            }
        }

        // 全都不命中，就当 Neutral
        Debug.LogWarning("LevelTeamManager: CreateTeam got invalid side: " + side + ", using Neutral");
        return GameConstants.Side.Neutral;
    }
}
