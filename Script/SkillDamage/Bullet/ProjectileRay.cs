using System;
using UnityEngine;
public class ProjectileRay : ProjectileBase
{
    [SerializeField] private bool m_IgnoreTriggerColliders = true;
    // ---- 可复用射线缓冲，减少GC ----
    private static RaycastHit[] s_HitBuf = new RaycastHit[32];

    public override void Initialize(ProjectileInitParam param)
    {
        base.Initialize(param);

        Vector3 firePos = transform.position;
        Vector3 fireDir = (param.m_InitialDirection.sqrMagnitude > 1e-6f)
                          ? param.m_InitialDirection.normalized
                          : transform.forward;

        // 射线最大距离：优先使用配置的射程（更方便控制VFX长度）
        float maxDist = (param.m_MaxShootingRange > 0f) ? param.m_MaxShootingRange : 9999f;

        LayerMask damageMask = GameConstants.GetColliderLayerMaskByBulletLayer(gameObject.layer);
        // ---- Raycast（NonAlloc）----
        int count = Physics.RaycastNonAlloc(firePos, fireDir, s_HitBuf, maxDist, damageMask);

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
                // 命中单位
                RaycastHit(dt, hit);
                break; // 与原逻辑一致：命中单位即终止
            }
            //子弹间碰撞
            ProjectileBase otherBullet = col.gameObject.GetComponent<ProjectileBase>();
            if (otherBullet != null)
            {
                otherBullet.BeHitBehavior();
                RaycastHit(null, hit);
                break;
            }
            else
            {
                // 环境命中（地形/墙体）→ 终止
                NotValidRaycastHit(hit);
                break;
            }
        }
    }

    // 距离排序器（避免每次分配）
    private sealed class HitComparer : System.Collections.Generic.IComparer<RaycastHit>
    {
        public static readonly HitComparer Instance = new HitComparer();
        public int Compare(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance);
    }
}
