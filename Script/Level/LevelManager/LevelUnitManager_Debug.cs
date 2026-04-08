using System;
using System.Collections.Generic;
using UnityEngine;
public partial class LevelUnitManager
{
    //-----------------------------------
    // 调试与工具
    //-----------------------------------
    public int UnitCoreInDictionaries(UnitCore unit)
    {
        int cnt = 0;

        foreach (KeyValuePair<Vector2Int, HashSet<UnitCore>> pair in m_Grid)
        {
            if (pair.Value != null && pair.Value.Contains(unit)) cnt++;
        }
        foreach (KeyValuePair<GameConstants.Side, HashSet<UnitCore>> pair in m_UnitsBySide)
        {
            if (pair.Value != null && pair.Value.Contains(unit)) cnt++;
        }
        return cnt;
    }

    public void DebugCheck()
    {
        int gridCount = 0;
        foreach (KeyValuePair<Vector2Int, HashSet<UnitCore>> pair in m_Grid)
        {
            if (pair.Value != null) gridCount += pair.Value.Count;
        }
        Debug.Log("Grid total: " + gridCount);

        foreach (KeyValuePair<GameConstants.Side, HashSet<UnitCore>> pair in m_UnitsBySide)
        {
            int sideCount = 0;
            if (pair.Value != null) sideCount += pair.Value.Count;
            Debug.Log("Side " + pair.Key + ": " + sideCount);
        }

        bool hasNullInGrid = false;
        foreach (KeyValuePair<Vector2Int, HashSet<UnitCore>> pair in m_Grid)
        {
            if (pair.Value == null) continue;
            foreach (UnitCore u in pair.Value)
            {
                if (u == null)
                {
                    Debug.LogWarning("Null UnitCore in Grid at " + pair.Key);
                    hasNullInGrid = true;
                }
            }
        }

        bool hasNullInSide = false;
        foreach (KeyValuePair<GameConstants.Side, HashSet<UnitCore>> pair in m_UnitsBySide)
        {
            if (pair.Value == null) continue;
            foreach (UnitCore u in pair.Value)
            {
                if (u == null)
                {
                    Debug.LogWarning("Null UnitCore in Side: " + pair.Key);
                    hasNullInSide = true;
                }
            }
        }

        if (hasNullInGrid || hasNullInSide)
        {
            Debug.Log("Null UnitCore instances were found in dictionaries.");
        }
    }

}
