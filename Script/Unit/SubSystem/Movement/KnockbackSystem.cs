using System;
using UnityEngine;

//-----------------------------------
// KnockbackSystem
// - 敌方在被“冲击/钩锁/重装碰撞”后，被临时“吸附/拖拽”并在结束时抛出一段距离
// - 本系统负责：计时/移动叠加/持续伤害Tick/动画控制开关
//-----------------------------------
public class KnockbackSystem : UnitSystemBase
{
    //-----------------------------------
    // 状态
    //-----------------------------------
    private bool m_IsKnockback = false;
    private float m_KnockbackTimer = 0f;
    private float m_KnockbackMaxTime;

    //-----------------------------------
    // 运动
    //-----------------------------------
    private Vector3 m_KnockbackDir;   // 已归一化（世界系，XZ为主）
    private float m_KnockbackSpeed;

    //-----------------------------------
    // 伤害
    //-----------------------------------
    private float m_PerSecDamage = 0f;     // 被拖拽期间的持续伤害（每秒）
    private UnitCore m_DamageDealer;       // 伤害来源（用于归属/仇恨）
    private float m_CurTime = 0f;          // 伤害计时累计（帧间累加）
    private float m_CurTimeInterval = 0.2f;// 伤害Tick间隔（秒）

    //-----------------------------------
    // 初始化/反初始化
    //-----------------------------------
    protected override void OnInitialize()
    {
        m_IsKnockback = false;
        m_KnockbackTimer = 0f;
    }
    protected override void OnUninitialize()
    {
        // 无额外资源可释放
    }

    //-----------------------------------
    // 启用/禁用（被禁用时重置）
    //-----------------------------------
    protected override void OnUnitSystemEnable(bool bEnable)
    {
        base.OnUnitSystemEnable(bEnable);
        if (!bEnable)
        {
            m_IsKnockback = false;
            m_KnockbackTimer = 0f;
            m_CurTime = 0f;
        }
    }

    //-----------------------------------
    // 帧更新
    //-----------------------------------
    protected override void OnUnitSystemUpdate()
    {
        base.OnUnitSystemUpdate();
        if (!m_IsKnockback)
        {
            return;
        }

        // 1) 计时 & 结束判定
        m_KnockbackTimer += Time.deltaTime;
        if (m_KnockbackTimer >= m_KnockbackMaxTime)
        {
            EndKnockback();
            return;
        }

        // 2) 运动叠加（强制位移，不检查 CanMove）
        Vector3 knockStep = m_KnockbackDir * m_KnockbackSpeed * Time.deltaTime;
        m_UnitCore.GetAIMovementSystem().AddFrameAccumulatedMove(knockStep);

        // 3) 持续伤害 Tick（掉帧补偿：while 而非单次 if）
        m_CurTime += Time.deltaTime;
        if (m_PerSecDamage > 0f && m_CurTimeInterval > 0f)
        {
            while (m_CurTime >= m_CurTimeInterval)
            {
                ApplyTickDamage();
                m_CurTime -= m_CurTimeInterval;
            }
        }
    }

    //-----------------------------------
    // 外部：开始击退/吸附
    // - direction: 世界方向（将被归一化；若为零向量则拒绝）
    // - speed: 拖拽速度（米/秒）
    // - duration: 持续时间（秒）
    // - immediateDamage: 触发瞬间一次性伤害
    // - perSecDamage: 拖拽期间每秒伤害（分段结算）
    // - damageDealer: 伤害来源（归属）
    // - hitPt: 命中点（用于受击反馈/血液溅射等）
    //-----------------------------------
    public void StartKnockback(
        Vector3 direction,
        float speed,
        float duration,
        float immediateDamage,
        float perSecDamage,
        UnitCore damageDealer,
        Vector3 hitPt)
    {
        // 行为许可：不允许被击时直接忽略
        ActionAbilitySystem abilitySys = m_UnitCore.GetActionAbilitySystem();
        if (abilitySys != null && !abilitySys.IsAllowed((int)(ActionAbilitySystem.AbilityAction.BeDamage)))
        {
            return;
        }

        // 方向归一化 + 0向量保护（避免 NaN）
        if (direction.sqrMagnitude <= 1e-6f)
        {
            return;
        }
        m_KnockbackDir = direction.normalized;

        // 参数钳制（防御性，不改变总体设计）
        m_KnockbackSpeed = Mathf.Max(0f, speed);
        m_KnockbackMaxTime = Mathf.Max(0f, duration);
        m_PerSecDamage = Mathf.Max(0f, perSecDamage);
        m_DamageDealer = damageDealer;
        m_CurTime = 0f;

        // 关闭 Animator 位移与 LookAt（恢复在 EndKnockback）
        m_UnitCore.GetAIMovementSystem().EnableAnimatorApplyMove(false);
        m_UnitCore.GetAIMovementSystem().EnableLookAt(false);

        // 立即伤害（保持原逻辑：这里结算）
        if (immediateDamage > 0f)
        {
            ApplyImmediateDamage(immediateDamage, hitPt, m_KnockbackDir, m_DamageDealer);
        }

        // 状态置位
        m_IsKnockback = true;
        m_KnockbackTimer = 0f;
    }

    //-----------------------------------
    // 外部：主动终止（可选）
    //-----------------------------------
    public void CancelKnockback()
    {
        if (m_IsKnockback)
        {
            EndKnockback();
        }
    }

    //-----------------------------------
    // 内部：结束流程（恢复移动/朝向控制）
    //-----------------------------------
    private void EndKnockback()
    {
        m_IsKnockback = false;
        m_KnockbackTimer = 0f;
        m_CurTime = 0f;

        m_UnitCore.GetAIMovementSystem().EnableAnimatorApplyMove(true);
        m_UnitCore.GetAIMovementSystem().EnableLookAt(true);
    }

    //-----------------------------------
    // 内部：即时伤害（触发瞬间）
    //-----------------------------------
    private void ApplyImmediateDamage(float damage, Vector3 hitPt, Vector3 dir, UnitCore dealer)
    {
        // 战斗系统与默认受击点判空保护
        CombatSystem combat = m_UnitCore.GetCombatSystem();
        if (combat == null)
        {
            return;
        }
        DamageTarget target = combat.GetDefaultDamageTarget();
        if (target == null)
        {
            return;
        }

        DamageInfo dmg = new DamageInfo();
        dmg.m_DamageType = GameConstants.DamageType.Melee;
        dmg.m_DamageValue = damage;
        dmg.m_BreakRate = 1.0f;
        dmg.m_ShooterToTargetDirection = dir;
        dmg.m_Point = hitPt;
        dmg.m_DamageDealer = dealer;
        dmg.m_Weapon = null;
        dmg.m_DamageTarget = target;
        dmg.m_BulletDamageType = GameConstants.BulletDamageType.Melee;

        target.TakeDamage(dmg.m_DamageValue, dmg);
    }

    //-----------------------------------
    // 内部：持续伤害 Tick（按 m_CurTimeInterval 结算）
    //-----------------------------------
    private void ApplyTickDamage()
    {
        CombatSystem combat = m_UnitCore.GetCombatSystem();
        if (combat == null)
        {
            return;
        }
        DamageTarget target = combat.GetDefaultDamageTarget();
        if (target == null)
        {
            return;
        }

        DamageInfo dmg = new DamageInfo();
        dmg.m_DamageType = GameConstants.DamageType.Melee;
        dmg.m_DamageValue = m_PerSecDamage;
        dmg.m_BreakRate = 1.0f;
        dmg.m_ShooterToTargetDirection = m_KnockbackDir;
        dmg.m_Point = m_UnitCore.GetPosition(); // 若有命中点可替换
        dmg.m_DamageDealer = m_DamageDealer;
        dmg.m_Weapon = null;
        dmg.m_DamageTarget = target;
        dmg.m_BulletDamageType = GameConstants.BulletDamageType.Melee;

        target.TakeDamage(dmg.m_DamageValue, dmg);
    }

    //-----------------------------------
    // 查询：是否处于击退/吸附中
    //-----------------------------------
    public bool IsKnockbacking()
    {
        return m_IsKnockback;
    }
}
