using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "DataAssetUnit_", menuName = "ScriptableObjects/Unit/DataAssetUnit", order = 1)]
public class DataAssetUnit : GuidAssetBase
{
    [Header("单位种类")]
    public GameConstants.PlayerUnitType m_UnitType;
    [Header("图标")]
    public Sprite m_Icon;
    [Header("Prefab")]
    public GameObject m_ModelPrefab;
    [Header("基础属性")]
    public UnitBaseStats m_UnitBaseStats;
    [Header("AI属性")]
    public AIData m_AIData;
    [Header("技能表")]
    public SkillListData m_SkillListData;
    [Header("真实速度与动画速度转化率")]
    public float m_LocalAnimSpeedRate = 1.0f;
    [Header("旋转速度")]
    public float m_RotateSpeed;
    [Header("NavMeshAgent加速度")]
    public float m_Acceleration;
    [Header("NavMeshAgent停止距离")]
    public float m_StopDistance;
    [Header("是否原地转向")]
    public bool m_bUseSteeringInplace;
    [Header("曲线移动参数")]
    public bool m_bLookSpline = true;
    public bool m_bLockPitchRotation = true;
    [Header("运动方式")]
    public UnitMovementType m_MovementType = UnitMovementType.Biped;
    [Header("Locomotion类型")]
    public UnitLocomotionType m_LocomotionType = UnitLocomotionType.FullLoco;
    [Header("TurnLocomotion类型")]
    public UnitTurnLocomotionType m_TurnLocomotionType = UnitTurnLocomotionType.Loco;
    [Header("NavMeshAgent飞行单位高度")]
    public float m_NavOffset;
    [Header("NavMeshAgent飞行高度变化")]
    public float m_FlyFloatAmplitude = 0.5f; // height of sine wave
    [Header("NavMeshAgent飞行高度变化频率")]
    public float m_FlyFloatFrequency = 1.5f; // speed of sine wave
    [Header("被击表现累积值")]
    public float m_MaxHitValue;
    [Header("破防累积值")]
    public float m_MaxBreakHPRate = 0.95f;
    [Header("破防时间")]
    public float m_BreakDuration;
    [Header("威胁值")]
    public float m_ThreatLevel;
    //[Header("被击杀终极技能增长值")]
    //public float m_KillAddUltimateValue = 0.1f;
    //[Header("杀死后资源奖励")]
    //public int m_CombatResource;
    [Header("是否可以被瘫痪而不是死亡")]
    public bool m_bCanDowned;
    [Header("被击是否后退")]
    public bool m_bHitBack = true;
    [Header("能否移动/攻击类型")]
    public GameConstants.UnitTypeMask m_UnitTypeMask;
    [Header("掉落奖励")]
    [SerializeField]
    [RewardGroupKey]
    public string m_RewardGroupGuid;


    //public List<string> m_InstantRewardIDs = new List<string>();
    [Header("目标软选择")]
    public SoftTargetSelectionSystem.SoftSelectConfig m_SoftTargetSelection;
    [Header("被击效果")]
    public CombatSystem.HitReaction m_HitReaction;
    public float m_DashDistance = 10.0f;
    public float m_DashDuration = 0.3f;
    public bool IsUnitTypeMask(GameConstants.UnitTypeMask bitmask)
    {
        return (((int)m_UnitTypeMask & (int)bitmask) != 0);
    }
    [Header("图标显示位")]
    public GameConstants.UnitVisualMarkerMask m_VisualMakerMask;
    public bool IsVisualMarker(GameConstants.UnitVisualMarkerMask bitmask)
    {
        return (((int)m_VisualMakerMask & (int)bitmask) != 0);
    }
    public int GetIconIndex() { return (int)m_IconIndex;}
    public Color GetIconColor() { return m_ColorIcon; }
    public bool GetIconFollowWorldYaw() { return m_IconFollowWorldYaw; }
    public float GetIconScale() { return m_Scale; }
    [Header("图标索引")]
    public GameConstants.IconIndex m_IconIndex;
    [Header("图标是否旋转")]
    public bool m_IconFollowWorldYaw = false;
    [Header("图标颜色")]
    public Color m_ColorIcon = Color.white;
    [Header("图标大小")]
    public float m_Scale = 1.0f;
    public int m_MaxFocusCount = 5;


}

public class UnitDynamicData
{
    public GameConstants.Side m_Side;
    public ClampedValue m_CurHealth;
    public ClampedValue m_CurShield;
    public ClampedValue m_CurDash;
    public float m_CurBreakValue;
    public float m_CurBreakTime = 0;
    public float m_CurHitValue;
    private BasicSystem m_BasicSystem;
    public UnitDynamicData(BasicSystem basicSystem)
    {
        this.m_BasicSystem = basicSystem;
    }
    //-----------------------------------
    // Setup：生成/复活时用（Cur=Max）
    //-----------------------------------
    public void Setup(UnitBaseStats finalStats)
    {
        float hpMax = Mathf.Max(1.0f, finalStats.m_HealthMax.GetFinal());
        float shieldMax = Mathf.Max(0.0f, finalStats.m_ShieldMax.GetFinal());
        float dashMax = Mathf.Max(0.0f, finalStats.m_DashEnergyMax.GetFinal());

        m_CurHealth.Max = hpMax;
        m_CurHealth.Cur = hpMax;

        m_CurShield.Max = shieldMax;
        m_CurShield.Cur = shieldMax;

        m_CurDash.Max = dashMax;
        m_CurDash.Cur = dashMax;

        m_CurBreakValue = 0.0f;
        m_CurBreakTime = 0.0f;
        m_CurHitValue = 0.0f;
    }
    //-----------------------------------
    // Refresh：重算属性时用（保持当前比例，不回满）
    //-----------------------------------
    public void RefreshCapsKeepRatio(UnitBaseStats finalStats)
    {
        if (finalStats == null)
            return;

        float hpRatio = (m_CurHealth.Max > GameConstants.kEps) ? (m_CurHealth.Cur / m_CurHealth.Max) : 1.0f;
        float shieldRatio = (m_CurShield.Max > GameConstants.kEps) ? (m_CurShield.Cur / m_CurShield.Max) : 1.0f;
        float dashRatio = (m_CurDash.Max > GameConstants.kEps) ? (m_CurDash.Cur / m_CurDash.Max) : 1.0f;

        float newHpMax = Mathf.Max(1.0f, finalStats.m_HealthMax.GetFinal());
        float newShieldMax = Mathf.Max(0.0f, finalStats.m_ShieldMax.GetFinal());
        float newDashMax = Mathf.Max(0.0f, finalStats.m_DashEnergyMax.GetFinal());

        m_CurHealth.Max = newHpMax;
        m_CurHealth.Cur = Mathf.Clamp(hpRatio * newHpMax, 0.0f, newHpMax);

        m_CurShield.Max = newShieldMax;
        m_CurShield.Cur = Mathf.Clamp(shieldRatio * newShieldMax, 0.0f, newShieldMax);

        m_CurDash.Max = newDashMax;
        m_CurDash.Cur = Mathf.Clamp(dashRatio * newDashMax, 0.0f, newDashMax);
    }
}
public enum UnitMovementType
{
    Biped,
    Fly,
    Vehicle,
    Stationary,
    Spline,
}
public enum UnitLocomotionType
{
    FullLoco,
    PartialLoco,
    NonLoco,
    NoAnim
}
public enum UnitTurnLocomotionType
{
    Loco,
    Non,
}
//-----------------------------------
// UnitStatKey
//-----------------------------------
public enum UnitStatKey
{
    None = 0,

    // Offense
    WeaponDamage,
    WeaponFireInterval,          // 越小越快
    WeaponCooldownCapacity,      // 武器“冷却/过热容量”（越大越不易过热）
    WeaponCooldownRecoverRate,   // 冷却恢复速率（越大越快冷却）
    WeaponRange,

    SkillDamage,
    SkillCooldown,               // 越小越快

    UltimateDamage,
    UltimateCooldown,            // 越小越快

    CritChance,                  // 0~1
    RecoilFactor,                // 系数（约定：越小后坐力越低）

    // Defense
    HealthMax,
    ShieldMax,
    Defense,

    // Regen
    HealthRegenRate,
    HealthRegenCapRatio,         // 0~1
    HealthRegenDelay,
    ShieldRegenRate,
    ShieldRegenCapRatio,         // 0~1
    ShieldRegenDelay,

    // Mobility
    DashEnergyMax,
    MoveSpeed,
    HoverMoveSpeed,
    DashRecoveryRate,
}
//-----------------------------------
// StatOp & StatModifier
//-----------------------------------
public enum StatOp
{
    Add,        // x += v
    MulAdd,     // x *= (1 + v)
}

[Serializable]
public class StatModifier
{
    public UnitStatKey m_Key = UnitStatKey.None;
    public float m_Value = 0.0f;
    public StatOp m_Op = StatOp.Add;
}
[Serializable]
public class StatValue
{
    [Tooltip("基础值（面板值 / 自带基础值）。对武器这类“外部base”的属性，通常不参与 Evaluate（includeStatBase=false）。")]
    public float m_Base = 0.0f;

    [NonSerialized] private float m_AddSum = 0.0f;      // 叠加加法（在乘法之前）
    [NonSerialized] private float m_Mul = 1.0f;         // 叠加乘法（MulAdd: *= (1+v)）

    public StatValue() { }
    public StatValue(float baseValue) { m_Base = baseValue; }

    public void ResetRuntime()
    {
        m_AddSum = 0.0f;
        m_Mul = 1.0f;
    }
    public void Apply(float v, StatOp op)
    {
        switch (op)
        {
            case StatOp.Add:
                m_AddSum += v;
                break;
            case StatOp.MulAdd:
                m_Mul *= (1.0f + v);
                break;
        }
    }
    // 旧语义：用于“自带基础值”的属性（HPMax/MoveSpeed 等）
    public float GetFinal()
    {
        return (m_Base + m_AddSum) * m_Mul;
    }
    // 新语义：用于“外部 base”的属性（weapon.m_Damage / weapon.m_FiringInterval 等）
    // 目标公式：(externalBase + (includeStatBase?m_Base:0) + m_AddSum) * m_Mul
    public float Evaluate(float externalBase)
    {
        return (externalBase + m_Base + m_AddSum) * m_Mul;
    }
}
//-----------------------------------
// UnitBaseStats（新版）
// - 不在字段名里出现 Mul / Modifier
// - Mul 只存在于 StatOp（MulAdd）或结算结果
//-----------------------------------
[Serializable]
public class UnitBaseStats
{
    [Header("Offense")]
    public StatValue m_WeaponDamage = new StatValue(0);
    public StatValue m_WeaponFireInterval = new StatValue(0);        // 越小越快
    public StatValue m_WeaponCooldownCapacity = new StatValue(0);    // 过热/冷却容量
    public StatValue m_WeaponCooldownRecoverRate = new StatValue(0); // 冷却恢复速率
    public StatValue m_WeaponRange = new StatValue(0);

    public StatValue m_SkillDamage = new StatValue(0);
    public StatValue m_SkillCooldown = new StatValue(0);             // 越小越快

    public StatValue m_UltimateDamage = new StatValue(0);
    public StatValue m_UltimateCooldown = new StatValue(0);          // 越小越快

    public StatValue m_CritChance = new StatValue(1.0f);                // 0~1
    public StatValue m_RecoilFactor = new StatValue(1.0f);

    [Header("Defense")]
    public StatValue m_HealthMax = new StatValue(100.0f);
    public StatValue m_ShieldMax = new StatValue(100.0f);
    public StatValue m_Defense = new StatValue(0.0f);

    [Header("Regen")]
    public StatValue m_HealthRegenRate = new StatValue(0.0f);
    public StatValue m_HealthRegenCapRatio = new StatValue(1.0f);       // 0~1
    public StatValue m_HealthRegenDelay = new StatValue(4.5f);

    public StatValue m_ShieldRegenRate = new StatValue(5.0f);
    public StatValue m_ShieldRegenCapRatio = new StatValue(1.0f);       // 0~1
    public StatValue m_ShieldRegenDelay = new StatValue(5.0f);

    [Header("Mobility")]
    public StatValue m_DashEnergyMax = new StatValue(2.0f);
    public StatValue m_MoveSpeed = new StatValue(10.0f);
    public StatValue m_HoverMoveSpeed = new StatValue(20.0f);
    public StatValue m_DashRecoveryRate = new StatValue(5.0f);

    //-----------------------------------
    // Recalc helper
    //-----------------------------------
    public void ResetRuntimeAll()
    {
        m_WeaponDamage.ResetRuntime();
        m_WeaponFireInterval.ResetRuntime();
        m_WeaponCooldownCapacity.ResetRuntime();
        m_WeaponCooldownRecoverRate.ResetRuntime();
        m_WeaponRange.ResetRuntime();

        m_SkillDamage.ResetRuntime();
        m_SkillCooldown.ResetRuntime();

        m_UltimateDamage.ResetRuntime();
        m_UltimateCooldown.ResetRuntime();

        m_CritChance.ResetRuntime();
        m_RecoilFactor.ResetRuntime();

        m_HealthMax.ResetRuntime();
        m_ShieldMax.ResetRuntime();
        m_Defense.ResetRuntime();

        m_HealthRegenRate.ResetRuntime();
        m_HealthRegenCapRatio.ResetRuntime();
        m_HealthRegenDelay.ResetRuntime();

        m_ShieldRegenRate.ResetRuntime();
        m_ShieldRegenCapRatio.ResetRuntime();
        m_ShieldRegenDelay.ResetRuntime();

        m_DashEnergyMax.ResetRuntime();
        m_MoveSpeed.ResetRuntime();
        m_HoverMoveSpeed.ResetRuntime();
        m_DashRecoveryRate.ResetRuntime();
    }

    public UnitBaseStats Clone()
    {
        // 浅拷贝足够（StatValue 是引用类型，所以这里要手动 new）
        UnitBaseStats c = new UnitBaseStats();

        c.m_WeaponDamage.m_Base = m_WeaponDamage.m_Base;
        c.m_WeaponFireInterval.m_Base = m_WeaponFireInterval.m_Base;
        c.m_WeaponCooldownCapacity.m_Base = m_WeaponCooldownCapacity.m_Base;
        c.m_WeaponCooldownRecoverRate.m_Base = m_WeaponCooldownRecoverRate.m_Base;
        c.m_WeaponRange.m_Base = m_WeaponRange.m_Base;

        c.m_SkillDamage.m_Base = m_SkillDamage.m_Base;
        c.m_SkillCooldown.m_Base = m_SkillCooldown.m_Base;

        c.m_UltimateDamage.m_Base = m_UltimateDamage.m_Base;
        c.m_UltimateCooldown.m_Base = m_UltimateCooldown.m_Base;

        c.m_CritChance.m_Base = m_CritChance.m_Base;
        c.m_RecoilFactor.m_Base = m_RecoilFactor.m_Base;

        c.m_HealthMax.m_Base = m_HealthMax.m_Base;
        c.m_ShieldMax.m_Base = m_ShieldMax.m_Base;
        c.m_Defense.m_Base = m_Defense.m_Base;

        c.m_HealthRegenRate.m_Base = m_HealthRegenRate.m_Base;
        c.m_HealthRegenCapRatio.m_Base = m_HealthRegenCapRatio.m_Base;
        c.m_HealthRegenDelay.m_Base = m_HealthRegenDelay.m_Base;

        c.m_ShieldRegenRate.m_Base = m_ShieldRegenRate.m_Base;
        c.m_ShieldRegenCapRatio.m_Base = m_ShieldRegenCapRatio.m_Base;
        c.m_ShieldRegenDelay.m_Base = m_ShieldRegenDelay.m_Base;

        c.m_DashEnergyMax.m_Base = m_DashEnergyMax.m_Base;
        c.m_MoveSpeed.m_Base = m_MoveSpeed.m_Base;
        c.m_HoverMoveSpeed.m_Base = m_HoverMoveSpeed.m_Base;
        c.m_DashRecoveryRate.m_Base = m_DashRecoveryRate.m_Base;

        // runtime 全部默认为空
        c.ResetRuntimeAll();
        return c;
    }
}

//-----------------------------------
// UnitStatExtension（新版）
//-----------------------------------
public static class UnitStatExtension
{
    private const float kMinPositive = 0.0001f;

    public static void ApplyModifiers(this UnitBaseStats stats, List<StatModifier> modifiers)
    {
        if (stats == null)
            return;

        stats.ResetRuntimeAll();

        if (modifiers == null)
            return;

        for (int i = 0; i < modifiers.Count; i++)
        {
            stats.ApplyModifier(modifiers[i]);
        }

        // Clamp 一些关键值（避免负数/异常）
        ClampStats(stats);
    }

    public static void ApplyModifier(this UnitBaseStats stats, StatModifier mod)
    {
        if (stats == null || mod == null)
            return;

        switch (mod.m_Key)
        {
            case UnitStatKey.WeaponDamage: stats.m_WeaponDamage.Apply(mod.m_Value, mod.m_Op); break;
            case UnitStatKey.WeaponFireInterval: stats.m_WeaponFireInterval.Apply(mod.m_Value, mod.m_Op); break;
            case UnitStatKey.WeaponCooldownCapacity: stats.m_WeaponCooldownCapacity.Apply(mod.m_Value, mod.m_Op); break;
            case UnitStatKey.WeaponCooldownRecoverRate: stats.m_WeaponCooldownRecoverRate.Apply(mod.m_Value, mod.m_Op); break;
            case UnitStatKey.WeaponRange: stats.m_WeaponRange.Apply(mod.m_Value, mod.m_Op); break;

            case UnitStatKey.SkillDamage: stats.m_SkillDamage.Apply(mod.m_Value, mod.m_Op); break;
            case UnitStatKey.SkillCooldown: stats.m_SkillCooldown.Apply(mod.m_Value, mod.m_Op); break;

            case UnitStatKey.UltimateDamage: stats.m_UltimateDamage.Apply(mod.m_Value, mod.m_Op); break;
            case UnitStatKey.UltimateCooldown: stats.m_UltimateCooldown.Apply(mod.m_Value, mod.m_Op); break;

            case UnitStatKey.CritChance: stats.m_CritChance.Apply(mod.m_Value, mod.m_Op); break;
            case UnitStatKey.RecoilFactor: stats.m_RecoilFactor.Apply(mod.m_Value, mod.m_Op); break;

            case UnitStatKey.HealthMax: stats.m_HealthMax.Apply(mod.m_Value, mod.m_Op); break;
            case UnitStatKey.ShieldMax: stats.m_ShieldMax.Apply(mod.m_Value, mod.m_Op); break;
            case UnitStatKey.Defense: stats.m_Defense.Apply(mod.m_Value, mod.m_Op); break;

            case UnitStatKey.HealthRegenRate: stats.m_HealthRegenRate.Apply(mod.m_Value, mod.m_Op); break;
            case UnitStatKey.HealthRegenCapRatio: stats.m_HealthRegenCapRatio.Apply(mod.m_Value, mod.m_Op); break;
            case UnitStatKey.HealthRegenDelay: stats.m_HealthRegenDelay.Apply(mod.m_Value, mod.m_Op); break;

            case UnitStatKey.ShieldRegenRate: stats.m_ShieldRegenRate.Apply(mod.m_Value, mod.m_Op); break;
            case UnitStatKey.ShieldRegenCapRatio: stats.m_ShieldRegenCapRatio.Apply(mod.m_Value, mod.m_Op); break;
            case UnitStatKey.ShieldRegenDelay: stats.m_ShieldRegenDelay.Apply(mod.m_Value, mod.m_Op); break;

            case UnitStatKey.DashEnergyMax: stats.m_DashEnergyMax.Apply(mod.m_Value, mod.m_Op); break;
            case UnitStatKey.MoveSpeed: stats.m_MoveSpeed.Apply(mod.m_Value, mod.m_Op); break;
            case UnitStatKey.HoverMoveSpeed: stats.m_HoverMoveSpeed.Apply(mod.m_Value, mod.m_Op); break;
            case UnitStatKey.DashRecoveryRate: stats.m_DashRecoveryRate.Apply(mod.m_Value, mod.m_Op); break;
        }
    }

    private static void ClampStats(UnitBaseStats s)
    {
        // interval/cooldown：允许被 MulAdd/Override 拉小，但不能 <= 0
        float wf = s.m_WeaponFireInterval.GetFinal();
        if (wf < kMinPositive) s.m_WeaponFireInterval.Apply(kMinPositive - wf, StatOp.Add);

        float sc = s.m_SkillCooldown.GetFinal();
        if (sc < kMinPositive) s.m_SkillCooldown.Apply(kMinPositive - sc, StatOp.Add);

        float uc = s.m_UltimateCooldown.GetFinal();
        if (uc < kMinPositive) s.m_UltimateCooldown.Apply(kMinPositive - uc, StatOp.Add);

        // CritChance: 0~1
        float crit = s.m_CritChance.GetFinal();
        if (crit < 0.0f) s.m_CritChance.Apply(-crit, StatOp.Add);
        else if (crit > 1.0f) s.m_CritChance.Apply(1.0f - crit, StatOp.Add);

        // Max / Rate：不允许负数
        if (s.m_HealthMax.GetFinal() < 1.0f) s.m_HealthMax.Apply(1.0f - s.m_HealthMax.GetFinal(), StatOp.Add);
        if (s.m_ShieldMax.GetFinal() < 0.0f) s.m_ShieldMax.Apply(-s.m_ShieldMax.GetFinal(), StatOp.Add);
        if (s.m_Defense.GetFinal() < 0.0f) s.m_Defense.Apply(-s.m_Defense.GetFinal(), StatOp.Add);

        if (s.m_HealthRegenRate.GetFinal() < 0.0f) s.m_HealthRegenRate.Apply(-s.m_HealthRegenRate.GetFinal(), StatOp.Add);
        if (s.m_ShieldRegenRate.GetFinal() < 0.0f) s.m_ShieldRegenRate.Apply(-s.m_ShieldRegenRate.GetFinal(), StatOp.Add);

        // CapRatio: 0~1
        float hcap = s.m_HealthRegenCapRatio.GetFinal();
        if (hcap < 0.0f) s.m_HealthRegenCapRatio.Apply(-hcap, StatOp.Add);
        else if (hcap > 1.0f) s.m_HealthRegenCapRatio.Apply(1.0f - hcap, StatOp.Add);

        float scap = s.m_ShieldRegenCapRatio.GetFinal();
        if (scap < 0.0f) s.m_ShieldRegenCapRatio.Apply(-scap, StatOp.Add);
        else if (scap > 1.0f) s.m_ShieldRegenCapRatio.Apply(1.0f - scap, StatOp.Add);

        // Delay: 不允许负数
        if (s.m_HealthRegenDelay.GetFinal() < 0.0f) s.m_HealthRegenDelay.Apply(-s.m_HealthRegenDelay.GetFinal(), StatOp.Add);
        if (s.m_ShieldRegenDelay.GetFinal() < 0.0f) s.m_ShieldRegenDelay.Apply(-s.m_ShieldRegenDelay.GetFinal(), StatOp.Add);

        // Mobility：不允许负数
        if (s.m_DashEnergyMax.GetFinal() < 0.0f) s.m_DashEnergyMax.Apply(-s.m_DashEnergyMax.GetFinal(), StatOp.Add);
        if (s.m_MoveSpeed.GetFinal() < 0.0f) s.m_MoveSpeed.Apply(-s.m_MoveSpeed.GetFinal(), StatOp.Add);
        if (s.m_HoverMoveSpeed.GetFinal() < 0.0f) s.m_HoverMoveSpeed.Apply(-s.m_HoverMoveSpeed.GetFinal(), StatOp.Add);
        if (s.m_DashRecoveryRate.GetFinal() < 0.0f) s.m_DashRecoveryRate.Apply(-s.m_DashRecoveryRate.GetFinal(), StatOp.Add);

        // 冷却/过热相关：不允许负数
        if (s.m_WeaponCooldownCapacity.GetFinal() < 0.0f) s.m_WeaponCooldownCapacity.Apply(-s.m_WeaponCooldownCapacity.GetFinal(), StatOp.Add);
        if (s.m_WeaponCooldownRecoverRate.GetFinal() < 0.0f) s.m_WeaponCooldownRecoverRate.Apply(-s.m_WeaponCooldownRecoverRate.GetFinal(), StatOp.Add);

        // RecoilFactor：不允许 <= 0（否则可能出现反向/异常）
        if (s.m_RecoilFactor.GetFinal() < kMinPositive) s.m_RecoilFactor.Apply(kMinPositive - s.m_RecoilFactor.GetFinal(), StatOp.Add);

        // Damage / Range：不允许 <= 0（按你的玩法倍率来理解）
        if (s.m_WeaponDamage.GetFinal() < kMinPositive) s.m_WeaponDamage.Apply(kMinPositive - s.m_WeaponDamage.GetFinal(), StatOp.Add);
        if (s.m_SkillDamage.GetFinal() < kMinPositive) s.m_SkillDamage.Apply(kMinPositive - s.m_SkillDamage.GetFinal(), StatOp.Add);
        if (s.m_UltimateDamage.GetFinal() < kMinPositive) s.m_UltimateDamage.Apply(kMinPositive - s.m_UltimateDamage.GetFinal(), StatOp.Add);
        if (s.m_WeaponRange.GetFinal() < kMinPositive) s.m_WeaponRange.Apply(kMinPositive - s.m_WeaponRange.GetFinal(), StatOp.Add);
    }
}