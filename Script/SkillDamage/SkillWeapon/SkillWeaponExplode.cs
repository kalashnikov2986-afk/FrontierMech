using UnityEngine;

//-----------------------------------
// SkillWeaponExplode
// - 用途：自爆类武器（以施放者为中心生成爆炸型投射物/范围伤害）
//-----------------------------------
public class SkillWeaponExplode : SkillWeaponBase
{
    public SkillWeaponExplode(SkillSystem skillSys, SkillRuntime skill, WeaponSlotEntryTrans weaponSlot)
        : base(skillSys, skill, weaponSlot)
    {
    }

    public override SkillWeaponType GetWeaponType()
    {
        return SkillWeaponType.WeaponExplode;
    }

    //-----------------------------------
    // 计算开火源位置（与 Straight 同风格）
    //-----------------------------------
    public override void GetFiringSrcPos(Vector3 targetPosition, int index, FiringTime firingTime, out Vector3 firingSrcPos)
    {
        m_SkillSys.SetAimAdjustmentAngle(0);

        // ① 枪口固定偏移（局部→世界）
        Vector3 spawnPosition = GetOffsetPositionMuzzle(m_WeaponSlot.m_MuzzleTransform, firingTime, index);

        // ② 枪口随机位置抖动（各向同性半径；如需各向异性可替换为局部XYZ方案）
        Vector3 randomOffset = GetRandomizedOffsetMuzzle(m_SkillRuntime.GetSkillData().m_MuzzleRandomness);
        spawnPosition += randomOffset;

        firingSrcPos = spawnPosition;
    }

    //-----------------------------------
    // 发射：生成爆炸投射物 → 施放者死亡
    //-----------------------------------
    public override void Fire(Vector3 firingSrcPos, Vector3 targetPosition, int index, FiringTime firingTime)
    {
        // 方向计算（与 Straight 对齐；用于需要方向的投射物/碎片系统）
        Vector3 direction = (targetPosition - firingSrcPos).normalized;
        direction = GetOffsetDirectionMuzzle(direction, firingTime, index);
        direction = GetAccuracySphereAngleDeviationMuzzle(direction, m_SkillRuntime.GetSkillData().m_Accuracy);

        // 自爆多为径向效果 → 旧逻辑使用 identity，这里延续
        Quaternion spawnRotation = Quaternion.identity;

        //-----------------------------------
        // 生成投射物
        //-----------------------------------
        GenericObjectHandle handle = GenericPoolingManager.Instance.GetItem(GenericPoolingManager.GenericType.Projectile, m_SkillRuntime.GetSkillData().m_BulletName);
        if (handle == null)
        {
            Debug.LogError("SkillWeaponExplode: bullet prefab not found.");
            // 自爆技能一般仍应进入死亡流程；如需“未生成即取消自爆”，这里可早退不死
            m_SkillSys.GetUnitCore().GetBasicSystem().Dead(true, false);
            return;
        }

        handle.transform.position = firingSrcPos;
        //handle.transform.rotation = spawnRotation;
        handle.transform.localScale = Vector3.one * m_SkillRuntime.GetSkillData().m_BulletScale;
        handle.SetActive(true);

        // 自定义重力（多数爆炸体不受重力影响；保留兼容性）
        ProjectileBase bullet = handle.GetComponent<ProjectileBase>();
        if (!bullet.m_bKeepRotation)
            handle.transform.rotation = spawnRotation;
        Debug.Assert(bullet != null);

        // 伤害计算
        float dmg = m_SkillSys.GetUnitCore().GetBasicSystem().GetWeaponDamage(m_SkillRuntime.GetSkillData().m_CommonWeaponData);
        // ProjectileInitParam —— 按声明顺序赋值
        ProjectileInitParam param = new ProjectileInitParam();

        // ① 基础信息
        //param.m_ResName = m_SkillRuntime.GetSkillData().m_BulletName;
        param.m_Dealer = m_SkillSys.GetUnitCore();
        param.m_Side = m_SkillSys.GetUnitCore().GetBasicSystem().GetSide();

        // ② 初始物理信息（方向对圆形爆炸通常无关，但保留）
        param.m_InitialDirection = direction;
        param.m_InitialSpeed = m_SkillRuntime.GetSkillData().m_Speed;
        param.m_Accelerate = m_SkillRuntime.GetSkillData().m_Accelerate;
        param.m_MaxSpeed = m_SkillRuntime.GetSkillData().m_MaxSpeed;
        param.m_Gravity = m_SkillRuntime.GetSkillData().m_Gravity;

        // ③ 速度继承（自爆多为原地效果，这里保持为零；若希望继承载具速度，可改）
        param.m_bInheritVec = m_SkillRuntime.GetSkillData().m_bInheritVec;
        param.m_InitialVelocity = Vector3.zero; // 或 m_SkillSys.GetUnitCore().GetVelocity()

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
        param.m_Muzzle = m_SkillSys.GetUnitCore().transform; // 旧逻辑如此：自爆以自身作为“枪口”
        param.m_Weapon = null;
        param.m_BulletDamageType = m_SkillRuntime.GetSkillData().m_BulletDamageType;
        param.m_BuffData_Skill = m_SkillRuntime.GetSkillData().m_BuffData_Skill;
        // 初始化投射物
        bullet.Initialize(param);
        // 自爆者死亡（沿用旧行为）
        m_SkillSys.GetUnitCore().GetBasicSystem().Dead(true, false);
    }
}
