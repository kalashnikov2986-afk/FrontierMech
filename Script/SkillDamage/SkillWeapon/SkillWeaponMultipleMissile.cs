using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// SkillWeaponMultipleMissile (PreLock版)
//-----------------------------------
public class SkillWeaponMultipleMissile : SkillWeaponBase
{
    private int m_MaxLock = 10;

    private bool m_IsLocking = false;
    private bool m_LockReady = false;
    private float m_LockDeadline = 0f;
    private int m_DesiredLockCount = 1;

    private RadarDetector m_Radar;
    private readonly List<RadarDetector.LockInfo> m_LockedTarget = new List<RadarDetector.LockInfo>();

    // 技能锁定速度（可调成 SkillData 参数）
    //private const float m_SkillLockTime = 0.06f;
    //private const float m_SkillLockInterval = 0.03f;
    private const float m_SkillLockTimeout = 1.2f; // 兜底超时：别卡死

    public SkillWeaponMultipleMissile(SkillSystem skillSys, SkillRuntime skill, WeaponSlotEntryTrans weaponSlot)
        : base(skillSys, skill, weaponSlot)
    {
    }

    public override SkillWeaponType GetWeaponType()
    {
        return SkillWeaponType.WeaponMultipleMissile;
    }

    public override bool IsReadyToFire()
    {
        return m_LockReady;
    }

    public override void StartExecuting(UnitCore src, UnitCore target, FiringTime firingTime)
    {
        int fireCount = 1;
        if (firingTime != null && firingTime.m_Time != null)
        {
            fireCount = Mathf.Max(1, firingTime.m_Time.Count);
        }

        m_DesiredLockCount = Mathf.Clamp(fireCount, 1, m_MaxLock);

        m_Radar = LevelCameraManager.Instance.m_RadarDetector;
        m_LockedTarget.Clear();

        if (m_Radar == null)
        {
            // 没雷达就直接当 Ready（会退化为“随机/当前目标”逻辑）
            m_LockReady = true;
            m_IsLocking = false;
            return;
        }

        // 进入锁定阶段
        m_LockReady = false;
        m_IsLocking = true;
        m_LockDeadline = Time.time + m_SkillLockTimeout;

        // 临时加速锁定（不影响手动单发）
        //m_Radar.PushLockParams(m_SkillLockTime, m_SkillLockInterval);

        m_Radar.ClearAll();
        m_Radar.SetMaxLock(m_DesiredLockCount);
        m_Radar.EnableLock(true);
    }

    public override void Update()
    {
        if (!m_IsLocking)
            return;

        if (m_Radar == null)
        {
            m_IsLocking = false;
            m_LockReady = true;
            return;
        }

        int lockedCount = m_Radar.GetLockedCount();
        bool reachCount = lockedCount >= m_DesiredLockCount;
        bool timeout = Time.time >= m_LockDeadline;

        if (reachCount || timeout)
        {
            // 冻结锁定结果（按锁定顺序）
            m_Radar.CopyLockedTargetsTo(m_LockedTarget);

            // 关掉“继续新增锁定”，但保留 LockedTargets 让 UI 在发射期间持续显示
            m_Radar.EnableLock(false);

            m_IsLocking = false;
            m_LockReady = true;
        }
    }

    public override void OnStop()
    {
        // 发射流程结束后清理 UI 锁（和手动导弹一致）
        if (m_Radar != null)
        {
            m_Radar.ClearAll();
            m_Radar.EnableLock(false);
            //m_Radar.PopLockParams();
        }

        m_IsLocking = false;
        m_LockReady = false;
        m_LockedTarget.Clear();
    }

    public override void GetFiringSrcPos(Vector3 targetPosition, int index, FiringTime firingTime, out Vector3 firingSrcPos)
    {
        m_SkillSys.SetAimAdjustmentAngle(0);

        Vector3 spawnPosition = GetOffsetPositionMuzzle(m_WeaponSlot.m_MuzzleTransform, firingTime, index);
        Vector3 randomOffset = GetRandomizedOffsetMuzzle(m_SkillRuntime.GetSkillData().m_MuzzleRandomness);
        spawnPosition += randomOffset;

        firingSrcPos = spawnPosition;
    }

    public override void Fire(Vector3 firingSrcPos, Vector3 targetPosition, int index, FiringTime firingTime)
    {
        // 还没锁完：不允许发射（由 SkillRuntime 延迟推进时间轴）
        if (!m_LockReady)
            return;

        DamageTarget chosen = ChooseLockedDamageTargetByIndex(index);

        //-----------------------------------
        // 方向：有锁→朝目标；无锁→朝枪口前方直射（火箭）
        //-----------------------------------
        Vector3 direction = Vector3.forward;

        Transform muzzle = (m_WeaponSlot != null) ? m_WeaponSlot.m_MuzzleTransform : null;

        if (chosen != null)
        {
            direction = (chosen.transform.position - firingSrcPos).normalized;
        }
        else
        {
            // 直射：用枪口 forward（世界空间）:contentReference[oaicite:2]{index=2}
            if (muzzle != null)
            {
                direction = muzzle.forward;
            }
            else
            {
                // 兜底：用技能给的 targetPosition（通常是屏幕中心点/准星点）
                Vector3 toTarget = targetPosition - firingSrcPos;
                direction = (toTarget == Vector3.zero) ? Vector3.forward : toTarget.normalized;
            }
        }

        // 保持你原来的：固定角偏移 + 精度散布
        direction = GetOffsetDirectionMuzzle(direction, firingTime, index);
        direction = GetAccuracySphereAngleDeviationMuzzle(direction, m_SkillRuntime.GetSkillData().m_Accuracy);

        Quaternion spawnRotation = Quaternion.LookRotation(direction);

        GenericObjectHandle handle = GenericPoolingManager.Instance.GetItem(
            GenericPoolingManager.GenericType.Projectile,
            m_SkillRuntime.GetSkillData().m_BulletName);

        if (handle == null)
            return;

        handle.transform.position = firingSrcPos;
        handle.transform.localScale = Vector3.one * m_SkillRuntime.GetSkillData().m_BulletScale;
        handle.SetActive(true);

        ProjectileBase missile = handle.GetComponent<ProjectileBase>();
        if (missile == null)
            return;

        if (!missile.m_bKeepRotation)
            handle.transform.rotation = spawnRotation;

        float dmg = m_SkillSys.GetUnitCore().GetBasicSystem()
            .GetWeaponDamage(m_SkillRuntime.GetSkillData().m_CommonWeaponData);

        ProjectileInitParam param = new ProjectileInitParam();
        param.m_Dealer = m_SkillSys.GetUnitCore();
        param.m_Side = m_SkillSys.GetUnitCore().GetBasicSystem().GetSide();

        param.m_InitialDirection = direction;
        param.m_InitialSpeed = m_SkillRuntime.GetSkillData().m_Speed;
        param.m_Accelerate = m_SkillRuntime.GetSkillData().m_Accelerate;
        param.m_MaxSpeed = m_SkillRuntime.GetSkillData().m_MaxSpeed;
        param.m_Gravity = m_SkillRuntime.GetSkillData().m_Gravity;

        param.m_bInheritVec = m_SkillRuntime.GetSkillData().m_bInheritVec;
        param.m_InitialVelocity = Vector3.zero;

        param.m_MaxLifeTime = m_SkillRuntime.GetSkillData().m_MaxLifeTime;
        param.m_TurnSpeed = m_SkillRuntime.GetSkillData().m_TurnSpeed;
        param.m_Accuracy = m_SkillRuntime.GetSkillData().m_Accuracy;

        param.m_MaxDamageValue = dmg;
        param.m_DamageRadius = m_SkillRuntime.GetSkillData().m_DamageRadius;
        param.m_MaxShootingRange = m_SkillSys.GetUnitCore().GetBasicSystem()
            .GetWeaponRange(m_SkillRuntime.GetSkillData().m_CommonWeaponData);
        param.m_DamageTimerInterval = m_SkillRuntime.GetSkillData().m_DamageTimerInterval;
        param.m_RandomRotateSpeed = m_SkillRuntime.GetSkillData().m_RandomRotateSpeed;
        param.m_bHitStop = m_SkillRuntime.GetSkillData().m_bHitStop;

        param.m_Muzzle = muzzle;
        param.m_Weapon = null;
        param.m_BulletDamageType = m_SkillRuntime.GetSkillData().m_BulletDamageType;
        param.m_BuffData_Skill = m_SkillRuntime.GetSkillData().m_BuffData_Skill;

        missile.Initialize(param);

        // 只有“有锁”才设定制导目标；无锁就保持火箭直飞
        if (chosen != null)
        {
            UnitCore subTargetCore = chosen.GetUnitCore();
            if (subTargetCore != null)
            {
                missile.SetTarget(subTargetCore.GetCenterTransform());
            }
            else
            {
                missile.SetTarget(chosen.transform);
            }
        }
    }

    private DamageTarget ChooseLockedDamageTargetByIndex(int index)
    {
        if (m_LockedTarget == null || m_LockedTarget.Count <= 0)
            return null;

        int safeIndex = index >= 0 ? (index % m_LockedTarget.Count) : 0;

        RadarDetector.LockInfo li = m_LockedTarget[safeIndex];
        if (li == null || li.m_DamageTarget == null)
            return null;

        UnitCore core = li.m_DamageTarget.GetUnitCore();
        if (core == null)
            return null;

        List<DamageTarget> dts = core.GetCombatSystem().GetDamageTargets();
        if (dts == null || dts.Count <= 0)
            return null;

        int randomIndex = Random.Range(0, dts.Count);
        return dts[randomIndex];
    }
}
