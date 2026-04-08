using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "InstantRewardData_", menuName = "ScriptableObjects/InstantReward", order = 1)]
public class TeamDatInstantRewardData : ScriptableObject
{
    public int m_Credits;
    public int m_RareCredits;
    public string m_LootTableID;
}
