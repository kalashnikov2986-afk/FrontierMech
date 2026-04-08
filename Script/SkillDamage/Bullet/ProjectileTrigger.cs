using System;
using System.Collections.Generic;
using UnityEngine;

public class ProjectileTrigger : ProjectileBase
{
    //================ 配置 =================//
    [SerializeField] protected bool m_bBindTransform = false;
    [SerializeField] protected bool m_bFalloff = false;
    [SerializeField] protected bool m_bUseRaycast = false;

    // 帧率无关的 Tick 结算（<=0 表示不用 Tick，只靠 Enter/Stay 触发一次）
    //[SerializeField] private float m_TickInterval = 0f;
    [SerializeField] private bool m_ImmediateOnEnter = true; // 进入时是否立刻打一记（Tick 也会继续）

    //================ 运行期数据 =================//
    protected Transform m_OldParent;

    // 改为 Time.time 型冷却：DamageTarget -> 下次可受击时间
    private readonly Dictionary<DamageTarget, float> m_CooldownUntil = new Dictionary<DamageTarget, float>();

    // 维护当前重叠的目标集合，Tick 时遍历（帧率无关）
    private readonly HashSet<DamageTarget> m_Overlaps = new HashSet<DamageTarget>();
    private float m_TickTimer;

    //================ 生命周期 =================//
    protected override void Awake()
    {
        Debug.Assert(m_Collider != null);
        Debug.Assert(m_Collider.isTrigger == true);
        Debug.Assert(m_Collider.enabled == true);
    }

    public override void Initialize(ProjectileInitParam param)
    {
        base.Initialize(param);
        m_OldParent = null;
        m_CooldownUntil.Clear();
        m_Overlaps.Clear();

        if (m_bBindTransform && param.m_Muzzle != null)
        {
            m_OldParent = transform.parent;
            transform.SetParent(param.m_Muzzle);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }
        if (m_Params.m_DamageTimerInterval < 0)
            m_TickTimer = float.PositiveInfinity;
    }

    protected override void Update()
    {
        base.Update();

        // 按固定 Tick 结算（<=0 则不用）
        if (m_TickTimer >= 0f && m_Overlaps.Count > 0)
        {
            m_TickTimer -= Time.deltaTime;
            if (m_TickTimer <= 0f)
            {
                m_TickTimer = m_Params.m_DamageTimerInterval;

                // 为避免遍历时集合被改，先复制到临时表
                s_CopyBuf.Clear();
                foreach (var t in m_Overlaps) s_CopyBuf.Add(t);

                for (int i = 0; i < s_CopyBuf.Count; i++)
                {
                    var dt = s_CopyBuf[i];
                    if (dt != null) TryApplyDamage(dt);
                }
                s_CopyBuf.Clear();
            }
        }

        // 清理已失效目标（可选：此处不强制清，靠 OnTriggerExit 移除；
        // 若目标被销毁但没触发 Exit，仍保留在集合里但 TryApplyDamage 会安全早退）
    }

    public override void UnInitialize()
    {
        base.UnInitialize();

        if (m_DestroyFeedback != null)
        {
            FeedbackParam dparam = new FeedbackParam();
            dparam.m_Point = m_Params.m_Muzzle ? m_Params.m_Muzzle.position : transform.position;
            dparam.m_ShooterToTargetDirection = m_Params.m_Muzzle ? m_Params.m_Muzzle.forward : transform.forward;
            if (m_Params.m_Dealer != null && m_Params.m_Dealer.GetBasicSystem().IsControlledByPlayer())
                dparam.m_bIsPlayerControl = true;
            m_DestroyFeedback.PlayFeedback(dparam);
        }

        if (m_bBindTransform && m_OldParent) transform.SetParent(m_OldParent);
        m_Overlaps.Clear();
        m_CooldownUntil.Clear();
    }

    //================ 触发事件 =================//
    protected override void OnTriggerEnter(Collider other)
    {
        base.OnTriggerEnter(other);
        var dt = Utility.GetVailideDamageTargetFromGameObject(m_Side, other.gameObject);
        if (dt == null) return;

        m_Overlaps.Add(dt);

        // 进入即打：适合近战/火焰扫到就疼；Tick 仍会继续
        if (m_ImmediateOnEnter)
        {
            TryApplyDamage(dt);
        }
        else if (m_Params.m_DamageTimerInterval <= 0f && !m_ImmediateOnEnter)
        {
            // 没有 Tick 的情况下，如果不立刻打，就在 Enter/Stay 中执行一次
            TryApplyDamage(dt);
        }
    }

    protected void OnTriggerStay(Collider other)
    {
        var dt = Utility.GetVailideDamageTargetFromGameObject(m_Side, other.gameObject);
        if (dt == null) return;

        m_Overlaps.Add(dt);

        // 没有 Tick 时，用 Stay 触发（保证非立刻打也能在停留时打到）
        if (m_Params.m_DamageTimerInterval <= 0f && !m_ImmediateOnEnter)
        {
            TryApplyDamage(dt);
        }
    }

    protected void OnTriggerExit(Collider other)
    {
        var dt = Utility.GetVailideDamageTargetFromGameObject(m_Side, other.gameObject);
        if (dt == null) return;
        m_Overlaps.Remove(dt);
    }

    //================ 实际结算 =================//
    private void TryApplyDamage(DamageTarget dt)
    {
        if (IsDamageApplied())
            return;
        if (!Utility.CanDamage(m_Side, dt)) return;

        // 每目标冷却：Time.time 型
        if (m_CooldownUntil.TryGetValue(dt, out var until) && Time.time < until)
            return;

        // 计算方向/距离
        Vector3 toTarget = dt.transform.position - transform.position;
        float distance = toTarget.magnitude;
        Vector3 dir = distance > 1e-4f ? toTarget / distance : transform.forward;

        // 距离衰减（可选）
        float damage = m_Params.m_MaxDamageValue;
        if (m_bFalloff)
        {
            float range = Mathf.Max(0.0001f, m_Params.m_MaxShootingRange);
            float falloff = GameConstants.Instance.m_ShotgunFalloff.Evaluate(distance / range);
            damage *= falloff;
        }

        // 遮挡射线（指向目标方向，而非 transform.forward）
        if (m_bUseRaycast && distance > 1e-4f)
        {
            if (Physics.Raycast(transform.position, dir, distance, GameConstants.ObstacleLayerMask))
            {
                damage = 0f;
            }
        }

        if (damage <= 0.02f) return;

        // 玩家近战 HitStop（按你原逻辑）
        if (m_UnitCore.GetBasicSystem().IsControlledByPlayer() && m_Params.m_bHitStop)
        {
            LevelCombatLevelManager.Instance.m_LevelCombatEffect.HitStop(dt.GetUnitCore());
        }

        // 施加伤害 + Buff
        DamageUtility.RangedHit(dt, this, m_Params.m_Dealer, dt.transform.position, dir, damage);
        ApplyBuff(dt.GetUnitCore());

        // 设置下次可受击时间
        m_CooldownUntil[dt] = Time.time + Mathf.Max(0.01f, m_Params.m_DamageTimerInterval);
    }

    public override void ClearTargets()
    {
        m_Overlaps.Clear();
        m_CooldownUntil.Clear();
    }

    //================ 工具 =================//
    private static readonly List<DamageTarget> s_CopyBuf = new List<DamageTarget>(64);
}
