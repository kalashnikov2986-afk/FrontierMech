using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------------------
// BasicSystem
// - 单位基础系统：速度系统/数值属性系统/状态系统
//-----------------------------------------------
public class BasicSystem : UnitSystemBase
{
    // 速度系统
    protected Vector3 m_UnitVelocity = Vector3.zero;
    protected Vector3 m_UnitPos = Vector3.zero;
    protected Vector3 m_LastUnitPos = Vector3.zero;
    protected Vector3 m_FixedVelocity = Vector3.zero;
    protected Vector3 m_FixedLastUnitPos = Vector3.zero;

    // 数值属性系统
    protected UnitBaseStats m_FinalStatsValue;
    protected UnitDynamicData m_UnitDynamicData;

    // 用于汇总 Loot/Buff modifiers（避免频繁 GC）
    private List<StatModifier> m_TempModifiers = new List<StatModifier>(64);

    // 防递归保护（避免结算过程中触发事件再次结算）
    private bool m_IsRecalculating = false;

    // 状态系统
    private Dictionary<GameConstants.UnitStatus, UnitStatusBase> m_StatusMap = new Dictionary<GameConstants.UnitStatus, UnitStatusBase>();
    private UnitStatusBase m_CurrentStatus;
    private UnitStatusHealthy m_UnitStatusHealthy;
    private UnitStatusDowned m_UnitStatusDowned;
    private UnitStatusDead m_UnitStatusDead;
    private UnitStatusBreak m_UnitStatusBreak;

    // 单位代理，比如列车的炮塔没有完整的功能系统，敌人的攻击目标需要代理到列车本体
    private UnitCore m_ProxyUnitCore;

    //---------------------------------------------
    // 生命周期
    //---------------------------------------------
    protected override void OnInitialize()
    {
        // 状态系统
        ChangeStatus(GameConstants.UnitStatus.Healthy, true);

        // 速度系统
        m_UnitVelocity = Vector3.zero;
        m_LastUnitPos = m_UnitPos = m_UnitCore.transform.position;
        m_FixedVelocity = Vector3.zero;
        m_FixedLastUnitPos = m_UnitPos;

        // 数值属性系统
        RecalculateStats();
        m_UnitDynamicData.Setup(m_FinalStatsValue);
    }

    protected override void OnUninitialize()
    {
    }

    protected override void OnUnitSystemAwake()
    {
        // 数值属性系统
        m_UnitDynamicData = new UnitDynamicData(this);

        // 速度系统
        m_UnitVelocity = Vector3.zero;
        m_LastUnitPos = m_UnitPos = m_UnitCore.transform.position;

        // 状态系统
        m_UnitStatusHealthy = new UnitStatusHealthy(this);
        m_UnitStatusDowned = new UnitStatusDowned(this);
        m_UnitStatusDead = new UnitStatusDead(this);
        m_UnitStatusBreak = new UnitStatusBreak(this);

        m_StatusMap[GameConstants.UnitStatus.Healthy] = m_UnitStatusHealthy;
        m_StatusMap[GameConstants.UnitStatus.Downed] = m_UnitStatusDowned;
        m_StatusMap[GameConstants.UnitStatus.Dead] = m_UnitStatusDead;
        m_StatusMap[GameConstants.UnitStatus.Break] = m_UnitStatusBreak;

        // 监听 BuffEvent：Start/End 时 KeepRatio 重算
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.BuffEvent, OnBuffEvent);
    }

    protected override void OnUnitSystemDestroy()
    {
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.BuffEvent, OnBuffEvent);
        base.OnUnitSystemDestroy();
    }

    protected override void OnUnitSystemUpdate()
    {
        m_UnitPos = m_UnitCore.transform.position;
        m_UnitVelocity = (m_UnitPos - m_LastUnitPos) / Time.deltaTime;
        m_LastUnitPos = m_UnitPos;

        // 状态内更新
        if (m_CurrentStatus != null)
        {
            m_CurrentStatus.OnUpdate(Time.deltaTime);
        }
    }

    protected override void OnUnitSystemFixedUpdate()
    {
        Vector3 pos = m_UnitCore.transform.position;
        m_FixedVelocity = (pos - m_FixedLastUnitPos) / Time.fixedDeltaTime;
        m_FixedLastUnitPos = pos;
    }

    //---------------------------------------------
    // BuffEvent：只在 Start/End 重算（Apply tick 不重算）
    //---------------------------------------------
    private void OnBuffEvent(CustomEventData eventData)
    {
        BuffEvent evt = (BuffEvent)eventData;
        if (evt == null)
            return;

        if (evt.m_OpType == BuffEvent.BuffOpType.Start ||
            evt.m_OpType == BuffEvent.BuffOpType.End)
        {
            // BUFF开始/结束：保持当前比例，不回满
            RecalculateStats();
        }
    }

    //---------------------------------------------
    // 状态系统
    //---------------------------------------------
    public void ChangeStatus(GameConstants.UnitStatus newStatus)
    {
        ChangeStatus(newStatus, false);
    }

    // 内部：可选择是否“静默进入”（不重复触发相同状态的 Enter）
    private void ChangeStatus(GameConstants.UnitStatus newStatus, bool forceReenter)
    {
        if (!forceReenter && m_CurrentStatus != null && m_CurrentStatus.GetStatus() == newStatus)
        {
            return;
        }

        // 退出旧状态
        if (m_CurrentStatus != null)
        {
            m_CurrentStatus.OnExit();
        }

        UnitStatusBase next;
        if (m_StatusMap.TryGetValue(newStatus, out next))
        {
            m_CurrentStatus = next;
            m_CurrentStatus.OnEnter();
        }
        else
        {
            m_CurrentStatus = null; // 未注册的状态：保持为空，避免空引用
        }
    }

    public UnitStatusBase GetCurrentStatus() { return m_CurrentStatus; }
    public bool IsDead() { return m_CurrentStatus.GetStatus() == GameConstants.UnitStatus.Dead; }
    public bool IsDowned() { return m_CurrentStatus.GetStatus() == GameConstants.UnitStatus.Downed; }

    public void CheckDead(UnitCore dealer)
    {
        if (GetDynamicData().m_CurHealth.Cur <= 0.0f)
        {
            m_UnitStatusDead.m_bDisappear = false;
            m_UnitStatusDead.m_bPlayFeedback = true;

            if (m_UnitCore.GetUnitData().m_bCanDowned)
                ChangeStatus(GameConstants.UnitStatus.Downed);
            else
                ChangeStatus(GameConstants.UnitStatus.Dead);
        }
    }

    public void Dead(bool bPlayFeedback, bool bIgnoreDowned)
    {
        m_UnitCore.GetCombatSystem().AddHP(float.NegativeInfinity, true);
        m_UnitCore.GetCombatSystem().AddShield(float.NegativeInfinity, true);
        //GetDynamicData().m_CurHealth.Cur = 0.0f;
        m_UnitStatusDead.m_bDisappear = false;
        m_UnitStatusDead.m_bPlayFeedback = bPlayFeedback;

        if (m_UnitCore.GetUnitData().m_bCanDowned && !bIgnoreDowned)
            ChangeStatus(GameConstants.UnitStatus.Downed);
        else
            ChangeStatus(GameConstants.UnitStatus.Dead);
    }

    public void Revive()
    {
        if (GetCurrentStatus().GetStatus() == GameConstants.UnitStatus.Downed)
        {
            //m_UnitCore.GetCombatSystem().AddHP(float.PositiveInfinity, true);
            //m_UnitCore.GetCombatSystem().AddShield(float.PositiveInfinity, true);
            ChangeStatus(GameConstants.UnitStatus.Healthy);
        }
    }

    public void DestroyUnit()
    {
        m_UnitCore.Uninitialize();
        GenericObjectHandle handle = m_UnitCore.GetComponent<GenericObjectHandle>();
        if (handle != null)
        {
            GenericPoolingManager.Instance.RecycleItem(handle);
        }
        else
        {
            GameObject.Destroy(m_UnitCore.gameObject);
        }
    }

    //---------------------------------------------
    // 动态数据/属性计算
    //---------------------------------------------
    public UnitDynamicData GetDynamicData()
    {
        return m_UnitDynamicData;
    }

    public UnitBaseStats GetFinalStatsValue()
    {
        return m_FinalStatsValue;
    }

    // BUFF开始结束/换装
    public void RecalculateStats()
    {
        RecalculateStatsInternal();
    }

    // 内部统一结算入口
    private void RecalculateStatsInternal()
    {
        if (m_IsRecalculating)
            return;

        m_IsRecalculating = true;

        // 1) Clone BaseStats -> FinalStats
        UnitBaseStats baseStats = m_UnitCore.GetUnitData().m_UnitBaseStats;
        m_FinalStatsValue = (baseStats != null) ? baseStats.Clone() : new UnitBaseStats();

        // 2) 收集所有 modifiers（Loot + Buff）
        m_TempModifiers.Clear();

        LootBindSystem lootBindSystem = m_UnitCore.GetLootBindSystem();
        if (lootBindSystem != null)
        {
            lootBindSystem.CollectLootModifiers(m_TempModifiers);
        }

        BuffSystem buffSystem = m_UnitCore.GetBuffSystem();
        if (buffSystem != null)
        {
            buffSystem.CollectBuffModifiers(m_TempModifiers);
        }

        // 3) 一次 Apply（内部会 ResetRuntimeAll + Clamp）
        m_FinalStatsValue.ApplyModifiers(m_TempModifiers);

        // 4) 保持比例刷新上限（不回满）
        m_UnitDynamicData.RefreshCapsKeepRatio(m_FinalStatsValue);

        // 5) 需要的话：派发速度变更事件（给UI/动画）
        m_UnitCore.GetEventSystem().Dispatch(CustomEventData.EventType.SpeedChangeEvent, new SpeedChangeData());

        m_IsRecalculating = false;
    }

    //---------------------------------------------
    // 能力判断
    //---------------------------------------------
    public bool CanAttack()
    {
        return ((int)m_UnitCore.GetUnitData().m_UnitTypeMask & (int)GameConstants.UnitTypeMask.Attack) > 0
            && m_UnitCore.GetActionAbilitySystem().IsAllowed((int)(ActionAbilitySystem.AbilityAction.Fire | ActionAbilitySystem.AbilityAction.UseSkill));
    }

    public bool CanMove()
    {
        return ((int)m_UnitCore.GetUnitData().m_UnitTypeMask & (int)GameConstants.UnitTypeMask.Moveable) > 0
            && m_UnitCore.GetActionAbilitySystem().IsAllowed((int)(ActionAbilitySystem.AbilityAction.Move));
    }

    public bool CanInteract()
    {
        return ((int)m_UnitCore.GetUnitData().m_UnitTypeMask & (int)GameConstants.UnitTypeMask.Moveable) > 0
            && m_UnitCore.GetActionAbilitySystem().IsAllowed((int)(ActionAbilitySystem.AbilityAction.Move));
    }

    public bool CanBeTarget()
    {
        return ((int)m_UnitCore.GetUnitData().m_UnitTypeMask & (int)GameConstants.UnitTypeMask.CanBeTarget) > 0
            && m_UnitCore.GetActionAbilitySystem().IsAllowed((int)(ActionAbilitySystem.AbilityAction.BeTarget));
    }

    public bool CanBeDamage()
    {
        return ((int)m_UnitCore.GetUnitData().m_UnitTypeMask & (int)GameConstants.UnitTypeMask.CanBeDamage) > 0
            && m_UnitCore.GetActionAbilitySystem().IsAllowed((int)(ActionAbilitySystem.AbilityAction.BeDamage));
    }

    public bool IsFlyUnit()
    {
        return m_UnitCore.GetUnitData().m_MovementType == UnitMovementType.Fly;
    }

    public bool IsVehicle()
    {
        return m_UnitCore.GetUnitData().m_MovementType == UnitMovementType.Vehicle;
    }

    public bool IsBiped()
    {
        return m_UnitCore.GetUnitData().m_MovementType == UnitMovementType.Biped;
    }

    public float GetThreatLevel()
    {
        return m_UnitCore.GetUnitData().m_ThreatLevel;
    }

    public void Freeze(bool v)
    {
        if (v)
        {
            m_UnitCore.GetActionAbilitySystem().Apply((int)(ActionAbilitySystem.AbilityAction.Move |
                ActionAbilitySystem.AbilityAction.Turn |
                ActionAbilitySystem.AbilityAction.Fire |
                ActionAbilitySystem.AbilityAction.UseSkill),
                ActionAbilitySystem.AbilityOp.Block);
        }
        else
        {
            m_UnitCore.GetActionAbilitySystem().Apply((int)(ActionAbilitySystem.AbilityAction.Move |
                ActionAbilitySystem.AbilityAction.Turn |
                ActionAbilitySystem.AbilityAction.Fire |
                ActionAbilitySystem.AbilityAction.UseSkill),
                ActionAbilitySystem.AbilityOp.Unblock);
        }
    }

    public void SetInmortal(bool v)
    {
        if (v)
        {
            m_UnitCore.GetActionAbilitySystem().Apply((int)(ActionAbilitySystem.AbilityAction.BeDamage),
                ActionAbilitySystem.AbilityOp.Block);
        }
        else
        {
            m_UnitCore.GetActionAbilitySystem().Apply((int)(ActionAbilitySystem.AbilityAction.BeDamage),
                ActionAbilitySystem.AbilityOp.Unblock);
        }
    }

    //--------------------------------------------
    // 速度系统
    //--------------------------------------------
    public Vector3 GetVelocity() { return m_UnitVelocity; }
    public bool IsControlledByPlayer() { return LevelUnitManager.Instance.GetCurrentControl() == m_UnitCore; }
    public void Setup(GameConstants.Side side) { GetDynamicData().m_Side = side; }
    public GameConstants.Side GetSide() { return GetDynamicData().m_Side; }
    public UnitCore GetProxyUnitCore() { return m_ProxyUnitCore != null ? m_ProxyUnitCore : m_UnitCore; }
    public void SetProxyUnitCore(UnitCore proxy) { m_ProxyUnitCore = proxy; }

    //--------------------------------------------
    // 属性系统（按你最新需求：外部base参与 (base + AddSum) * Mul）
    // 依赖 StatValue.Evaluate(baseValue, includeStatBase)
    //--------------------------------------------

    // 统一取最终属性（兜底 BaseStats）
    private UnitBaseStats GetStatsReadOnly()
    {
        if (m_FinalStatsValue != null)
            return m_FinalStatsValue;

        UnitBaseStats baseStats = (m_UnitCore != null) ? m_UnitCore.GetUnitData().m_UnitBaseStats : null;
        return baseStats != null ? baseStats : new UnitBaseStats();
    }

    //-----------------------------------
    // Weapon stat selector (return StatValue)
    //-----------------------------------
    private StatValue GetDamageStatByType(GameConstants.CalculateWeaponType t, UnitBaseStats s)
    {
        switch (t)
        {
            case GameConstants.CalculateWeaponType.Skill:
                return s.m_SkillDamage;
            case GameConstants.CalculateWeaponType.Ultimate:
                return s.m_UltimateDamage;
            case GameConstants.CalculateWeaponType.Weapon:
            default:
                return s.m_WeaponDamage;
        }
    }

    // 间隔/冷却：越小越快
    private StatValue GetIntervalStatByType(GameConstants.CalculateWeaponType t, UnitBaseStats s)
    {
        switch (t)
        {
            case GameConstants.CalculateWeaponType.Skill:
                return s.m_SkillCooldown;
            case GameConstants.CalculateWeaponType.Ultimate:
                return s.m_UltimateCooldown;
            case GameConstants.CalculateWeaponType.Weapon:
            default:
                return s.m_WeaponFireInterval;
        }
    }

    private StatValue GetRangeStatByType(GameConstants.CalculateWeaponType t, UnitBaseStats s)
    {
        // 目前只有 WeaponRange，Skill/Ultimate 共用
        return s.m_WeaponRange;
    }

    //-----------------------------------
    // Weapon getters
    // 目标：final = (weaponBase + statAddSum) * statMul
    // => 用 StatValue.Evaluate(weaponBase, includeStatBase=false)
    //-----------------------------------
    public float GetWeaponDamage(CommonWeaponData weapon)
    {
        UnitBaseStats s = GetStatsReadOnly();
        StatValue stat = GetDamageStatByType(weapon.m_WeaponCalculateType, s);
        float finalValue = stat.Evaluate(weapon.m_Damage);
        return finalValue;
    }

    public float GetWeaponRange(CommonWeaponData weapon)
    {
        if (weapon == null) return 0.0f;

        UnitBaseStats s = GetStatsReadOnly();
        StatValue stat = GetRangeStatByType(weapon.m_WeaponCalculateType, s);
        float finalValue = stat.Evaluate(weapon.m_RangeMax);
        return finalValue;
    }

    public float GetWeaponFireInterval(CommonWeaponData weapon)
    {
        if (weapon == null) return GameConstants.kEps;
        UnitBaseStats s = GetStatsReadOnly();
        float baseInterval = Mathf.Max(GameConstants.kEps, weapon.m_FiringInterval);
        StatValue stat = GetIntervalStatByType(weapon.m_WeaponCalculateType, s);
        // 最终间隔（秒）：越小越快；必须 > 0
        float finalValue = stat.Evaluate(baseInterval);
        return Mathf.Max(GameConstants.kEps, finalValue);
    }

    public float GetRecoilFactor()
    {
        UnitBaseStats s = GetStatsReadOnly();
        return Mathf.Max(GameConstants.kEps, s.m_RecoilFactor.GetFinal());
    }

    //-----------------------------------
    // Overheat
    // 同样按：final = (weaponBase + statAddSum) * statMul
    //-----------------------------------
    public float GetHeatCapacity(CommonWeaponData weapon)
    {
        if (weapon == null) return 0.0f;
        if (weapon.m_OverheatMax <= 0.0f) return 0.0f; // <=0 禁用过热

        UnitBaseStats s = GetStatsReadOnly();

        float baseCap = Mathf.Max(0.0f, weapon.m_OverheatMax);
        float finalValue = s.m_WeaponCooldownCapacity.Evaluate(baseCap);

        return Mathf.Max(0.0f, finalValue);
    }

    public float GetOverheatCoolPerSec(CommonWeaponData weapon)
    {
        if (weapon == null) return 0.0f;

        UnitBaseStats s = GetStatsReadOnly();

        float baseCool = Mathf.Max(0.0f, weapon.m_OverheatCoolPerSec);
        float finalValue = s.m_WeaponCooldownRecoverRate.Evaluate(baseCool);

        return Mathf.Max(0.0f, finalValue);
    }

    //-----------------------------------
    // Defense / HP / Regen / Mobility
    // 这些属于“自带基础值”的属性：直接 GetFinal()
    //-----------------------------------
    public float GetDefense()
    {
        UnitBaseStats s = GetStatsReadOnly();
        return Mathf.Max(0.0f, s.m_Defense.GetFinal());
    }

    public float GetHealthMax()
    {
        UnitBaseStats s = GetStatsReadOnly();
        return Mathf.Max(1.0f, s.m_HealthMax.GetFinal());
    }

    public float GetShieldMax()
    {
        UnitBaseStats s = GetStatsReadOnly();
        return Mathf.Max(0.0f, s.m_ShieldMax.GetFinal());
    }

    // 回复（HP）
    public float GetHealthRegenRate()
    {
        UnitBaseStats s = GetStatsReadOnly();
        return Mathf.Max(0.0f, s.m_HealthRegenRate.GetFinal());
    }

    public float GetHealthRegenCapRatio()
    {
        UnitBaseStats s = GetStatsReadOnly();
        return Mathf.Clamp01(s.m_HealthRegenCapRatio.GetFinal());
    }

    public float GetHealthRegenDelay()
    {
        UnitBaseStats s = GetStatsReadOnly();
        return Mathf.Max(0.0f, s.m_HealthRegenDelay.GetFinal());
    }

    // 回复（Shield）
    public float GetShieldRegenRate()
    {
        UnitBaseStats s = GetStatsReadOnly();
        return Mathf.Max(0.0f, s.m_ShieldRegenRate.GetFinal());
    }

    public float GetShieldRegenCapRatio()
    {
        UnitBaseStats s = GetStatsReadOnly();
        return Mathf.Clamp01(s.m_ShieldRegenCapRatio.GetFinal());
    }

    public float GetShieldRegenDelay()
    {
        UnitBaseStats s = GetStatsReadOnly();
        return Mathf.Max(0.0f, s.m_ShieldRegenDelay.GetFinal());
    }

    // 机动
    public float GetMoveSpeed()
    {
        UnitBaseStats s = GetStatsReadOnly();
        return Mathf.Max(0.0f, s.m_MoveSpeed.GetFinal());
    }

    public float GetHoverMoveSpeed()
    {
        UnitBaseStats s = GetStatsReadOnly();
        return Mathf.Max(0.0f, s.m_HoverMoveSpeed.GetFinal());
    }

    public float GetDashEnergyMax()
    {
        UnitBaseStats s = GetStatsReadOnly();
        return Mathf.Max(0.0f, s.m_DashEnergyMax.GetFinal());
    }

    public float GetDashRecoveryRate()
    {
        UnitBaseStats s = GetStatsReadOnly();
        return Mathf.Max(0.0f, s.m_DashRecoveryRate.GetFinal());
    }
    public int GetMaxFocusCount()
    {
        return m_UnitCore.GetUnitData().m_MaxFocusCount;
    }

    public void SetTurretCanRotate(bool v)
    {
        m_UnitCore.GetAttachment().m_bTurret = v;
    }
}
