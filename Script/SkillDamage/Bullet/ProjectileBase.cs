using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class ProjectileInitParam
{
    //① 基础信息
    //public string m_ResName;
    public UnitCore m_Dealer;
    public GameConstants.Side m_Side;

    // ② 初始物理信息
    public Vector3 m_InitialDirection;      //初始速度方向（单位向量）
    public float m_InitialSpeed;            //初始速度大小
    public float m_Accelerate;              //加速度 可以为负数减速
    public float m_MaxSpeed;                //最大速度限制, 0 = 不限速
    public float m_Gravity = -9.8f;         //重力加速度,0= 无重力关闭重力

    // ③ 初始速度继承
    public bool m_bInheritVec = true;
    public Vector3 m_InitialVelocity;       //初始速度

    // ④ 生命周期与转向
    public float m_MaxLifeTime = 10f;
    public float m_TurnSpeed = 20f;
    public float m_Accuracy;

    // ⑤ 伤害与范围
    public float m_MaxDamageValue;
    public float m_DamageRadius;
    public float m_MaxShootingRange;
    public float m_DamageTimerInterval = Mathf.Infinity;
    public float m_RandomRotateSpeed;
    public bool m_bHitStop = false;

    // ⑥ 附属引用
    public Transform m_Muzzle;
    public WeaponBodyPartBase m_Weapon;
    public GameConstants.BulletDamageType m_BulletDamageType = GameConstants.BulletDamageType.Bullet;
    public List<UnitCore> m_TargetUnits = new List<UnitCore>();

    public DataAssetBuff m_BuffData_Skill;
}

//-----------------------------------
// ProjectileBase
// - 抛射物抽象基类（实体系）
// - 职责：初始化运动参数、通用寿命与计时、通用爆炸/直击/陷阱触发、友伤过滤、对象回收
// - 触发模式：BulletTriggerMode（Collide/Timer/Trap/HitToTrigger）
//-----------------------------------
[RequireComponent(typeof(GenericObjectHandle))]
public abstract class ProjectileBase : MonoBehaviour
{
    [Flags]
    public enum BulletTriggerMode
    {
        OnCollision = 1,        // 碰撞时触发（环境/单位/弹体）
        OnLifetimeEnd = 1 << 1,   // 寿命结束触发
        OnProximityEnter = 1 << 2,   // 进入触发区（陷阱/近战触发器）
        OnHitConfirmed = 1 << 3,   // 命中判定成立后转触发态
        OnSpawn = 1 << 4,   // 生成即触发（瞬发/射线/爆炸等）
    }
    [SerializeField] public ProjectileInitParam m_Params;
    public bool m_bKeepRotation = false;
    protected GameConstants.Side m_Side;

    // 通用反馈（创建/命中/销毁/陷阱）
    [SerializeField] protected FeedbackPlayer m_CreateFeedback;
    [SerializeField] protected FeedbackPlayer m_HitFeedback;
    [SerializeField] protected FeedbackPlayer m_DestroyFeedback;
    [SerializeField] protected FeedbackPlayer m_OnTrapFeedback;
    
    // 爆炸半径伤害衰减曲线（x:距离归一化, y:伤害系数）
    public AnimationCurve m_DamageRadiusCurve = AnimationCurve.Linear(0, 1, 1, 1);
    [SerializeField]
    protected GenericObjectHandle m_Handle;
    // 生命周期/物理组件
    protected float m_CurLifeTimer;
    
    [SerializeField] protected Collider m_Collider;

    // 可选：命中时附加 Buff
    [SerializeField] protected DataAssetBuff m_BuffData_Projectile;

    [Header("引爆触发类型")]
    [SerializeField] protected BulletTriggerMode m_BulletWorkType = BulletTriggerMode.OnCollision;
    [Header("应用伤害后隐藏渲染")]
    public List<Renderer> m_ApplyRenderHides = new List<Renderer>();
    [Header("引爆后延迟")]
    [SerializeField] protected float m_TrapWaitTime = 2.0f;
    //[SerializeField] protected float m_PostDamageRecycleTime = 0;
    //protected float m_CurPostDamageRecycleTimer = 0;
    protected float m_CurTrapTimer = 0;

    protected bool m_bTrapTrigger;
    private bool m_bRecylced = false;
    protected bool m_bDamageApplied = false;//已经作用过伤害

    protected Vector3 m_PreviousPosition;
    protected Vector3 m_CurrentVelocity;

    protected virtual void Awake()
    {
        m_PreviousPosition = transform.position;
        //base.Awake(); 
        //m_Capability = 0;
        //m_MinimapVisibility = MiniMapVisibility.None;
        //m_HUDVisibility = HUDVisibility.None;
    }
    //public override int GetUsageID()
    //{
    //    return (int)GameConstants.EntityGameUsage.Projectile;
    //}
    //-----------------------------------
    // Initialize
    // - 设定阵营/层级/发射初速（可继承武器或载体速度）
    // - 洁净刚体角速度，应用随机自旋（可选）
    //-----------------------------------
    public virtual void Initialize(ProjectileInitParam param)
    {
        m_bRecylced = false;
        m_bTrapTrigger = false;
        m_Params = param;
        m_CurLifeTimer = 0;
        //m_CurPostDamageRecycleTimer = 0;
        m_CurTrapTimer = 0;
        m_bDamageApplied = false;
        gameObject.layer = GameConstants.GetBulletLayerByUnitSide(param.m_Side);
        SetUnitCore(param.m_Dealer);
        m_Side = GameConstants.Side.Neutral;
        if (param.m_Dealer)
        {
            m_Side = param.m_Dealer.GetBasicSystem().GetSide();
        }
        // 关闭后续物理互动
        if (m_Collider)
            m_Collider.enabled = true;
        // 关闭弹体本体 Mesh
        for (int i = 0; i < m_ApplyRenderHides.Count; i++)
            if (m_ApplyRenderHides[i]) m_ApplyRenderHides[i].enabled = true;
        // 创建反馈
        if (m_CreateFeedback != null)
        {
            FeedbackParam paramd = new FeedbackParam();
            if (param.m_Muzzle != null)
            {
                paramd.m_Point = param.m_Muzzle.position;
                paramd.m_ShooterToTargetDirection = param.m_Muzzle.forward;
            }
            else
            {
                paramd.m_Point = transform.position;
                paramd.m_ShooterToTargetDirection = transform.forward;
            }

            if (param.m_Dealer != null && param.m_Dealer.GetBasicSystem().IsControlledByPlayer())
            {
                paramd.m_bIsPlayerControl = true;
            }
            m_CreateFeedback.PlayFeedback(paramd);
        }
    }

    protected void SetUnitCore(UnitCore dealer)
    {
        m_UnitCore = dealer;
    }
    public UnitCore GetUnitCore()
    {
        return m_UnitCore;
    }

    //-----------------------------------
    // UnInitialize
    // - 停止仍在播放的反馈（避免对象池复用时的残留）
    //-----------------------------------
    public virtual void UnInitialize()
    {
        if (m_CreateFeedback != null && m_CreateFeedback.IsPlaying()) { m_CreateFeedback.Stop(); }
        if (m_HitFeedback != null && m_HitFeedback.IsPlaying()) { m_HitFeedback.Stop(); }
        if (m_DestroyFeedback != null && m_DestroyFeedback.IsPlaying()) { m_DestroyFeedback.Stop(); }
        if (m_OnTrapFeedback != null && m_OnTrapFeedback.IsPlaying()) { m_OnTrapFeedback.Stop(); }
    }
    public Vector3 GetVelocity() { return m_CurrentVelocity; }
    //-----------------------------------
    // Update
    // - 陷阱触发后延时计时，到点 OnTrap+Recycle
    // - 生命周期计时，到点 OnTimer+Recycle（若设置了 MaxLifeTime）
    // - OnTimerUpdate：留给子类做逐帧逻辑（如尾焰、导引等）
    //-----------------------------------
    protected virtual void Update()
    {
        //base.Update();
        Vector3 deltaPosition = transform.position - m_PreviousPosition;
        float dt = Mathf.Max(Time.deltaTime, 0.000001f);
        m_CurrentVelocity = deltaPosition / dt;
        m_PreviousPosition = transform.position;

        if (m_bTrapTrigger)
        {
            m_CurTrapTimer += Time.deltaTime;
            if (m_CurTrapTimer > m_TrapWaitTime)
            {
                OnTrapTimer();
            }
        }

        m_CurLifeTimer += Time.deltaTime;
        OnTimerUpdate();

        //bool bRecycle = false;
        if (m_Params.m_MaxLifeTime >= 0)
        {
            if (m_CurLifeTimer > m_Params.m_MaxLifeTime)
            {
                OnLifeTimer();
                Recycle();
                //bRecycle = true;
            }
        }
        /*
        if (m_bDamageApplied)
        {
            m_CurPostDamageRecycleTimer += Time.deltaTime;
            if (m_CurPostDamageRecycleTimer > m_PostDamageRecycleTime)
            {
                bRecycle = true;
            }
        }
        */
        //if(bRecycle)
         //   Recycle();
    }
    // 触发陷阱（默认空实现）
    protected virtual void OnTrapTrigger(Collider other)
    {
        if (other == null || m_Params.m_DamageRadius <= 0)
            return;

        // 只在开启“TriggerEnter”工作模式时生效
        if ((m_BulletWorkType & BulletTriggerMode.OnProximityEnter) == 0)
            return;
        ExplodeHit();
        return;
    }
    // 扩展点：陷阱触发后陷阱计时（默认空实现）
    protected virtual void OnTrapTimer() { }

    // 扩展点：到时触发（默认空实现）
    protected virtual void OnLifeTimer() { }

    // 扩展点：逐帧更新（默认空实现）
    protected virtual void OnTimerUpdate() { }

    protected virtual void PostImpactStage() 
    { 
        m_bDamageApplied = true;
        // 关闭后续物理互动
        if (m_Collider) 
            m_Collider.enabled = false;
        // 关闭弹体本体 Mesh
        for (int i = 0; i < m_ApplyRenderHides.Count; i++)
            if (m_ApplyRenderHides[i]) m_ApplyRenderHides[i].enabled = false;
        Recycle();
    }
    protected virtual bool IsDamageApplied()
    {
        return m_bDamageApplied;
    }
    // 扩展点：被其他弹体命中时的行为（默认空实现）
    public virtual void BeHitBehavior() { }

    //-----------------------------------
    // Explode
    // - 范围伤害与直击目标处理（含障碍遮挡检测与伤害曲线衰减）
    // - 可选附加 Buff（对直击与范围目标）
    // - 处理完成后回收
    protected void ExplodeHit()
    {
        if (IsDamageApplied())
            return;
        // 1) 结束反馈
        if (m_DestroyFeedback != null)
        {
            FeedbackParam fp = new FeedbackParam();
            fp.m_Point = transform.position;
            fp.m_ShooterToTargetDirection = transform.forward;
            m_DestroyFeedback.PlayFeedback(fp);
        }

        Debug.Assert(m_Params.m_DamageRadius > 0f);
        Vector3 explPos = transform.position;
        float radius = m_Params.m_DamageRadius;

        // 2) Overlap：只扫描 DamageTarget 层；障碍留给 Raycast
        LayerMask damageMask = GameConstants.GetDamageLayerMaskByBulletLayer(gameObject.layer);
        
        // 3) 非分配式采样（减少 GC）：尝试 NonAlloc，必要时扩容重试
        int count;
        const int INITIAL_CAPACITY = 64;
        Collider[] buf = s_TmpOverlap ?? (s_TmpOverlap = new Collider[INITIAL_CAPACITY]);
        while (true)
        {
            count = Physics.OverlapSphereNonAlloc(explPos, radius, buf, damageMask);
            if (count < buf.Length) break;                 // 缓冲够用
                                                           // 扩容重试
            buf = new Collider[buf.Length << 1];
            s_TmpOverlap = buf;
        }

        // 4) 预处理：推动可破坏组件 + 归并到 UnitCore
        //    对同一 UnitCore，选“最有利”的 DamageTarget（按伤害值挑最大）
        var byUnitBest = DictionaryPool<UnitCore, BestHit>.Get();   // 建议你项目里有对象池工具；没有就 new Dictionary<>
        LayerMask obstacleMask = GameConstants.ObstacleLayerMask;
        for (int i = 0; i < count; i++)
        {
            Collider col = buf[i];
            if (!col) continue;

            // 4.1 环境受力（可破坏体）
            CollideToDestroy ctd = col.GetComponent<CollideToDestroy>();
            if (ctd != null)
            {
                ctd.Push(Utility.PlaneDirectionAtoB3D(explPos, col.transform.position));
            }

            // 4.2 解析 DamageTarget
            DamageTarget dt = Utility.GetVailideDamageTargetFromGameObject(m_Side, col.gameObject);
            if (!dt) continue;
            UnitCore uc = dt.GetUnitCore();


            // 4.3 计算“候选伤害”
            //     使用 Collider 最近点，距离更稳定；遮挡做一次 Ray
            Vector3 cp = col.ClosestPoint(explPos);
            float distance = Vector3.Distance(explPos, cp);
            float t = Mathf.Clamp01(distance / radius);
            float falloff = m_DamageRadiusCurve.Evaluate(t);               // 你的曲线
            if (falloff <= 0f) continue;

            // 遮挡：单射线；若被阻挡则跳过（可改为可见度系数，而非直接跳过）
            Vector3 dir = (cp - explPos);
            float dirLen = dir.magnitude;
            if (dirLen <= 1e-4f) dir = Vector3.forward; else dir /= dirLen;
            bool blocked = Physics.Raycast(explPos, dir, dirLen, obstacleMask);
            if (blocked) continue;

            float dmg = m_Params.m_MaxDamageValue * falloff;
            //如果不是角色(独立可破坏物体)
            if (uc == null)
            {
                DamageUtility.RangedHit(
                dt,
                this,
                GetUnitCore(),
                cp,                // 命中点（或用 best.dt.transform.position）
                dir,
                dmg
            );
                continue;
            }
            // 4.4 选择该 Unit 的“最有利命中体”（取最大伤害）
            if (byUnitBest.TryGetValue(uc, out var best))
            {
                if (dmg > best.damage)
                {
                    best.damage = dmg;
                    best.dt = dt;
                    best.direction = dir;  // 指向用于击退/反馈
                    best.point = cp;
                    byUnitBest[uc] = best;
                }
            }
            else
            {
                byUnitBest[uc] = new BestHit
                {
                    dt = dt,
                    damage = dmg,
                    direction = dir,
                    point = cp
                };
            }
        }

        // 5) 结算：每个 Unit 只结一次伤害与一次 Buff（与原工程一致）
        //    使用 HashSet 去重，避免 O(n) Contains
        HashSet<UnitCore> buffedUnits = HashSetPool<UnitCore>.Get();
        foreach (var kv in byUnitBest)
        {
            UnitCore uc = kv.Key;
            BestHit best = kv.Value;
            if (best.dt == null) continue;

            DamageUtility.RangedHit(
                best.dt,
                this,
                GetUnitCore(),
                best.point,                // 命中点（或用 best.dt.transform.position）
                best.direction,
                best.damage
            );

            ApplyBuff(uc);
        }

        // 6) 回收对象池容器
        buffedUnits.Clear(); HashSetPool<UnitCore>.Release(buffedUnits);
        byUnitBest.Clear(); DictionaryPool<UnitCore, BestHit>.Release(byUnitBest);

        PostImpactStage();
    }

    public void InstantHit(List<UnitCore> ucs)
    {
        for (int i = 0; i < ucs.Count; i++)
        {
            DamageUtility.SimpleHit(this, ucs[i], GetUnitCore(), m_Params.m_MaxDamageValue);
            ApplyBuff(ucs[i]);
        }
    }

    //-----------------------------------
    // 临时缓冲与小结构体（减少GC/查表次数）
    //-----------------------------------
    static Collider[] s_TmpOverlap;
    protected UnitCore m_UnitCore;

    struct BestHit
    {
        public DamageTarget dt;
        public float damage;
        public Vector3 direction;
        public Vector3 point;
    }

    // 你项目若没有对象池，可将 DictionaryPool/HashSetPool 替换为 new Dictionary<> / new HashSet<>
    static class DictionaryPool<TKey, TValue>
    {
        static readonly Stack<Dictionary<TKey, TValue>> s_Stack = new Stack<Dictionary<TKey, TValue>>();
        public static Dictionary<TKey, TValue> Get() => s_Stack.Count > 0 ? s_Stack.Pop() : new Dictionary<TKey, TValue>();
        public static void Release(Dictionary<TKey, TValue> dict)
        {
            dict.Clear();
            s_Stack.Push(dict);
        }
    }
    static class HashSetPool<T>
    {
        static readonly Stack<HashSet<T>> s_Stack = new Stack<HashSet<T>>();
        public static HashSet<T> Get() => s_Stack.Count > 0 ? s_Stack.Pop() : new HashSet<T>();
        public static void Release(HashSet<T> set)
        {
            set.Clear();
            s_Stack.Push(set);
        }
    }

    //-----------------------------------
    // NotValidDirectHit
    // - 用于无效直击：环境/无目标命中等
    // - 若 collision 为空或无 contacts，则使用 Transform 的位置与前向作为兜底
    //-----------------------------------
    protected void NotValidDirectHit(Collision collision)
    {
        if (IsDamageApplied())
            return;

        // 默认兜底（用于 collision 为空或无接触点的情况）
        Vector3 point = transform.position;
        Vector3 shootDir = transform.forward;

        // 如果有有效的碰撞接触点，则优先使用碰撞数据
        if (collision != null && collision.contactCount > 0)
        {
            ContactPoint contact = collision.contacts[0];
            point = contact.point;
            shootDir = -contact.normal;
        }

        if (m_HitFeedback != null)
        {
            FeedbackParam param = new FeedbackParam();
            param.m_Point = point;
            param.m_ShooterToTargetDirection = shootDir;
            m_HitFeedback.PlayFeedback(param);
        }

        if (m_DestroyFeedback != null)
        {
            FeedbackParam param = new FeedbackParam();
            param.m_Point = transform.position;
            param.m_ShooterToTargetDirection = shootDir;
            m_DestroyFeedback.PlayFeedback(param);
        }

        PostImpactStage();
    }
    protected void NotValidRaycastHit(RaycastHit hit, bool bContinuous = false)
    {
        if (IsDamageApplied())
            return;
        if (m_HitFeedback != null)
        {
            FeedbackParam param = new FeedbackParam();
            param.m_Point = hit.point;
            param.m_ShooterToTargetDirection = -hit.normal;
            m_HitFeedback.PlayFeedback(param);
        }
        if (m_DestroyFeedback != null)
        {
            FeedbackParam param = new FeedbackParam();
            param.m_Point = hit.point;
            param.m_ShooterToTargetDirection = -hit.normal;
            m_DestroyFeedback.PlayFeedback(param);
        }
        if(!bContinuous)
        {
            PostImpactStage();
        }
    }

    //-----------------------------------
    // DirectHit
    // - 直击弹（无半径）对目标结算；可携带 Buff
    // - 可与弹体/环境交互（由调用侧传入）
    //-----------------------------------
    protected void DirectHit(DamageTarget dt, Collision collision)
    {
        if (IsDamageApplied())
            return;
        if (m_DestroyFeedback != null)
        {
            FeedbackParam param = new FeedbackParam();
            param.m_Point = transform.position;
            param.m_ShooterToTargetDirection = -collision.contacts[0].normal;
            m_DestroyFeedback.PlayFeedback(param);
        }
        if (dt)
        {
            DamageUtility.BulletHit(dt, this, collision);
            ApplyBuff(dt.GetUnitCore());
        }
        PostImpactStage();
    }

    //-----------------------------------
    // RaycastHit
    // - 瞬间射命中结算接口（适用于命中点型武器:机枪/激光）
    //-----------------------------------
    protected void RaycastHit(DamageTarget dt, RaycastHit hit, bool bContinuous = false)
    {
        if (IsDamageApplied())
            return;
        if (m_HitFeedback != null)
        {
            FeedbackParam param = new FeedbackParam();
            param.m_Point = hit.point;
            param.m_ShooterToTargetDirection = -hit.normal;
            m_HitFeedback.PlayFeedback(param);
        }
        if (dt)
        {
            DamageUtility.FirearmRayHit(dt, this, hit);
            ApplyBuff(dt.GetUnitCore());
        }
        if (!bContinuous)
        {
            PostImpactStage();
        } 
    }

    public void RequestRecycle()
    {
        PostImpactStage();
    }

    //-----------------------------------
    // Recycle
    // - 停止反馈 → 若为场景生成则销毁；否则归还到对象池
    // - 避免重复回收（m_bRecylced 保护）
    //-----------------------------------
    public void Recycle()
    {
        if (m_bRecylced)
            return;
        UnInitialize();
        GenericPoolingManager.Instance.RecycleItem(m_Handle);
        m_bRecylced = true;
    }

    // 进入陷阱触发范围：满足敌对阵营则置入陷阱倒计时
    protected virtual void OnTriggerEnter(Collider other)
    {
        if ((m_BulletWorkType & BulletTriggerMode.OnProximityEnter) == 0)
        {
            return;
        }
        DamageTarget dt = Utility.GetVailideDamageTargetFromGameObject(m_Side, other.gameObject);
        if(dt && !m_bTrapTrigger)
        {
            m_bTrapTrigger = true;
            if (m_OnTrapFeedback != null)
            {
                FeedbackParam param = new FeedbackParam();
                m_OnTrapFeedback.PlayFeedback(param);
            }
            
            OnTrapTrigger(other);
        }
    }

    // 目标设置（导引类弹体可覆写）
    public virtual void SetTarget(Transform transform) { }

    protected void ApplyBuff(UnitCore target)
    {
        //子弹prefab中设置的buff
        if (m_BuffData_Projectile != null && target != null)
        {
            BuffSystem buffSystem = target.GetBuffSystem();
            BuffRuntimeBase buffInst = m_BuffData_Projectile.CreateRuntime(GetUnitCore(), target);
            buffSystem.AddBuff(buffInst);
        }
        //技能参数中设置的buff
        if (m_Params.m_BuffData_Skill != null && target != null)
        {
            BuffSystem buffSystem = target.GetBuffSystem();
            BuffRuntimeBase buffInst = m_Params.m_BuffData_Skill.CreateRuntime(GetUnitCore(), target);
            buffSystem.AddBuff(buffInst);
        }
    }
    public DataAssetBuff GetBuffData()
    {
        if(m_Params.m_BuffData_Skill != null)
            return m_Params.m_BuffData_Skill;
        return m_BuffData_Projectile;
    }

    public virtual void ClearTargets() { }
}
