using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "UnitUnlock_", menuName = "ScriptableObjects/Upgrade/Effects/UnitUnlock")]

public class UpgradeEffectUnitUnlock : UpgradeEffectBase
{
    public enum UnitOp
    {
        Locked,
        Unlocked
    }
    //-----------------------------------
    // StatModRecord (Save Data)
    //-----------------------------------
    [Serializable]
    public class UnitUnlockRecord
    {
        public GameConstants.PlayerUnitType m_UnitType;
        public UnitOp m_Op;
    }

    public UnitOp m_Op;
    public GameConstants.PlayerUnitType m_TargetType;
    
    public override void ApplyEffect()
    {
        PlayerProfileRuntime profile = GlobalProfileManager.Instance.ActiveProfile;
        if (profile == null)
        {
            Debug.LogWarning("[UpgradeEffectUnitStat] ActiveProfile is null.");
            return;
        }

        UnitUnlockRecord r = new UnitUnlockRecord();
        r.m_UnitType = m_TargetType;
        r.m_Op = m_Op;
        profile.AddUnitUnlockRecord(r); // 推荐：走 profile 方法，方便做缓存
    }
}