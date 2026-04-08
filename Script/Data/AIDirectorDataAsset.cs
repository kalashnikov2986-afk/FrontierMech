using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "AIDirectorDataAsset", menuName = "ScriptableObjects/Global/AIDirectorDataAsset")]
public class AIDirectorDataAsset : ScriptableObject
{
    public List<string> m_WaveTeamDataIDList;
    public List<string> m_WaveScheduleIDList;         //波次预设，序号越高越密集
    public List<EliteCardCombination> m_EliteCardCombinations;
}
[Serializable]
public class EliteCardCombination
{
    public List<string> m_List;
}