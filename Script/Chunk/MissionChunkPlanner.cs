using System;
using System.Collections.Generic;
using UnityEngine;

//---------------------------------------------------
//  地图路径chunk和任务点规划器
//---------------------------------------------------

//返回的结果数据
public class ChunkPointDataPlanResult
{
    public ChunkPointMarker m_Marker = null;          //对应的Marker对象（运行时）
    public ObjectiveData m_ObjectiveData;             //Mission中的任务目标数据
    public ChunkPointData m_ChunkPointData;           //Chunk中的点数据
    public Vector2 m_PosRange = new Vector2(0f, 1f);  //任务点偏好归一区间（仅主任务使用）
    public ChunkPlanerResultData m_ChunkPlanerResultData;//所属块结果数据
    public float m_GlobalSplinePos = 0;               //全局曲线位置
    public int m_ObjectiveIndex = 0;                  //主任务目标在Mission中的索引（非主任务 = -1）
    public ObjectiveRuntime m_ObjectiveRuntime;       //任务运行时对象
    public Vector3 m_WorldPos;                        // 世界坐标
    public ObjectiveType m_ObjectiveTypeSelected;     //m_ObjectiveData 中 任务类型随机结果
    public int m_ChunkPointLinkSelected = -1;         //m_ChunkPointData 中 关联完成点索引随机结果
}

//某个区块的结果结构
public class ChunkPlanerResultData
{
    public ChunkAssetInfo m_Chunk;  //规划的区块数据。
    public List<ChunkPointDataPlanResult> m_SelectedChunkPointData = new List<ChunkPointDataPlanResult>();
    public string m_SelectedMainPointId; // 本 chunk 槽位选中的 MainObjective 点ID（可空）
}

//---------------------------------------------------
//统一候选视图：把所有 ChunkPointData 拉平成跨 chunk 的全局表
//---------------------------------------------------
public struct FlatPoint
{
    public ChunkPlanerResultData m_ChunkPlanerResultData;//所属块结果数据
    public float m_GlobalSplinePos;                     // 全局距离
    public ChunkPointData m_ChunkPointData;             //Chunk中的点数据
    public Vector3 m_WorldPos;                          // 世界坐标
}

//---------------------------------------------------
// Planner Param
//---------------------------------------------------
public class ChunkPlanerParam
{
    public class SingleChunkParam
    {
        //public int m_FixedChunkIndex;            // -1 随机
        public string m_FixedChunkGuid; // "" 随机
        public List<int> m_MainObjectiveIndices; // 主任务索引（可多个，共用一个点；空/含-1表示无）
    }

    public MissionRuntime m_MissionRuntime;
    public List<SingleChunkParam> m_SingleChunkParams;
}

//---------------------------------------------------
// MissionChunkPlanner
//---------------------------------------------------
public class MissionChunkPlanner
{
    //规划参数
    private ChunkPlanerParam m_PlanerParam;

    //规划结果
    private List<ChunkPlanerResultData> m_GeneratedPathInfo;
    private float m_PathLength = 0;

    //展平的所有可用点
    private List<FlatPoint> m_FlatPoints;

    private int m_ChunkCount = 0;
    private int m_MainCount = 0;
    private int m_ProgCount = 0;
    private int m_SideCount = 0;

    // 本次规划的“全局可用归一化范围”（由 MissionData 的 start/end 范围随机出来）
    private float m_RunAllMarkerStartT = 0f;
    private float m_RunAllMarkerEndT = 1f;

    // 为了避免每次 new List，给一个静态临时缓存（单线程规划完全OK）
    private static readonly List<ObjectiveType> s_TempObjectiveFlags = new List<ObjectiveType>(16);

    private float m_FinalMainObjectiveGlobalPos = -1f;

    // 临时缓存（避免GC）
    private static readonly List<int> s_TempCandidateIndices = new List<int>(128);

    //-----------------------------------
    // 构造
    //-----------------------------------
    public MissionChunkPlanner(ChunkPlanerParam cpp)
    {
        m_PlanerParam = cpp;

        m_ChunkCount = (m_PlanerParam != null && m_PlanerParam.m_SingleChunkParams != null)
            ? m_PlanerParam.m_SingleChunkParams.Count
            : 0;

        m_GeneratedPathInfo = new List<ChunkPlanerResultData>(m_ChunkCount);
    }

    public List<ChunkPlanerResultData> GetGeneratedPathInfo() { return m_GeneratedPathInfo; }
    public List<FlatPoint> GetFlatPoints() { return m_FlatPoints; }

    public float GetFinalMainObjectiveGlobalPos()
    {
        return m_FinalMainObjectiveGlobalPos;
    }

    //==================================================
    // Path Planning
    //==================================================

    public void PlanLevelPath()
    {
        m_GeneratedPathInfo.Clear();
        m_PathLength = 0;

        int totalChunkCount = (m_PlanerParam != null && m_PlanerParam.m_SingleChunkParams != null)
            ? m_PlanerParam.m_SingleChunkParams.Count
            : 0;

        EnsureCapacityWithDefault(m_GeneratedPathInfo, totalChunkCount);

        // 先放固定块
        PlanAllFixedChunks();

        // 再扫描补全未确定格（并同时把 main point id 选出来）
        SelectAllUnfixedChunks();
    }

    //-----------------------------------
    // 确保长度
    //-----------------------------------
    private static void EnsureCapacityWithDefault(List<ChunkPlanerResultData> list, int length)
    {
        while (list.Count < length)
        {
            list.Add(new ChunkPlanerResultData
            {
                m_Chunk = null,
                m_SelectedMainPointId = null
            });
        }
    }

    //-----------------------------------
    // 第一步：实例化所有固定位置
    //-----------------------------------
    private void PlanAllFixedChunks()
    {
        GlobalChunkDatabase poolConnection = GlobalStaticDataManager.Instance.m_GlobalChunkDatabaseConnection;
        GlobalChunkDatabase poolObjective = GlobalStaticDataManager.Instance.m_GlobalChunkDatabaseObjective;
        int n = m_PlanerParam.m_SingleChunkParams.Count;

        for (int i = 0; i < n; ++i)
        {
            GlobalChunkDatabase pool = (i % 2 != 0) ? poolConnection : poolObjective;
            ChunkPlanerParam.SingleChunkParam sp = m_PlanerParam.m_SingleChunkParams[i];

            bool bFix = sp.m_FixedChunkGuid != "";
            if (bFix)
            {
                ChunkAssetInfo fixedChunk = pool.GetByKey(sp.m_FixedChunkGuid);

                m_GeneratedPathInfo[i].m_Chunk = fixedChunk;
                m_PathLength += fixedChunk.m_SplineLength;

                // 如果该 slot 需要主任务点，则在固定 chunk 上先选一个 main point id
                if (SlotHasMainObjectives(sp))
                {
                    string pid;
                    if (!TryPickMainPointIdForSlot(fixedChunk, sp.m_MainObjectiveIndices, out pid))
                    {
                        Debug.LogError($"[MissionChunkPlanner] slot {i}：固定块 {sp.m_FixedChunkGuid} 不包含可承载该槽位主任务的 MainObjective 点。");
                    }
                    else
                    {
                        m_GeneratedPathInfo[i].m_SelectedMainPointId = pid;
                    }
                }
            }
        }
    }

    //-----------------------------------
    // 逐格扫描补全未确定位置
    //-----------------------------------
    private bool SelectAllUnfixedChunks()
    {
        int n = m_PlanerParam.m_SingleChunkParams.Count;

        for (int i = 0; i < n; ++i)
        {
            if (m_GeneratedPathInfo[i].m_Chunk != null)
            {
                // 已确定（固定/之前已填好）：若需要 main 且还没选 id，则补选一次
                ChunkPlanerParam.SingleChunkParam sp0 = m_PlanerParam.m_SingleChunkParams[i];
                if (SlotHasMainObjectives(sp0) && string.IsNullOrEmpty(m_GeneratedPathInfo[i].m_SelectedMainPointId))
                {
                    string pid0;
                    if (TryPickMainPointIdForSlot(m_GeneratedPathInfo[i].m_Chunk, sp0.m_MainObjectiveIndices, out pid0))
                    {
                        m_GeneratedPathInfo[i].m_SelectedMainPointId = pid0;
                    }
                }
                continue;
            }

            ChunkPlanerParam.SingleChunkParam sp = m_PlanerParam.m_SingleChunkParams[i];

            bool hasLeft = (i - 1 >= 0) && (m_GeneratedPathInfo[i - 1].m_Chunk != null);
            bool hasRight = (i + 1 < n) && (m_GeneratedPathInfo[i + 1].m_Chunk != null);

            bool needEnter = false;
            bool needExit = false;
            CardinalDir requiredEnterDir = CardinalDir.North;
            CardinalDir requiredExitDir = CardinalDir.North;

            if (hasLeft)
            {
                needEnter = true;
                requiredEnterDir = GlobalChunkDatabase.Opposite(m_GeneratedPathInfo[i - 1].m_Chunk.m_ExitDir);
            }
            if (hasRight)
            {
                needExit = true;
                requiredExitDir = GlobalChunkDatabase.Opposite(m_GeneratedPathInfo[i + 1].m_Chunk.m_EntranceDir);
            }

            ChunkAssetInfo picked;
            string selectedMainPointId;

            if (!TryPickChunkForSlot(
                    i,
                    sp,
                    needEnter, requiredEnterDir,
                    needExit, requiredExitDir,
                    out picked,
                    out selectedMainPointId))
            {
                Debug.LogError($"[MissionChunkPlanner] slot {i}：无法找到满足约束的 chunk。");
                return false;
            }

            m_GeneratedPathInfo[i].m_Chunk = picked;
            m_GeneratedPathInfo[i].m_SelectedMainPointId = selectedMainPointId;

            m_PathLength += picked.m_SplineLength;
        }

        return true;
    }

    private static bool SlotHasMainObjectives(ChunkPlanerParam.SingleChunkParam sp)
    {
        if (sp == null || sp.m_MainObjectiveIndices == null) return false;
        for (int i = 0; i < sp.m_MainObjectiveIndices.Count; ++i)
        {
            if (sp.m_MainObjectiveIndices[i] >= 0) return true;
        }
        return false;
    }

    private bool TryPickMainPointIdForSlot(ChunkAssetInfo chunk, List<int> mainIndices, out string pointId)
    {
        pointId = null;
        if (chunk == null || chunk.m_PointCandidates == null) return false;

        if (mainIndices == null || mainIndices.Count == 0) return false;

        List<ObjectiveData> mainObjs = m_PlanerParam.m_MissionRuntime.GetMainObjectives();
        if (mainObjs == null) return false;

        // 找到一个 MainObjective 点，能承载该槽位所有主任务（多个索引可共享）
        for (int p = 0; p < chunk.m_PointCandidates.Count; ++p)
        {
            ChunkPointData cpd = chunk.m_PointCandidates[p];
            if (cpd.m_PointKind != ChunkPointKind.MainObjective) continue;

            bool ok = true;
            for (int k = 0; k < mainIndices.Count; ++k)
            {
                int objIndex = mainIndices[k];
                if (objIndex < 0) continue;
                if (objIndex >= mainObjs.Count)
                {
                    ok = false;
                    break;
                }

                ObjectiveData od = mainObjs[objIndex];
                if (!MatchObjectiveMask(cpd, od))
                {
                    ok = false;
                    break;
                }
            }

            if (ok)
            {
                pointId = cpd.m_Id;
                return !string.IsNullOrEmpty(pointId);
            }
        }

        return false;
    }

    private bool TryPickChunkForSlot(
        int index,
        ChunkPlanerParam.SingleChunkParam sp,
        bool hasEnter, CardinalDir requiredEnterDir,
        bool hasExit, CardinalDir requiredExitDir,
        out ChunkAssetInfo picked,
        out string selectedMainPointId)
    {
        bool bConnection = false;
        if (index % 2 != 0)
            bConnection = true;
        picked = null;
        selectedMainPointId = null;
        List<ChunkAssetInfo> all = null;
        if (bConnection)
            all = GlobalStaticDataManager.Instance.m_GlobalChunkDatabaseConnection.chunks;
        else
            all = GlobalStaticDataManager.Instance.m_GlobalChunkDatabaseObjective.chunks;

        if (all == null || all.Count == 0) return false;

        bool needMain = SlotHasMainObjectives(sp);

        // 先收集满足方向约束 & (可选)主任务点约束 的候选
        List<ChunkAssetInfo> pool = new List<ChunkAssetInfo>(64);

        for (int i = 0; i < all.Count; ++i)
        {
            ChunkAssetInfo c = all[i];
            if (c == null) continue;

            if (hasEnter && c.GetEntranceDir() != requiredEnterDir) continue;
            if (hasExit && c.GetExitDir() != requiredExitDir) continue;

            if (needMain)
            {
                string pid;
                if (!TryPickMainPointIdForSlot(c, sp.m_MainObjectiveIndices, out pid))
                {
                    continue;
                }
            }

            pool.Add(c);
        }

        if (pool.Count == 0) return false;

        int pickIndex = LevelMissionManager.Instance.RandomRange(0, pool.Count);
        picked = pool[pickIndex];

        if (needMain)
        {
            if (!TryPickMainPointIdForSlot(picked, sp.m_MainObjectiveIndices, out selectedMainPointId))
            {
                return false;
            }
        }

        return true;
    }

    //==================================================
    // Points Planning
    //==================================================

    public void PlanPointsForPath()
    {
        m_FinalMainObjectiveGlobalPos = -1f;

        List<ObjectiveData> mainObjectives = m_PlanerParam.m_MissionRuntime.GetMainObjectives();
        m_MainCount = (mainObjectives != null) ? mainObjectives.Count : 0;

        DataAssetTask missionData = m_PlanerParam.m_MissionRuntime.GetMissionData();

        // ⚠这里我按你之前那版的字段名（ProgressionObjectiveCountMin/Max）写，避免你贴的“ProgressObjective”拼写导致编译问题
        m_ProgCount = LevelMissionManager.Instance.RandomRange(
            missionData.m_ProgressObjectiveCountMin,
            missionData.m_ProgressObjectiveCountMax + 1);

        m_SideCount = LevelMissionManager.Instance.RandomRange(
            missionData.m_SideObjectiveCountMin,
            missionData.m_SideObjectiveCountMax + 1);

        FlatPoints();
        PlanningAllObjectives();
    }

    private void FlatPoints()
    {
        m_FlatPoints = new List<FlatPoint>(128);

        float globalOffset = 0f;

        for (int i = 0; i < m_GeneratedPathInfo.Count; ++i)
        {
            ChunkPlanerResultData chunkRes = m_GeneratedPathInfo[i];
            if (chunkRes == null || chunkRes.m_Chunk == null)
            {
                Debug.LogError("[MissionChunkPlanner] FlatPoints: chunkRes 或 m_Chunk 为空，请先完成 PlanLevelPath。");
                return;
            }

            float chunkLen = Mathf.Max(0f, chunkRes.m_Chunk.m_SplineLength);
            List<ChunkPointData> pts = chunkRes.m_Chunk.m_PointCandidates;

            if (pts != null)
            {
                for (int p = 0; p < pts.Count; ++p)
                {
                    ChunkPointData point = pts[p];

                    float localDist = Mathf.Clamp(point.m_SplineDistance, 0f, chunkLen);
                    float gPos = globalOffset + localDist;

                    FlatPoint fp = new FlatPoint
                    {
                        m_ChunkPlanerResultData = chunkRes,
                        m_GlobalSplinePos = gPos,
                        m_ChunkPointData = point,
                        m_WorldPos = point.m_Pos
                    };

                    m_FlatPoints.Add(fp);
                }
            }

            globalOffset += chunkLen;
        }

        m_PathLength = Mathf.Max(globalOffset, 0.0001f);

        // 按全局距离排序
        m_FlatPoints.Sort((a, b) => a.m_GlobalSplinePos.CompareTo(b.m_GlobalSplinePos));
    }

    //-----------------------------------
    // 规划所有目标点：Main(按顺序+偏好) + Prog/Side(均匀分布)
    //-----------------------------------
    //-----------------------------------
    // 规划所有目标点：
    // - Main：由 Slot 强制指定（同 Slot 多主任务共用一个 Main 点）
    // - Prog/Side：仍按窗口均匀分布（且必须在最后一个主任务点之前）
    //-----------------------------------
    private void PlanningAllObjectives()
    {
        if (m_FlatPoints == null || m_FlatPoints.Count == 0)
        {
            Debug.LogError("[MissionChunkPlanner] PlanningAllObjectives: FlatPoints 为空。");
            return;
        }

        DataAssetTask missionData = m_PlanerParam.m_MissionRuntime.GetMissionData();
        List<ObjectiveData> mainObjectives = m_PlanerParam.m_MissionRuntime.GetMainObjectives();
        int mainCount = (mainObjectives != null) ? mainObjectives.Count : 0;

        // 清空每个 chunk 的已选结果
        for (int i = 0; i < m_GeneratedPathInfo.Count; ++i)
        {
            ChunkPlanerResultData cr = m_GeneratedPathInfo[i];
            if (cr != null) cr.m_SelectedChunkPointData.Clear();
        }

        // 1) 从 MissionData 的范围里随机出“本次可用总区间”
        ComputeRunAllMarkerRange(missionData, out m_RunAllMarkerStartT, out m_RunAllMarkerEndT);

        bool[] used = new bool[m_FlatPoints.Count];

        //-----------------------------------
        // 2) 主任务：由 Slot 映射强制点位（同点可被多个主任务复用）
        //-----------------------------------
        float[] mainGlobalPosByIndex = new float[mainCount];
        for (int i = 0; i < mainCount; ++i) mainGlobalPosByIndex[i] = -1f;

        int slotCount = (m_PlanerParam.m_SingleChunkParams != null) ? m_PlanerParam.m_SingleChunkParams.Count : 0;
        for (int slot = 0; slot < slotCount; ++slot)
        {
            ChunkPlanerParam.SingleChunkParam sp = m_PlanerParam.m_SingleChunkParams[slot];
            if (!SlotHasMainObjectives(sp))
            {
                continue;
            }

            if (slot < 0 || slot >= m_GeneratedPathInfo.Count)
            {
                Debug.LogError($"[MissionChunkPlanner] 主任务槽位越界：slot={slot}，GeneratedCount={m_GeneratedPathInfo.Count}");
                return;
            }

            ChunkPlanerResultData owner = m_GeneratedPathInfo[slot];
            if (owner == null || owner.m_Chunk == null)
            {
                Debug.LogError($"[MissionChunkPlanner] 主任务槽位 chunk 为空：slot={slot}");
                return;
            }

            // 若还没选过该 slot 的 Main 点，则现在在该 chunk 内挑一个能承载“该 slot 所有主任务索引”的点
            if (string.IsNullOrEmpty(owner.m_SelectedMainPointId))
            {
                string pid;
                if (!TryPickMainPointIdForSlot(owner.m_Chunk, sp.m_MainObjectiveIndices, out pid))
                {
                    Debug.LogError($"[MissionChunkPlanner] slot={slot} chunk={owner.m_Chunk.m_ScenePath} 无可用 MainObjective 点（无法承载该槽位的主任务列表）。");
                    return;
                }
                owner.m_SelectedMainPointId = pid;
            }

            int mainFlatIndex = FindFlatPointIndex(owner, owner.m_SelectedMainPointId);
            if (mainFlatIndex < 0)
            {
                Debug.LogError($"[MissionChunkPlanner] slot={slot} 找不到已选 Main 点：PointId={owner.m_SelectedMainPointId}");
                return;
            }

            // 该 Main 点占用一次即可（允许该 slot 内多个主任务复用）
            used[mainFlatIndex] = true;

            FlatPoint mainFp = m_FlatPoints[mainFlatIndex];
            float gpos = mainFp.m_GlobalSplinePos;

            // 把该 slot 的主任务索引全部写入同一个点
            for (int k = 0; k < sp.m_MainObjectiveIndices.Count; ++k)
            {
                int objIndex = sp.m_MainObjectiveIndices[k];
                if (objIndex < 0) continue;

                if (objIndex >= mainCount)
                {
                    Debug.LogError($"[MissionChunkPlanner] slot={slot} 主任务索引越界：objIndex={objIndex}, mainCount={mainCount}");
                    return;
                }

                ObjectiveData obj = mainObjectives[objIndex];

                // range 仍保留给 UI/调试（即便点位不再由 range 决定）
                Vector2 range = GetSegmentWindow(objIndex, mainCount, m_RunAllMarkerStartT, m_RunAllMarkerEndT);

                WriteResultWithRandom(obj, mainFp, range, objIndex);

                mainGlobalPosByIndex[objIndex] = gpos;
            }
        }

        // 如果 mainCount>0，但没有任何主任务被映射/写入，直接结束（不放 prog/side）
        float lastMainGlobalPos = -1f;
        if (mainCount > 0)
        {
            // 以“最后一个主任务索引(mainCount-1)”为准；若它没被映射，则退化为所有主任务中的最大 gpos
            lastMainGlobalPos = mainGlobalPosByIndex[mainCount - 1];
            if (lastMainGlobalPos < 0f)
            {
                for (int i = 0; i < mainCount; ++i)
                {
                    if (mainGlobalPosByIndex[i] > lastMainGlobalPos)
                    {
                        lastMainGlobalPos = mainGlobalPosByIndex[i];
                    }
                }
            }

            if (lastMainGlobalPos < 0f)
            {
                // 没有主线点
                return;
            }

            // 可选：校验主任务的“顺序性”（索引递增时 gpos 不应倒退）
            for (int i = 1; i < mainCount; ++i)
            {
                float prev = mainGlobalPosByIndex[i - 1];
                float cur = mainGlobalPosByIndex[i];
                if (prev >= 0f && cur >= 0f && cur + 0.0001f < prev)
                {
                    Debug.LogError($"[MissionChunkPlanner] 主任务顺序错误：Main[{i - 1}] gpos={prev:F2} > Main[{i}] gpos={cur:F2}。请检查 m_MainObjectiveIndices 的 slot 映射顺序。");
                    return;
                }
            }
        }
        else
        {
            // 没有主任务定义：不安排额外任务（你也可以改成允许纯随机）
            return;
        }

        //-----------------------------------
        // 额外任务必须在“最后一个主线点”之前
        //-----------------------------------
        float lastMainT = lastMainGlobalPos / m_PathLength;
        float eps = 0.0001f;
        float extraEndT = Mathf.Min(m_RunAllMarkerEndT, Mathf.Clamp01(lastMainT - eps));

        if (extraEndT <= m_RunAllMarkerStartT + 0.0001f)
        {
            m_FinalMainObjectiveGlobalPos = lastMainGlobalPos;
            return;
        }

        //-----------------------------------
        // 3) Prog：均匀分布在 [runStart, extraEndT]
        //-----------------------------------
        for (int i = 0; i < m_ProgCount && missionData.m_ProgObjectives.GetCount() > 0; ++i)
        {
            Vector2 range = GetSegmentWindow(i, m_ProgCount, m_RunAllMarkerStartT, extraEndT);
            if (range.x >= extraEndT) break;

            ObjectiveData obj = null;
            if (missionData != null && missionData.m_ProgObjectives != null)
            {
                obj = missionData.m_ProgObjectives.PickRandomWeighted();
            }

            int pickIndex = PickIndexInWindow(
                ChunkPointKind.ProgressObjective,
                obj,
                range.x,
                range.y,
                used,
                -1f,
                false);

            if (pickIndex < 0) continue;
            if (m_FlatPoints[pickIndex].m_GlobalSplinePos >= lastMainGlobalPos) continue;

            used[pickIndex] = true;
            WriteResultWithRandom(obj, m_FlatPoints[pickIndex], range, -1);
        }

        //-----------------------------------
        // 4) Side：均匀分布在 [runStart, extraEndT]
        //-----------------------------------
        for (int i = 0; i < m_SideCount && missionData.m_SideObjectives.GetCount() > 0; ++i)
        {
            Vector2 range = GetSegmentWindow(i, m_SideCount, m_RunAllMarkerStartT, extraEndT);
            if (range.x >= extraEndT) break;

            ObjectiveData obj = null;
            if (missionData != null && missionData.m_SideObjectives != null)
            {
                obj = missionData.m_SideObjectives.PickRandomWeighted();
            }

            int pickIndex = PickIndexInWindow(
                ChunkPointKind.SideObjective,
                obj,
                range.x,
                range.y,
                used,
                -1f,
                false);

            if (pickIndex < 0) continue;
            if (m_FlatPoints[pickIndex].m_GlobalSplinePos >= lastMainGlobalPos) continue;

            used[pickIndex] = true;
            WriteResultWithRandom(obj, m_FlatPoints[pickIndex], range, -1);
        }

        m_FinalMainObjectiveGlobalPos = lastMainGlobalPos;
    }

    //==================================================
    // slot -> main point helpers
    //==================================================

    private int FindSlotIndexByMainObjectiveIndex(int mainIndex, out bool isFirstInSlot)
    {
        isFirstInSlot = false;

        if (m_PlanerParam == null || m_PlanerParam.m_SingleChunkParams == null) return -1;

        for (int s = 0; s < m_PlanerParam.m_SingleChunkParams.Count; ++s)
        {
            ChunkPlanerParam.SingleChunkParam sp = m_PlanerParam.m_SingleChunkParams[s];
            if (sp == null || sp.m_MainObjectiveIndices == null) continue;

            for (int k = 0; k < sp.m_MainObjectiveIndices.Count; ++k)
            {
                if (sp.m_MainObjectiveIndices[k] == mainIndex)
                {
                    // “第一个主任务”定义为：该 slot 的 MainObjectiveIndices 里，第一个 >=0 的索引
                    int firstValid = -1;
                    for (int t = 0; t < sp.m_MainObjectiveIndices.Count; ++t)
                    {
                        if (sp.m_MainObjectiveIndices[t] >= 0)
                        {
                            firstValid = sp.m_MainObjectiveIndices[t];
                            break;
                        }
                    }
                    isFirstInSlot = (firstValid == mainIndex);
                    return s;
                }
            }
        }

        return -1;
    }

    private int FindFlatIndexBySlotMainPoint(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= m_GeneratedPathInfo.Count) return -1;

        string pid = m_GeneratedPathInfo[slotIndex].m_SelectedMainPointId;
        if (string.IsNullOrEmpty(pid)) return -1;

        ChunkPlanerResultData owner = m_GeneratedPathInfo[slotIndex];
        for (int i = 0; i < m_FlatPoints.Count; ++i)
        {
            FlatPoint fp = m_FlatPoints[i];
            if (fp.m_ChunkPlanerResultData != owner) continue;
            if (fp.m_ChunkPointData.m_PointKind != ChunkPointKind.MainObjective) continue;
            if (fp.m_ChunkPointData.m_Id == pid)
            {
                return i;
            }
        }

        return -1;
    }

    //==================================================
    // 写入结果 + 随机选择 objectiveType/link
    //==================================================

    private static void WriteResultWithRandom(ObjectiveData obj, FlatPoint fp, Vector2 range, int mainIndex)
    {
        ChunkPlanerResultData owner = fp.m_ChunkPlanerResultData;

        ObjectiveType selectedType = PickObjectiveTypeSelected(obj, fp.m_ChunkPointData);
        int linkIndex = PickChunkPointLinkIndex(fp.m_ChunkPointData);

        ChunkPointDataPlanResult r = new ChunkPointDataPlanResult
        {
            m_ObjectiveData = obj,
            m_ChunkPointData = fp.m_ChunkPointData,
            m_PosRange = range,
            m_ChunkPlanerResultData = owner,
            m_GlobalSplinePos = fp.m_GlobalSplinePos,
            m_ObjectiveIndex = mainIndex,
            m_WorldPos = fp.m_WorldPos,

            m_ObjectiveTypeSelected = selectedType,
            m_ChunkPointLinkSelected = linkIndex
        };

        owner.m_SelectedChunkPointData.Add(r);
    }

    //-----------------------------------
    // 任务类型随机结果：从（任务mask ∩ 点位mask）里随机挑一个 flag
    //-----------------------------------
    private static ObjectiveType PickObjectiveTypeSelected(ObjectiveData obj, ChunkPointData point)
    {
        ObjectiveType objMask = ObjectiveType.None;
        if (obj != null)
        {
            objMask = obj.m_ObjectiveType;
        }

        ObjectiveType pointMask = point.m_ObjectiveMask;

        ObjectiveType cand = objMask;

        // 若任务没限制（None=0），则以点位允许为准
        if (cand == ObjectiveType.None)
        {
            cand = pointMask;
        }
        else if (pointMask != ObjectiveType.None)
        {
            ObjectiveType inter = cand & pointMask;
            if (inter != ObjectiveType.None)
            {
                cand = inter;
            }
        }

        List<ObjectiveType> flags = s_TempObjectiveFlags;
        flags.Clear();

        AddFlagIfPresent(flags, cand, ObjectiveType.Reach);
        AddFlagIfPresent(flags, cand, ObjectiveType.Eliminate);
        AddFlagIfPresent(flags, cand, ObjectiveType.Activate);
        AddFlagIfPresent(flags, cand, ObjectiveType.Search);
        AddFlagIfPresent(flags, cand, ObjectiveType.Protect);
        AddFlagIfPresent(flags, cand, ObjectiveType.Collect);
        AddFlagIfPresent(flags, cand, ObjectiveType.Survive);
        AddFlagIfPresent(flags, cand, ObjectiveType.DestroyItem);
        AddFlagIfPresent(flags, cand, ObjectiveType.ProtectItem);
        AddFlagIfPresent(flags, cand, ObjectiveType.TrainArrival);
        AddFlagIfPresent(flags, cand, ObjectiveType.ResumeTrain);

        if (flags.Count == 0)
        {
            return ObjectiveType.None;
        }

        int idx = LevelMissionManager.Instance.RandomRange(0, flags.Count);
        return flags[idx];
    }

    private static void AddFlagIfPresent(List<ObjectiveType> list, ObjectiveType mask, ObjectiveType flag)
    {
        if ((mask & flag) != 0)
        {
            list.Add(flag);
        }
    }

    //-----------------------------------
    // 从 ChunkPointData.m_LinkPoses 中随机选一个完成点索引
    //-----------------------------------
    private static int PickChunkPointLinkIndex(ChunkPointData p)
    {
        if (p.m_LinkPoses == null || p.m_LinkPoses.Count == 0) return -1;
        return LevelMissionManager.Instance.RandomRange(0, p.m_LinkPoses.Count);
    }

    //==================================================
    // Range / Window / Picking
    //==================================================

    private static void ComputeRunAllMarkerRange(DataAssetTask md, out float startT, out float endT)
    {
        if (md == null)
        {
            startT = 0f;
            endT = 1f;
            return;
        }

        float s0 = Mathf.Clamp01(md.m_AllMakerStartRange.x);
        float s1 = Mathf.Clamp01(md.m_AllMakerStartRange.y);
        if (s1 < s0) { float tmp = s0; s0 = s1; s1 = tmp; }

        float e0 = Mathf.Clamp01(md.m_AllMakerEndRange.x);
        float e1 = Mathf.Clamp01(md.m_AllMakerEndRange.y);
        if (e1 < e0) { float tmp = e0; e0 = e1; e1 = tmp; }

        startT = LevelMissionManager.Instance.RandomRange(s0, s1);
        endT = LevelMissionManager.Instance.RandomRange(e0, e1);

        if (endT <= startT + 0.02f)
        {
            float mid = 0.5f * (startT + endT);
            startT = Mathf.Clamp01(mid - 0.10f);
            endT = Mathf.Clamp01(mid + 0.10f);
            if (endT <= startT) endT = Mathf.Min(1f, startT + 0.10f);
        }
    }

    private static Vector2 GetSegmentWindow(int index, int count, float startT, float endT)
    {
        if (count <= 1)
        {
            return new Vector2(startT, endT);
        }

        float span = endT - startT;
        float seg = span / (float)count;

        float rMin = startT + seg * index;
        float rMax = startT + seg * (index + 1);

        return new Vector2(rMin, rMax);
    }

    private int PickIndexInWindow(
        ChunkPointKind kind,
        ObjectiveData obj,
        float rMin,
        float rMax,
        bool[] used,
        float minGlobalPosExclusive,
        bool requireMainOrder)
    {
        List<int> candidates = s_TempCandidateIndices;
        candidates.Clear();

        for (int i = 0; i < m_FlatPoints.Count; ++i)
        {
            if (used[i]) continue;

            FlatPoint fp = m_FlatPoints[i];

            if (requireMainOrder && fp.m_GlobalSplinePos <= minGlobalPosExclusive)
            {
                continue;
            }

            ChunkPointData p = fp.m_ChunkPointData;

            if (kind != ChunkPointKind.None && p.m_PointKind != kind)
            {
                continue;
            }

            if (!MatchObjectiveMask(p, obj))
            {
                continue;
            }

            float t = fp.m_GlobalSplinePos / m_PathLength;
            if (t < rMin || t > rMax)
            {
                continue;
            }

            candidates.Add(i);
        }

        if (candidates.Count == 0)
        {
            return -1;
        }

        int totalW = 0;
        for (int k = 0; k < candidates.Count; ++k)
        {
            int idx = candidates[k];
            int w = Mathf.Max(1, m_FlatPoints[idx].m_ChunkPointData.m_Weight);
            totalW += w;
        }

        int roll = LevelMissionManager.Instance.RandomRange(0, totalW);
        int acc = 0;

        for (int k = 0; k < candidates.Count; ++k)
        {
            int idx = candidates[k];
            int w = Mathf.Max(1, m_FlatPoints[idx].m_ChunkPointData.m_Weight);
            acc += w;
            if (roll < acc)
            {
                return idx;
            }
        }

        return candidates[0];
    }

    // Flags 正确匹配：点位mask 与 任务mask 必须有交集（任何一个为 None 表示不过滤）
    private static bool MatchObjectiveMask(ChunkPointData p, ObjectiveData obj)
    {
        if (obj == null) return true;

        ObjectiveType pointMask = p.m_ObjectiveMask;
        if (pointMask == ObjectiveType.None) return true;

        ObjectiveType objMask = obj.m_ObjectiveType;
        if (objMask == ObjectiveType.None) return true;

        return (pointMask & objMask) != 0;
    }

    // 加权抽取工具（强类型）
    //-----------------------------------
    public static ObjectiveData PickRandomWeighted(List<ObjectiveData> list)
    {
        if (list == null || list.Count == 0) return null;

        int totalW = 0;
        for (int i = 0; i < list.Count; ++i)
        {
            ObjectiveData od = list[i];
            if (od == null) continue;
            totalW += Mathf.Max(1, od.m_Weight);
        }

        if (totalW <= 0) return null;

        int roll = LevelMissionManager.Instance.RandomRange(0, totalW);
        int acc = 0;

        for (int i = 0; i < list.Count; ++i)
        {
            ObjectiveData od = list[i];
            if (od == null) continue;

            int w = Mathf.Max(1, od.m_Weight);
            acc += w;

            if (roll < acc)
            {
                return od;
            }
        }

        // 兜底：返回第一个非空
        for (int i = 0; i < list.Count; ++i)
        {
            if (list[i] != null) return list[i];
        }
        return null;
    }
    //-----------------------------------
    // 在 m_FlatPoints 中找：属于 owner 且 pointId 匹配的点
    //-----------------------------------
    private int FindFlatPointIndex(ChunkPlanerResultData owner, string pointId)
    {
        if (owner == null) return -1;
        if (string.IsNullOrEmpty(pointId)) return -1;

        for (int i = 0; i < m_FlatPoints.Count; ++i)
        {
            FlatPoint fp = m_FlatPoints[i];
            if (fp.m_ChunkPlanerResultData != owner) continue;
            if (fp.m_ChunkPointData.m_Id == pointId) return i;
        }

        return -1;
    }
}
