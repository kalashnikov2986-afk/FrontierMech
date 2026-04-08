using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "UnitStat_", menuName = "ScriptableObjects/Upgrade/Effects/UnitStat")]

public class UpgradeEffectUnitStat : UpgradeEffectBase
{
    //-----------------------------------
    // StatModRecord (Save Data)
    //-----------------------------------
    [Serializable]
    public class StatModRecord
    {
        public UpgradeUnitCategory m_Category;
        public GameConstants.PlayerUnitType m_UnitType;//备用

        public UpgradeStatType m_Stat;
        public UpgradeValueOp m_Op;

        public float m_Value;
        public bool m_ValueIsPercent;

        // Debug / audit
        public string m_SourceNodeGuid;
    }

    [Header("Stat")]
    public UpgradeStatType m_Stat;
    [Header("Category")]
    public UpgradeUnitCategory m_TargetCategory;
    public GameConstants.PlayerUnitType m_TargetType;
    [Header("Operation")]
    public UpgradeValueOp m_Op = UpgradeValueOp.Add;
    [Header("Value")]
    public float m_Value = 0f;
    [Tooltip("如果你希望把 m_Value 当成百分比（比如 +10%），可用这个标记由你在实现里解释。")]
    public bool m_ValueIsPercent = false;

    public override void ApplyEffect()
    {
        PlayerProfileRuntime profile = GlobalProfileManager.Instance.ActiveProfile;
        if (profile == null)
        {
            Debug.LogWarning("[UpgradeEffectUnitStat] ActiveProfile is null.");
            return;
        }

        StatModRecord r = new StatModRecord();
        r.m_Category = m_TargetCategory;
        r.m_UnitType = m_TargetType;
        r.m_Stat = m_Stat;
        r.m_Op = m_Op;
        r.m_Value = m_Value;
        r.m_ValueIsPercent = m_ValueIsPercent;

        // from context (set by UpgradableSystemModule)
        //r.m_SourceNodeGuid = UpgradeEffectContext.CurrentNodeGuid;

        profile.AddStatMod(r); // 推荐：走 profile 方法，方便做缓存
    }
}