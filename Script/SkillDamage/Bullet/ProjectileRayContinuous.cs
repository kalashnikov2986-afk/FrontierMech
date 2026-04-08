using System;
using System.Collections.Generic;
using UnityEngine;
public class ProjectileRayContinuous : ProjectileBase
{
    [SerializeField] private bool m_IgnoreTriggerColliders = true;
    // ---- 可复用射线缓冲，减少GC ----
    private static RaycastHit[] s_HitBuf = new RaycastHit[32];
    public class CooldownTimer
    {
        public DamageTarget m_DamageTarget;
        public float m_Time;
    }
    protected Dictionary<DamageTarget, CooldownTimer> m_DamageCooldownDict = new Dictionary<DamageTarget, CooldownTimer>();

    [SerializeField]
    protected GameObject m_HitVFX;
    [SerializeField]
    protected Animator m_LaserAnimator;
    [SerializeField]
    protected Transform m_LaserScaleNode;
    private Vector3 m_CurrentTargetPos;
    public override void Initialize(ProjectileInitParam param)
    {
        base.Initialize(param);
        m_DamageCooldownDict.Clear();
        if (m_LaserAnimator)
        {
            AnimatorSystemBase.PlayAnimBool(m_LaserAnimator, AnimatorNameID.ParamName.Fire, true);
        }
    }
    private void UpdateCooldowns()
    {
        List<DamageTarget> keys = new List<DamageTarget>(m_DamageCooldownDict.Keys);
        foreach (DamageTarget key in keys)
        {
            CooldownTimer timer = m_DamageCooldownDict[key];
            timer.m_Time -= Time.deltaTime;
            if (timer.m_Time <= 0)
            {
                m_DamageCooldownDict.Remove(key);
            }
        }
    }
    //-----------------------------------
    // ProjectileRayContinuous
    //-----------------------------------
    private bool ShouldFollowMuzzleForward()
    {
        if (m_Params == null || m_Params.m_Dealer == null)
            return false;

        BasicSystem bs = m_Params.m_Dealer.GetBasicSystem();
        if (bs == null)
            return false;

        return bs.IsControlledByPlayer();
    }
    protected override void Update()
    {
        base.Update();
        UpdateCooldowns();
        //跟随位置
        Vector3 firePosition = m_Params.m_Muzzle.position;
        transform.position = firePosition;

        Vector3 fireDirection = Vector3.forward;

        if (ShouldFollowMuzzleForward())
        {
            // 玩家：严格跟随枪口朝向（旋转就旋转）
            fireDirection = m_Params.m_Muzzle.forward;
        }
        else
        {
            // AI/锁定：跟随目标点（你原来的逻辑）
            Vector3 toTarget = m_CurrentTargetPos - firePosition;
            if (toTarget.sqrMagnitude > 0.0001f)
                fireDirection = toTarget.normalized;
            else
                fireDirection = m_Params.m_Muzzle.forward;
        }
        transform.rotation = Quaternion.LookRotation(fireDirection);
        // 射线最大距离：优先使用配置的射程（更方便控制VFX长度）
        float maxDist = (m_Params.m_MaxShootingRange > 0f) ? m_Params.m_MaxShootingRange : 9999f;
        LayerMask damageMask = GameConstants.GetColliderLayerMaskByBulletLayer(gameObject.layer);
        // ---- Raycast（NonAlloc）----
        int count = Physics.RaycastNonAlloc(firePosition, fireDirection, s_HitBuf, maxDist, damageMask);
        if (count > 1)
            Array.Sort(s_HitBuf, 0, count, HitComparer.Instance);
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = s_HitBuf[i];
            Collider col = hit.collider;
            if (!col) continue;

            if (m_IgnoreTriggerColliders && col.isTrigger)
                continue;
            // 优先取 DamageTarget（支持 DamageTargetLink）
            DamageTarget dt = Utility.GetVailideDamageTargetFromGameObject(m_Side, col.gameObject);
            if (dt != null)
            {
                if (!m_DamageCooldownDict.ContainsKey(dt))
                {
                    RaycastHit(dt, hit, true); 
                    m_DamageCooldownDict[dt] = new CooldownTimer { m_DamageTarget = dt, m_Time = m_Params.m_DamageTimerInterval };
                }
                maxDist = hit.distance;
                break;
            }
            //子弹间碰撞
            ProjectileBase otherBullet = col.gameObject.GetComponent<ProjectileBase>();
            if (otherBullet != null)
            {
                otherBullet.BeHitBehavior();
                RaycastHit(null, hit, true);
                maxDist = hit.distance;
                break;
            }
            else
            {
                // 环境命中（地形/墙体）→ 终止
                NotValidRaycastHit(hit, true);
                maxDist = hit.distance;
                break;
            }
        }
        m_LaserScaleNode.transform.localScale = new Vector3(1.0f, 1.0f, maxDist);
        if(m_HitVFX)
        {
            m_HitVFX.transform.position = firePosition + fireDirection * maxDist;
        }
    }
    public override void UnInitialize()
    {
        if (m_CreateFeedback != null)
        {
            m_CreateFeedback.Stop();
        }
        base.UnInitialize();
        if (m_LaserAnimator)
        {
            AnimatorSystemBase.PlayAnimBool(m_LaserAnimator, AnimatorNameID.ParamName.Fire, false);
        }
    }
    public void UpdateTargetPos(Vector3 delayPos)
    {
        m_CurrentTargetPos = delayPos;
    }
    // 距离排序器（避免每次分配）
    private sealed class HitComparer : System.Collections.Generic.IComparer<RaycastHit>
    {
        public static readonly HitComparer Instance = new HitComparer();
        public int Compare(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance);
    }
}