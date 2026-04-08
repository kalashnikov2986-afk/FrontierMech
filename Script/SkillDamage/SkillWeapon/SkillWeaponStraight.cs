using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
public class SkillWeaponStraight : SkillWeaponBase
{
    public SkillWeaponStraight(SkillSystem skillSys, SkillRuntime skill, WeaponSlotEntryTrans weaponSlot) 
        : base(skillSys, skill, weaponSlot){ }
    public override SkillWeaponType GetWeaponType()
    {
        return SkillWeaponType.WeaponStraight;
    }
    public override void GetFiringSrcPos(Vector3 targetPosition, int index, FiringTime firingTime, out Vector3 firingSrcPos)
    {
        m_SkillSys.SetAimAdjustmentAngle(0);
        //加入发射位置固定偏移
        Vector3 spawnPosition = GetOffsetPositionMuzzle(m_WeaponSlot.m_MuzzleTransform, firingTime, index);
        //加入发射位置随机偏移
        Vector3 randomOffset = GetRandomizedOffsetMuzzle(m_SkillRuntime.GetSkillData().m_MuzzleRandomness);
        spawnPosition += randomOffset;
        firingSrcPos = spawnPosition;
    }
    public override void Fire(Vector3 firingSrcPos, Vector3 targetPosition, int index, FiringTime firingTime)
    {
        // 发射角度类型融合
        Vector3 direction = (targetPosition - firingSrcPos).normalized;
        direction = GetOffsetDirectionMuzzle(direction, firingTime, index);
        direction = GetAccuracySphereAngleDeviationMuzzle(direction, m_SkillRuntime.GetSkillData().m_Accuracy);

        Quaternion spawnRotation = Quaternion.LookRotation(direction);
        GenericObjectHandle handle = GenericPoolingManager.Instance.GetItem(GenericPoolingManager.GenericType.Projectile, m_SkillRuntime.GetSkillData().m_BulletName);
        if (handle == null)
        {
            Debug.LogError("SkillWeaponStraight: bullet prefab not found.");
            return;
        }

        handle.transform.position = firingSrcPos;
        //handle.transform.rotation = spawnRotation;
        handle.transform.localScale = Vector3.one * m_SkillRuntime.GetSkillData().m_BulletScale;
        handle.SetActive(true);

        // 创建子弹
        ProjectileBase bullet = handle.GetComponent<ProjectileBase>();
        if (!bullet.m_bKeepRotation)
            handle.transform.rotation = spawnRotation;
        Debug.Assert(bullet != null);

        // 计算伤害
        float dmg = m_SkillSys.GetUnitCore().GetBasicSystem().GetWeaponDamage(m_SkillRuntime.GetSkillData().m_CommonWeaponData);

        ProjectileInitParam param = new ProjectileInitParam();

        // ① 基础信息
        //param.m_ResName = m_SkillRuntime.GetSkillData().m_BulletName;
        param.m_Dealer = m_SkillSys.GetUnitCore();
        param.m_Side = m_SkillSys.GetUnitCore().GetBasicSystem().GetSide();

        // ② 初始物理信息
        param.m_InitialDirection = direction;
        param.m_InitialSpeed = m_SkillRuntime.GetSkillData().m_Speed;
        param.m_Accelerate = m_SkillRuntime.GetSkillData().m_Accelerate;
        param.m_MaxSpeed = m_SkillRuntime.GetSkillData().m_MaxSpeed;
        param.m_Gravity = m_SkillRuntime.GetSkillData().m_Gravity;

        // ③ 初始速度继承
        param.m_bInheritVec = m_SkillRuntime.GetSkillData().m_bInheritVec;
        param.m_InitialVelocity = Vector3.zero; // = m_SkillSys.GetUnitCore().GetVelocity();

        // ④ 生命周期与转向
        param.m_MaxLifeTime = m_SkillRuntime.GetSkillData().m_MaxLifeTime;
        param.m_TurnSpeed = m_SkillRuntime.GetSkillData().m_TurnSpeed;
        param.m_Accuracy = m_SkillRuntime.GetSkillData().m_Accuracy;
        // ⑤ 伤害与范围
        param.m_MaxDamageValue = dmg;
        param.m_DamageRadius = m_SkillRuntime.GetSkillData().m_DamageRadius;
        param.m_MaxShootingRange = m_SkillSys.GetUnitCore().GetBasicSystem().GetWeaponRange(m_SkillRuntime.GetSkillData().m_CommonWeaponData);
        param.m_DamageTimerInterval = m_SkillRuntime.GetSkillData().m_DamageTimerInterval;
        param.m_RandomRotateSpeed = m_SkillRuntime.GetSkillData().m_RandomRotateSpeed;
        param.m_bHitStop = m_SkillRuntime.GetSkillData().m_bHitStop;

        // ⑥ 附属引用
        param.m_Muzzle = m_WeaponSlot.m_MuzzleTransform;
        param.m_Weapon = null;
        param.m_BulletDamageType = m_SkillRuntime.GetSkillData().m_BulletDamageType;
        param.m_BuffData_Skill = m_SkillRuntime.GetSkillData().m_BuffData_Skill;
        //-----------------------------------
        // 初始化子弹
        //-----------------------------------
        bullet.Initialize(param);
    }
}
