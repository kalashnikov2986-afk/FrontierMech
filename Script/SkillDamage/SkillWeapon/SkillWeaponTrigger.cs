using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// SkillWeaponTrigger (重构版)
// - 用途：近战/触发器型武器 —— 生成一个 Trigger（HitBox）对象。
// - 场景：近战挥砍（绑定在武器骨骼）、武器挂点火焰（持续绑定）、霰弹（瞬时锥形判定）等。
//-----------------------------------
public class SkillWeaponTrigger : SkillWeaponBase
{
    public SkillWeaponTrigger(SkillSystem skillSys, SkillRuntime skill, WeaponSlotEntryTrans weaponSlot)
        : base(skillSys, skill, weaponSlot)
    {
    }

    public override SkillWeaponType GetWeaponType()
    {
        return SkillWeaponType.WeaponTrigger;
    }

    //-----------------------------------
    // 起点：枪口固定偏移 + 随机位置抖动
    //-----------------------------------
    public override void GetFiringSrcPos(Vector3 targetPosition, int index, FiringTime firingTime, out Vector3 firingSrcPos)
    {
        // 与其他武器保持一致：用于可能的武器偏移与抖动（骨骼绑定时，firingSrcPos 仍是世界位置基准）
        Vector3 spawnPosition = GetOffsetPositionMuzzle(m_WeaponSlot.m_MuzzleTransform, firingTime, index);
        Vector3 randomOffset = GetRandomizedOffsetMuzzle(m_SkillRuntime.GetSkillData().m_MuzzleRandomness);
        spawnPosition += randomOffset;
        firingSrcPos = spawnPosition;
    }

    //-----------------------------------
    // 发射：生成 Trigger 型 Projectile 并传递“绑定/形状/持续/锥形”等字段
    //-----------------------------------
    public override void Fire(Vector3 firingSrcPos, Vector3 targetPosition, int index, FiringTime firingTime)
    {
        // 初始朝向（通常近战以武器朝向为准；若想要指向 targetPosition 可改为 (targetPosition - firingSrcPos).normalized）
        Vector3 direction = (targetPosition - firingSrcPos).normalized;

        // 也可以对方向应用固定偏移或精度散布（根据需要）
        direction = GetOffsetDirectionMuzzle(direction, firingTime, index);
        direction = GetAccuracySphereAngleDeviationMuzzle(direction, m_SkillRuntime.GetSkillData().m_Accuracy);

        Quaternion spawnRotation = Quaternion.LookRotation(direction);

        GenericObjectHandle handle = GenericPoolingManager.Instance.GetItem(GenericPoolingManager.GenericType.Projectile, m_SkillRuntime.GetSkillData().m_BulletName);
        if (handle == null)
        {
            Debug.LogError("SkillWeaponTrigger: prefab not found: " + m_SkillRuntime.GetSkillData().m_BulletName);
            return;
        }

        // 设置位置/旋转/缩放
        handle.transform.position = firingSrcPos;
        //handle.transform.rotation = spawnRotation;
        handle.transform.localScale = Vector3.one * m_SkillRuntime.GetSkillData().m_BulletScale;
        handle.SetActive(true);

        // 初始化 projectile（形状触发物）
        ProjectileBase proj = handle.GetComponent<ProjectileBase>();
        if (!proj.m_bKeepRotation)
            handle.transform.rotation = spawnRotation;
        if (proj == null)
        {
            Debug.LogWarning("SkillWeaponTrigger: prefab has no ProjectileBase component.");
            return;
        }

        // 伤害计算（基础攻击 → 阵营修正 → 令牌修正）
        float dmg = m_SkillSys.GetUnitCore().GetBasicSystem().GetWeaponDamage(m_SkillRuntime.GetSkillData().m_CommonWeaponData);
        // --------- 按 ProjectileInitParam 声明顺序赋值 ---------
        ProjectileInitParam param = new ProjectileInitParam();

        // 1) 基础信息
        //param.m_ResName = m_SkillRuntime.GetSkillData().m_BulletName;
        param.m_Dealer = m_SkillSys.GetUnitCore();
        param.m_Side = m_SkillSys.GetUnitCore().GetBasicSystem().GetSide();

        // 2) 初始物理信息
        param.m_InitialDirection = direction;
        param.m_InitialSpeed = m_SkillRuntime.GetSkillData().m_Speed; // 对于 Trigger 通常无用，但仍保留
        param.m_Accelerate = m_SkillRuntime.GetSkillData().m_Accelerate;
        param.m_MaxSpeed = m_SkillRuntime.GetSkillData().m_MaxSpeed;
        param.m_Gravity = m_SkillRuntime.GetSkillData().m_Gravity;

        // 3) 速度继承策略（A 案）
        param.m_bInheritVec = m_SkillRuntime.GetSkillData().m_bInheritVec;
        param.m_InitialVelocity = Vector3.zero;

        // 4) 生命周期与转向
        param.m_MaxLifeTime = m_SkillRuntime.GetSkillData().m_MaxLifeTime;
        param.m_TurnSpeed = m_SkillRuntime.GetSkillData().m_TurnSpeed;
        param.m_Accuracy = m_SkillRuntime.GetSkillData().m_Accuracy;

        // 5) 伤害与范围
        param.m_MaxDamageValue = dmg;
        param.m_DamageRadius = m_SkillRuntime.GetSkillData().m_DamageRadius;
        param.m_MaxShootingRange = m_SkillSys.GetUnitCore().GetBasicSystem().GetWeaponRange(m_SkillRuntime.GetSkillData().m_CommonWeaponData);
        param.m_DamageTimerInterval = m_SkillRuntime.GetSkillData().m_DamageTimerInterval;
        param.m_RandomRotateSpeed = m_SkillRuntime.GetSkillData().m_RandomRotateSpeed;
        param.m_bHitStop = m_SkillRuntime.GetSkillData().m_bHitStop;

        // 6) 附属引用
        param.m_Muzzle = m_WeaponSlot.m_MuzzleTransform;
        param.m_Weapon = null;
        param.m_BulletDamageType = m_SkillRuntime.GetSkillData().m_BulletDamageType;
        param.m_BuffData_Skill = m_SkillRuntime.GetSkillData().m_BuffData_Skill;
        proj.Initialize(param);
    }
}
