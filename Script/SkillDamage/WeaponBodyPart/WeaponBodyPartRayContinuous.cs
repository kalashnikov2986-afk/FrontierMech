using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// WeaponBodyPartRayContinuous
// - 连续射线：Start 时生成持续 Ray Projectile，End 时统一回收
//-----------------------------------
public class WeaponBodyPartRayContinuous : WeaponBodyPartBase
{
    protected List<ProjectileBase> m_Rays = new List<ProjectileBase>();

    private float m_MaxAimAngle = 25f;        // 允许枪口相对参考 forward 的最大偏移角
    private float m_AimTurnSpeed = 720f;      // 枪口转向速度（度/秒）

    private float m_MinAimDistance = 3.0f;    // 关键：目标点距离下限，防止贴墙/近距离时角度爆炸
    private float m_MaxAimDistance = 200f;    // 可选：上限（远处没命中时用）

    public override void OnSubStartFire(FireParam param)
    {
        Transform muzzle = GetMuzzleTransform(param);

        Vector3 camForward = LevelCameraManager.Instance.m_Camera.transform.forward;
        Vector3 direction = camForward;

        float deviation = 1.0f - Random.Range(GetWeaponCommon().m_WeaponData.m_Accuracy, 1.0f);
        Vector3 randomOffset = new Vector3(
            Random.Range(-deviation, deviation),
            Random.Range(-deviation, deviation),
            Random.Range(-deviation, deviation));

        direction += randomOffset;
        direction.Normalize();

        Vector3 spawnPosition = muzzle.position;
        Quaternion spawnRotation = Quaternion.LookRotation(direction);

        GenericObjectHandle handle = GenericPoolingManager.Instance.GetItem(
            GenericPoolingManager.GenericType.Projectile,
            GetWeaponCommon().m_WeaponData.m_BulletName);

        if (handle == null)
            return;

        handle.transform.position = spawnPosition;
        handle.transform.rotation = spawnRotation;
        handle.transform.localScale = Vector3.one * GetWeaponCommon().m_WeaponData.m_BulletScale;
        handle.SetActive(true);

        ProjectileBase bullet = handle.GetComponent<ProjectileBase>();
        if (bullet == null)
            return;

        ProjectileInitParam p = new ProjectileInitParam();

        p.m_Dealer = GetUnitCore();
        p.m_Side = GetUnitCore().GetBasicSystem().GetSide();

        p.m_InitialDirection = direction;
        p.m_InitialSpeed = 0f;
        p.m_Accelerate = 0f;
        p.m_MaxSpeed = 0f;
        p.m_Gravity = 0f;

        p.m_bInheritVec = GetWeaponCommon().m_WeaponData.m_bInheritVec;
        p.m_InitialVelocity = GetUnitCore().GetBasicSystem().GetVelocity();

        p.m_MaxLifeTime = -1f;
        p.m_TurnSpeed = 0f;
        p.m_Accuracy = GetWeaponCommon().m_WeaponData.m_Accuracy;

        p.m_MaxDamageValue = m_UnitCore.GetBasicSystem().GetWeaponDamage(GetWeaponCommon().m_WeaponData.m_CommonWeaponData) * param.m_ChargePower;
        p.m_DamageRadius = 0f;
        p.m_MaxShootingRange = GetWeaponCommon().m_WeaponData.m_CommonWeaponData.m_RangeMax;
        p.m_DamageTimerInterval = GetWeaponCommon().m_WeaponData.m_DamageTimerInteral;
        p.m_RandomRotateSpeed = 0f;
        p.m_bHitStop = GetWeaponCommon().m_WeaponData.m_bHitStop;

        p.m_Muzzle = muzzle;
        p.m_Weapon = this;
        p.m_BulletDamageType = GetWeaponCommon().m_WeaponData.m_BulletDamageType;

        bullet.Initialize(p);
        m_Rays.Add(bullet);
    }

    public override void OnSubEndFire(FireParam param)
    {
        for (int i = 0; i < m_Rays.Count; i++)
        {
            if (m_Rays[i] != null)
                m_Rays[i].RequestRecycle();
        }
        m_Rays.Clear();
    }

    protected override void Update()
    {
        base.Update();

        for (int i = 0; i < m_Rays.Count; i++)
        {
            ProjectileBase ray = m_Rays[i];
            if (ray == null || ray.m_Params == null || ray.m_Params.m_Muzzle == null)
                continue;

            Transform muzzle = ray.m_Params.m_Muzzle;

            // 1) 得到摄像机中心射线的目标点（命中点 or 远点），并做距离下限
            //    你现有 GetCameraCenterPt(out bValid) 若返回的是命中点，仍建议做 “最小距离点” 处理
            Vector3 aimPoint = LevelCameraManager.Instance.GetCameraCenterPt(out bool valid);
            if (!valid)
                continue;

            // 用摄像机“中心射线”方向构造一个距离下限的点
            // 这里假设你能拿到摄像机 Transform（请按你的项目替换）
            Transform cam = LevelCameraManager.Instance.GetCamera().transform;
            Vector3 camOrigin = cam.position;
            Vector3 camDir = cam.forward;

            float hitDist = Vector3.Dot(aimPoint - camOrigin, camDir);
            float dist = Mathf.Clamp(hitDist, m_MinAimDistance, m_MaxAimDistance);
            Vector3 clampedAimPoint = camOrigin + camDir * dist;

            // 2) 期望方向：枪口 -> clampedAimPoint
            Vector3 desiredDir = clampedAimPoint - muzzle.position;
            if (desiredDir.sqrMagnitude < 0.000001f)
                continue;
            desiredDir.Normalize();

            // 3) 相对参考 forward 做角度 clamp（软目标）
            Transform refTr = muzzle.parent;
            if (refTr != null && m_MaxAimAngle > 0f)
            {
                Vector3 refFwd = refTr.forward.normalized;
                float maxRad = m_MaxAimAngle * Mathf.Deg2Rad;
                desiredDir = Vector3.RotateTowards(refFwd, desiredDir, maxRad, 0f);
            }

            // 4) 平滑转向（避免跨阈值“突然贴边”）
            float stepRad = m_AimTurnSpeed * Mathf.Deg2Rad * Time.deltaTime;
            Vector3 smoothDir = Vector3.RotateTowards(muzzle.forward, desiredDir, stepRad, 0f);

            muzzle.forward = smoothDir;
        }
    }
}
