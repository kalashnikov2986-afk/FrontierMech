using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// DataAssetSpawnRegion
//-----------------------------------
[CreateAssetMenu(fileName = "DataAssetSpawnRegion_", menuName = "ScriptableObjects/SpawnRegion/DataAssetSpawnRegion", order = 10)]
public class DataAssetSpawnRegion : GuidAssetBase
{
    [Serializable]
    public class LootBoxTemplateWeightEntry
    {
        [LootBoxTemplateKey]
        public string m_LootBoxTemplateGuid;

        [Range(0.0f, 100.0f)]
        public float m_Weight = 1.0f;
    }
    public List<LootBoxTemplateWeightEntry> m_LootBoxTemplates = new List<LootBoxTemplateWeightEntry>();
}
