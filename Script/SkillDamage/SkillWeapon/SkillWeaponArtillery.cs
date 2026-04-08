using UnityEngine;

//-----------------------------------
// SkillWeaponArtillery
// - 用途：抛射类直射武器（弧线弹道、炮击/迫击）
// - 流程：
//   GetFiringSrcPos: 以枪口为基，应用固定/随机位置偏移，得到 spawnPosition
//   Fire:   目标落点 = 固定偏移 → 精度偏移 → 贴地
//           命中时长 = 水平距离 / 初速 * ArcScale
//           AimBallisticStatic 求解方向与初速（近似）→ 生成投射物
//-----------------------------------
public class SkillWeaponArtillery : SkillWeaponBase
{
    public SkillWeaponArtillery(SkillSystem skillSys, SkillRuntime skill, WeaponSlotEntryTrans weaponSlot)
        : base(skillSys, skill, weaponSlot)
    {
    }

    public override SkillWeaponType GetWeaponType()
    {
        return SkillWeaponType.WeaponArtillery;
    }

    //-----------------------------------
    // 开火源位置（枪口为基）
    //-----------------------------------
    public override void GetFiringSrcPos(Vector3 targetPosition, int index, FiringTime firingTime, out Vector3 firingSrcPos)
    {
        m_SkillSys.SetAimAdjustmentAngle(0);

        // ① 枪口固定偏移（局部→世界）
        Vector3 spawnPosition = GetOffsetPositionMuzzle(m_WeaponSlot.m_MuzzleTransform, firingTime, index);

        // ② 枪口随机位置抖动（各向同性半径；如需各向异性可改为局部XYZ权重版）
        Vector3 randomOffset = GetRandomizedOffsetMuzzle(m_SkillRuntime.GetSkillData().m_MuzzleRandomness);
        spawnPosition += randomOffset;

        firingSrcPos = spawnPosition;
    }

    //-----------------------------------
    // 发射（抛射解算 + 生成子弹）
    //-----------------------------------
    public override void Fire(Vector3 firingSrcPos, Vector3 targetPosition, int index, FiringTime firingTime)
    {
        // ① 目标落点：固定偏移（相对射手水平前/右）
        targetPosition = GetGroundOffsetTarget(targetPosition, m_WeaponSlot.m_MuzzleTransform, firingTime, index);

        // ② 目标落点：精度偏移（水平面分布；可改为角精度→距离换算方案）
        targetPosition = GetAccuracyGroundOffsetDeviationTarget(
            targetPosition,
            m_SkillRuntime.GetSkillData().m_Accuracy,
            100f // 如需角精度，可用 tan(spread)*distance 的方式替换
        );

        // ③ 贴地（落在地表）
        targetPosition = Utility.GetGroundPosRaycast(targetPosition, targetPosition);

        // ④ 命中时间与抛射解算（静态近似）
        float initialSpeed = m_SkillRuntime.GetSkillData().m_Speed;
        float distPlane = Utility.PlaneDistance(targetPosition, firingSrcPos);        // 水平距离
        float hitTime = distPlane / Mathf.Max(0.0001f, initialSpeed) * m_SkillRuntime.GetSkillData().m_ArcScale;

        Vector3 aimDirection = AimBallisticStatic(
            firingSrcPos,
            ref targetPosition,
            m_SkillRuntime.GetSkillData().m_Accuracy,
            m_SkillRuntime.GetSkillData().m_Gravity,
            hitTime,
            out initialSpeed
        );

        // ⑤ 瞄准反馈（让载具武器俯仰与抛射方向一致）
        Quaternion spawnRotation = Quaternion.LookRotation(aimDirection);
        float pitchAngle = Utility.GetLocalPitch(spawnRotation);
        m_SkillSys.SetAimAdjustmentAngle(pitchAngle);

        // ⑥ 预警（如使用统一的 SkillWarning 配置，保持与 VerticalStrike 一致）
        if (m_SkillRuntime.GetSkillData().m_SkillWarning.m_WarningType == SkillWarningCreater.SkillWarningType.Dest)
        {
            m_SkillRuntime.GetSkillData().m_SkillWarning.CreateWarning(m_SkillSys.GetUnitCore(), null, targetPosition, hitTime, null);
        }

        // ⑦ 生成子弹
        GenericObjectHandle handle = GenericPoolingManager.Instance.GetItem(GenericPoolingManager.GenericType.Projectile, m_SkillRuntime.GetSkillData().m_BulletName);
        if (handle == null)
        {
            Debug.LogError("SkillWeaponArtillery: bullet prefab not found.");
            return;
        }

        handle.transform.position = firingSrcPos;
        //handle.transform.rotation = spawnRotation;
        handle.transform.localScale = Vector3.one * m_SkillRuntime.GetSkillData().m_BulletScale;
        handle.SetActive(true);

        // 自定义重力
        ProjectileBase bullet = handle.GetComponent<ProjectileBase>();
        if (!bullet.m_bKeepRotation)
            handle.transform.rotation = spawnRotation;
        Debug.Assert(bullet != null);
        // ⑧ 伤害（含队友阵营与令牌修正）
        float dmg = m_SkillSys.GetUnitCore().GetBasicSystem().GetWeaponDamage(m_SkillRuntime.GetSkillData().m_CommonWeaponData);

        // ⑨ ProjectileInitParam（严格按声明顺序赋值）
        ProjectileInitParam param = new ProjectileInitParam();

        // ① 基础信息
        //param.m_ResName = m_SkillRuntime.GetSkillData().m_BulletName;
        param.m_Dealer = m_SkillSys.GetUnitCore();
        param.m_Side = m_SkillSys.GetUnitCore().GetBasicSystem().GetSide();

        // ② 初始物理信息（抛射方向与初速取静态解算结果）
        param.m_InitialDirection = aimDirection;
        param.m_InitialSpeed = initialSpeed;
        param.m_Accelerate = m_SkillRuntime.GetSkillData().m_Accelerate;
        param.m_MaxSpeed = m_SkillRuntime.GetSkillData().m_MaxSpeed;
        param.m_Gravity = m_SkillRuntime.GetSkillData().m_Gravity;
        
        // ③ 初始速度继承（抛射更贴近载具运动；脚本内部也可再根据 m_bInheritVec 判断）
        param.m_bInheritVec = m_SkillRuntime.GetSkillData().m_bInheritVec;
        param.m_InitialVelocity = Vector3.zero;// = m_SkillSys.GetUnitCore().GetVelocity();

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
        param.m_bHitStop = m_SkillRuntime.GetSkillData().m_bHitStop; // 若字段名为 m_bHitStop，请改回；此处按你当前命名为准

        // ⑥ 附属引用
        param.m_Muzzle = m_WeaponSlot.m_MuzzleTransform;
        param.m_Weapon = null;
        param.m_BulletDamageType = m_SkillRuntime.GetSkillData().m_BulletDamageType;
        param.m_BuffData_Skill = m_SkillRuntime.GetSkillData().m_BuffData_Skill;
        // ⑩ 初始化
        bullet.Initialize(param);
    }
}
