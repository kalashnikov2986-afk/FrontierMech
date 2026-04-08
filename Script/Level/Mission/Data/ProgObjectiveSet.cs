using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "ScriptableObjects/Level/Mission/ProgObjectiveSet", fileName = "ProgObjectiveSet")]
public class ProgObjectiveSet : ScriptableObject
{
    [Header("可抽取的进程目标池")]
    public List<ObjectiveData> m_Objectives = new List<ObjectiveData>();

    public ObjectiveData PickRandomWeighted()
    {
        return MissionChunkPlanner.PickRandomWeighted(m_Objectives);
    }
    public int GetCount()
    {
        return m_Objectives.Count;
    }
}
