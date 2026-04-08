using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CreateAssetMenu(fileName = "GlobalChunkDatabase", menuName = "ScriptableObjects/Global/GlobalChunkDatabase")]
public class GlobalChunkDatabase : ScriptableObject
{
    [Header("所有可用图块清单")]
    public List<ChunkAssetInfo> chunks = new List<ChunkAssetInfo>();

    public ChunkAssetInfo GetByKey(string key)
    {
        return chunks.Find(c => string.Equals(c.m_Key, key, StringComparison.Ordinal));
    }

    //---------------------------------------------------
    // 基于“入口方向”筛选：块必须存在“入口”。
    //---------------------------------------------------
    public List<ChunkAssetInfo> GetCandidatesByEnterance(CardinalDir enterDir)
    {
        return chunks.FindAll(c => c.GetEntranceDir() == enterDir);
    }

    //---------------------------------------------------
    // 基于“出口方向”筛选：块必须存在“出口”。
    //---------------------------------------------------
    public List<ChunkAssetInfo> GetCandidatesByExit(CardinalDir exitDir)
    {
        return chunks.FindAll(c => c.GetExitDir() == exitDir);
    }

    //-----------------------------------
    // 选块工具（来自你的既有接口）：
    // A. 同时满足“指定入口方向 + 指定出口方向”
    //-----------------------------------
    public bool TryPickChunkByRequiredEnterAndExit(CardinalDir requiredEnterDir,
                                                   CardinalDir requiredExitDir,
                                                   out ChunkAssetInfo picked)
    {
        picked = null;
        List<ChunkAssetInfo> pool = chunks.FindAll(
            c => c != null
              && c.GetEntranceDir() == requiredEnterDir
              && c.GetExitDir() == requiredExitDir
        );
        if (pool == null || pool.Count == 0) return false;
        int idx = LevelMissionManager.Instance.RandomRange(0, pool.Count);
        picked = pool[idx];
        return true;
    }

    //-----------------------------------
    // B. 仅满足“指定出口方向”
    //-----------------------------------
    public bool TryPickPreviousByRequiredExit(CardinalDir requiredExitDir, out ChunkAssetInfo picked)
    {
        picked = null;
        List<ChunkAssetInfo> pool = chunks.FindAll(
            c => c != null && c.GetExitDir() == requiredExitDir
        );
        if (pool == null || pool.Count == 0) return false;
        int idx = LevelMissionManager.Instance.RandomRange(0, pool.Count);
        picked = pool[idx];
        return true;
    }

    //-----------------------------------
    // C. 仅满足“指定入口方向”
    //-----------------------------------
    public bool TryPickNextByNeededEntrance(CardinalDir neededEntranceDir, out ChunkAssetInfo picked)
    {
        picked = null;
        List<ChunkAssetInfo> pool = chunks.FindAll(
            c => c != null && c.GetEntranceDir() == neededEntranceDir
        );
        if (pool == null || pool.Count == 0) return false;
        int idx = LevelMissionManager.Instance.RandomRange(0, pool.Count);
        picked = pool[idx];
        return true;
    }

    public bool TryPickRandomEntrance(out ChunkAssetInfo picked)
    {
        picked = null;
        int idx = LevelMissionManager.Instance.RandomRange(0, chunks.Count);
        picked = chunks[idx];
        return true;
    }

    public static CardinalDir Opposite(CardinalDir d)
    {
        if (d == CardinalDir.North) return CardinalDir.South;
        if (d == CardinalDir.South) return CardinalDir.North;
        if (d == CardinalDir.East) return CardinalDir.West;
        return CardinalDir.East;
    }

    //-----------------------------------
    // 是否存在满足条件的候选点
    //-----------------------------------
    private static bool HasCandidatePoint(ChunkAssetInfo chunk, ChunkPointKind kind, ObjectiveType requiredMask)
    {
        if (chunk.m_PointCandidates == null) return false;

        for (int i = 0; i < chunk.m_PointCandidates.Count; ++i)
        {
            ChunkPointData p = chunk.m_PointCandidates[i];
            if (p.m_PointKind != kind) continue;
            if ((p.m_ObjectiveMask & requiredMask) != 0) return true;
        }

        return false;
    }

    //-----------------------------------
    // 同时满足：入口/出口(可选) + 点位(可选)
    //-----------------------------------
    public bool TryPickChunkByConstraints(
        bool requireEnter, CardinalDir requiredEnterDir,
        bool requireExit, CardinalDir requiredExitDir,
        ChunkPointKind requiredPointKind,
        ObjectiveType requiredObjectiveMask,
        out ChunkAssetInfo picked)
    {
        picked = null;

        List<ChunkAssetInfo> pool = new List<ChunkAssetInfo>(64);

        for (int i = 0; i < chunks.Count; ++i)
        {
            ChunkAssetInfo c = chunks[i];
            if (c == null) continue;

            if (requireEnter && c.GetEntranceDir() != requiredEnterDir) continue;
            if (requireExit && c.GetExitDir() != requiredExitDir) continue;
            if (!HasCandidatePoint(c, requiredPointKind, requiredObjectiveMask)) continue;

            pool.Add(c);
        }

        if (pool.Count == 0) return false;

        int idx = LevelMissionManager.Instance.RandomRange(0, pool.Count);
        picked = pool[idx];
        return true;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (chunks == null) return;

        foreach (ChunkAssetInfo info in chunks)
        {
            if (info == null) continue;

            info.SyncScenePathFromAsset();
            info.AutoFillKeyFromScenePathIfEmpty();
        }

        EditorUtility.SetDirty(this);
    }
#endif
}