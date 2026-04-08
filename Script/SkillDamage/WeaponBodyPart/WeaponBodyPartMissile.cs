using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// WeaponBodyPartMissile
// - 锁定→发射的制导导弹外壳
// - 按下进入锁定；抬起收集锁并触发 WeaponCommon 发射（通常配 Burst）
//-----------------------------------
public class WeaponBodyPartMissile : WeaponBodyPartBase
{
    [Header("锁定与反馈")]
    [SerializeField] protected FeedbackPlayer m_StartLockFeedback;
    [SerializeField] protected FeedbackPlayer m_EndFireFeedback;

    protected readonly List<DamageTarget> m_LockedTargets = new List<DamageTarget>();

    public enum FiringState
    {
        Idle,
        Locking,
        Firing,
    }

    protected FiringState m_FiringState = FiringState.Idle;

    protected override void Awake()
    {
        base.Awake();

        m_WeaponCommon.SetBurstFinishCB(() =>
        {
            m_FiringState = FiringState.Idle;
            if (m_EndFireFeedback != null)
                m_EndFireFeedback.PlayFeedback(new FeedbackParam() { m_bIsPlayerControl = true });
        });
    }

    public void SetTargets(List<DamageTarget> targets)
    {
        m_LockedTargets.Clear();
        if (targets != null)
            m_LockedTargets.AddRange(targets);
    }

    protected DamageTarget GetTarget()
    {
        if (m_LockedTargets.Count > 0)
        {
            DamageTarget tar = m_LockedTargets[0];
            m_LockedTargets.RemoveAt(0);
            return tar;
        }
        return null;
    }

    public override bool WeaponCanFire()
    {
        return m_LockedTargets.Count > 0;
    }

    protected override void Update()
    {
        base.Update();

        if (m_FiringState == FiringState.Locking && m_Radar != null)
        {
            m_Radar.SetMaxLock(GetSlotCanFire());
        }
    }

    public override void OnControllerInput(int bDown)
    {
        if (bDown == 1)
        {
            m_FiringState = FiringState.Locking;

            if (m_Radar != null)
            {
                m_Radar.ClearAll();
                m_Radar.SetMaxLock(GetSlotCanFire());
                m_Radar.EnableLock(true);
            }

            if (m_StartLockFeedback != null)
                m_StartLockFeedback.PlayFeedback(new FeedbackParam() { m_bIsPlayerControl = true });
        }
        else if (bDown == 0)
        {
            if (m_Radar != null)
            {
                List<RadarDetector.LockInfo> targets = m_Radar.GetLockedTargets();
                List<DamageTarget> targetLocks = new List<DamageTarget>();
                for (int i = 0; i < targets.Count; i++)
                {
                    if (targets[i].m_DamageTarget != null)
                        targetLocks.Add(targets[i].m_DamageTarget);
                }

                SetTargets(targetLocks);

                // 触发一次（Burst 后续由 WeaponCommon 推进）
                m_WeaponCommon.ManuallyFire();
                m_FiringState = FiringState.Firing;

                m_Radar.ClearAll();
                m_Radar.EnableLock(false);
            }
        }
    }

    //-----------------------------------
    // 一次“最多可发射数量”
    // - 去掉 WeaponSub 后：建议 = min(Ammo, BurstCount)
    //-----------------------------------
    public int GetSlotCanFire()
    {
        int ammo = m_WeaponCommon != null ? m_WeaponCommon.GetAmmo() : 0;

        int burstCount = 1;
        if (m_WeaponCommon != null && m_WeaponCommon.m_WeaponData != null)
        {
            burstCount = Mathf.Max(1, m_WeaponCommon.m_WeaponData.m_BurstCount);
        }

        return Mathf.Min(ammo, burstCount);
    }

    public override ProjectileBase OnSubFire(FireParam param)
    {
        base.OnSubFire(param);

        DamageTarget subTarget = GetTarget();
        if (subTarget == null)
            return null;

        Transform muzzle = GetMuzzleTransform(param);

        Vector3 direction = GetWeaponMuzzleDirection(muzzle);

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
            return null;

        handle.transform.position = spawnPosition;
        handle.transform.rotation = spawnRotation;
        handle.transform.localScale = Vector3.one * GetWeaponCommon().m_WeaponData.m_BulletScale;
        handle.SetActive(true);

        ProjectileBase missile = handle.GetComponent<ProjectileBase>();
        if (missile == null)
            return null;

        ProjectileInitParam bulletParam = new ProjectileInitParam();

        bulletParam.m_Dealer = GetUnitCore();
        bulletParam.m_Side = GetUnitCore().GetBasicSystem().GetSide();

        bulletParam.m_InitialDirection = direction;
        bulletParam.m_InitialSpeed = GetWeaponCommon().m_WeaponData.m_FiringSpeed;
        bulletParam.m_Accelerate = GetWeaponCommon().m_WeaponData.m_Accelerate;
        bulletParam.m_MaxSpeed = GetWeaponCommon().m_WeaponData.m_MaxSpeed;
        bulletParam.m_Gravity = GetWeaponCommon().m_WeaponData.m_CustomGravity;

        bulletParam.m_bInheritVec = GetWeaponCommon().m_WeaponData.m_bInheritVec;
        bulletParam.m_InitialVelocity = GetUnitCore().GetBasicSystem().GetVelocity();

        bulletParam.m_MaxLifeTime = GetWeaponCommon().m_WeaponData.m_MaxLifeTime;
        bulletParam.m_TurnSpeed = GetWeaponCommon().m_WeaponData.m_TurnSpeed;
        bulletParam.m_Accuracy = GetWeaponCommon().m_WeaponData.m_Accuracy;

        bulletParam.m_MaxDamageValue = m_UnitCore.GetBasicSystem().GetWeaponDamage(GetWeaponCommon().m_WeaponData.m_CommonWeaponData) * param.m_ChargePower;
        bulletParam.m_DamageRadius = GetWeaponCommon().m_WeaponData.m_DamageRadius;
        bulletParam.m_MaxShootingRange = GetWeaponCommon().m_WeaponData.m_CommonWeaponData.m_RangeMax;
        bulletParam.m_DamageTimerInterval = Mathf.Infinity;
        bulletParam.m_RandomRotateSpeed = 0f;
        bulletParam.m_bHitStop = GetWeaponCommon().m_WeaponData.m_bHitStop;

        bulletParam.m_Muzzle = muzzle;
        bulletParam.m_Weapon = this;
        bulletParam.m_BulletDamageType = GetWeaponCommon().m_WeaponData.m_BulletDamageType;

        missile.Initialize(bulletParam);
        missile.SetTarget(subTarget.transform);

        return missile;
    }
}
