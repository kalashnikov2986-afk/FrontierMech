using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// SkillWeaponMissile
// - 用途：可制导/寻的导弹武器（初速朝向枪口 forward，可在 Projectile 内实现寻的/转向）
// - 流程：
//   GetFiringSrcPos: 枪口固定偏移 + 随机位置抖动 → spawnPosition
//   Fire: 选择子目标(DamageTarget) → 方向 = forward → 固定角度偏移 → 精度角度散布
//         生成投射物 → ProjectileInitParam（按声明顺序）→ missile.SetTarget(...)
//-----------------------------------
public class SkillWeaponMissile : SkillWeaponBase
{
    public SkillWeaponMissile(SkillSystem skillSys, SkillRuntime skill, WeaponSlotEntryTrans weaponSlot)
        : base(skillSys, skill, weaponSlot)
    {
    }

    public override SkillWeaponType GetWeaponType()
    {
        return SkillWeaponType.WeaponMissile;
    }

    //-----------------------------------
    // 开火源位置
    //-----------------------------------
    public override void GetFiringSrcPos(Vector3 targetPosition, int index, FiringTime firingTime, out Vector3 firingSrcPos)
    {
        m_SkillSys.SetAimAdjustmentAngle(0);

        // ① 枪口固定偏移（局部→世界）
        Vector3 spawnPosition = GetOffsetPositionMuzzle(m_WeaponSlot.m_MuzzleTransform, firingTime, index);

        // ② 枪口随机位置抖动（各向同性半径；如需各向异性可换局部XYZ方案）
        Vector3 randomOffset = GetRandomizedOffsetMuzzle(m_SkillRuntime.GetSkillData().m_MuzzleRandomness);
        spawnPosition += randomOffset;

        firingSrcPos = spawnPosition;
    }

    //-----------------------------------
    // 发射（选择子目标 → 计算方向 → 生成导弹）
    //-----------------------------------
    public override void Fire(Vector3 firingSrcPos, Vector3 targetPosition, int index, FiringTime firingTime)
    {
        // ① 选择 DamageTarget（若无目标则不发射）
        DamageTarget chosen = ChooseRandomDamageTarget();
        if (chosen == null)
        {
            return;
        }

        // ② 初始方向：从枪口 forward 出发 → 固定角度偏移 → 精度角度散布
        Vector3 direction = (targetPosition - firingSrcPos).normalized;

        direction = GetOffsetDirectionMuzzle(direction, firingTime, index);
        direction = GetAccuracySphereAngleDeviationMuzzle(direction, m_SkillRuntime.GetSkillData().m_Accuracy);
        Quaternion spawnRotation = Quaternion.LookRotation(direction);

        // ③ 生成投射物
        GenericObjectHandle handle = GenericPoolingManager.Instance.GetItem(GenericPoolingManager.GenericType.Projectile, m_SkillRuntime.GetSkillData().m_BulletName);
        if (handle == null)
        {
            Debug.LogError("SkillWeaponMissile: bullet prefab not found.");
            return;
        }

        handle.transform.position = firingSrcPos;
        //handle.transform.rotation = spawnRotation;
        handle.transform.localScale = Vector3.one * m_SkillRuntime.GetSkillData().m_BulletScale;
        handle.SetActive(true);

        // ④ 初始化导弹（ProjectileBase）
        ProjectileBase missile = handle.GetComponent<ProjectileBase>();
        if (!missile.m_bKeepRotation)
            handle.transform.rotation = spawnRotation;
        Debug.Assert(missile != null);

        // ⑤ 伤害计算（基础攻击 → 阵营修正 → 令牌修正）
        float dmg = m_SkillSys.GetUnitCore().GetBasicSystem().GetWeaponDamage(m_SkillRuntime.GetSkillData().m_CommonWeaponData);

        // ⑥ ProjectileInitParam —— 按声明顺序赋值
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

        // ③ 速度继承策略（统一 A 案）
        param.m_bInheritVec = m_SkillRuntime.GetSkillData().m_bInheritVec;
        param.m_InitialVelocity = Vector3.zero; // 继承由 Projectile 在 Initialize 内根据 flag 自行取 Dealer 速度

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
        param.m_Muzzle = m_WeaponSlot.m_MuzzleTransform; // 导弹从枪口发射
        param.m_Weapon = null;
        param.m_BulletDamageType = m_SkillRuntime.GetSkillData().m_BulletDamageType;
        param.m_BuffData_Skill = m_SkillRuntime.GetSkillData().m_BuffData_Skill;
        // ⑦ 初始化 & 设定导引目标（仍用子弹端的寻的逻辑）
        missile.Initialize(param);

        UnitCore subTargetCore = chosen.GetUnitCore();
        if (subTargetCore != null)
        {
            missile.SetTarget(subTargetCore.GetCenterTransform());
        }
    }

    //-----------------------------------
    // 随机选择当前 AI 目标的一个 DamageTarget
    //-----------------------------------
    private DamageTarget ChooseRandomDamageTarget()
    {
        UnitCore target = m_SkillSys.GetUnitCore().GetPawnAISystem().GetCurTarget();
        if (target == null) return null;

        List<DamageTarget> dts = target.GetCombatSystem().GetDamageTargets();
        if (dts == null || dts.Count == 0) return null;

        int randomIndex = Random.Range(0, dts.Count);
        return dts[randomIndex];
    }
}
