using UnityEngine;

//-----------------------------------
// SkillWeaponVerticalStrike
// - 用途：垂直打击类技能（空袭/雷击/地刺/定点坠落）
// - 逻辑：以“目标地面点”为基准，计算随机/精度偏移 → 贴地 → 按 SpawnOffset
//-----------------------------------
public class SkillWeaponVerticalStrike : SkillWeaponBase
{
    public SkillWeaponVerticalStrike(SkillSystem skillSys, SkillRuntime skill, WeaponSlotEntryTrans weaponSlot)
        : base(skillSys, skill, weaponSlot)
    {
    }
    //-----------------------------------
    // WeaponType（保持兼容旧的枚举值）
    //-----------------------------------
    public override SkillWeaponType GetWeaponType()
    {
        return SkillWeaponType.WeaponVerticalStrike;
    }
    //-----------------------------------
    // 计算发射“起点”（spawnPosition）
    // - 以目标地面点为中心，叠加：固定偏移 → 随机偏移 → 准度偏移 → 贴地
    // - 最终在该点上下按 SpawnOffset 生成投射物
    //-----------------------------------
    public override void GetFiringSrcPos(Vector3 targetPosition, int index, FiringTime firingTime, out Vector3 firingSrcPos)
    {
        m_SkillSys.SetAimAdjustmentAngle(0);

        // 1) 固定偏移（相对射手水平前/右）
        targetPosition = GetGroundOffsetTarget(targetPosition, m_WeaponSlot.m_MuzzleTransform, firingTime, index);

        // 2) 随机偏移（水平圆盘）
        Vector3 randOffset = GetGroundOffsetRandomizedTarget(targetPosition, m_WeaponSlot.m_MuzzleTransform, m_SkillRuntime.GetSkillData().m_MuzzleRandomness);
        targetPosition += randOffset;

        // 3) 准度偏移（把 accuracy 转为“水平散布半径”）
        targetPosition = GetAccuracyGroundOffsetDeviationTarget(
            targetPosition,
            m_SkillRuntime.GetSkillData().m_Accuracy,
            100f // 这里保留你之前的半径语义，若改为“角精度→距离换算”，可替换为前面建议的方法
        );

        // 4) 贴地（落点是地表）
        targetPosition = Utility.GetGroundPosRaycast(targetPosition, targetPosition);

        // 5) 垂直生成起点（上/下）
        float spawnOffset = m_SkillRuntime.GetSkillData().m_SpawnHeightOffset;
        Vector3 spawnPosition = targetPosition + new Vector3(0f, spawnOffset, 0f);

        firingSrcPos = spawnPosition;
    }

    //-----------------------------------
    // 生成投射物（方向固定 Up/Down）
    //-----------------------------------
    public override void Fire(Vector3 firingSrcPos, Vector3 targetPosition, int index, FiringTime firingTime)
    {
        // 方向：SpawnOffset>0 → 从上往下；≤0 → 从下往上
        Vector3 dir = (m_SkillRuntime.GetSkillData().m_SpawnHeightOffset > 0f) ? Vector3.down : Vector3.up;
        Quaternion spawnRotation = Quaternion.LookRotation(dir);

        float warningTime = Mathf.Abs(targetPosition.y - firingSrcPos.y) / m_SkillRuntime.GetSkillData().m_Speed;

        // 攻击目标预警
        if (m_SkillRuntime.GetSkillData().m_SkillWarning.m_WarningType == SkillWarningCreater.SkillWarningType.Dest)
        {
            m_SkillRuntime.GetSkillData().m_SkillWarning.CreateWarning(m_SkillSys.GetUnitCore(), null, targetPosition, warningTime, null);
        }
        //-----------------------------------
        // 生成投射物
        //-----------------------------------
        GenericObjectHandle handle = GenericPoolingManager.Instance.GetItem(GenericPoolingManager.GenericType.Projectile, m_SkillRuntime.GetSkillData().m_BulletName);
        if (handle == null)
        {
            Debug.LogError("SkillWeaponVerticalStrike: bullet prefab not found.");
            return;
        }

        handle.transform.position = firingSrcPos;
        
        Debug.Log(handle.transform.up);
        handle.transform.localScale = Vector3.one * m_SkillRuntime.GetSkillData().m_BulletScale;
        handle.SetActive(true);

        ProjectileBase bullet = handle.GetComponent<ProjectileBase>();
        Debug.Assert(bullet != null);
        if(!bullet.m_bKeepRotation)
            handle.transform.rotation = spawnRotation;
        // 伤害
        float dmg = m_SkillSys.GetUnitCore().GetBasicSystem().GetWeaponDamage(m_SkillRuntime.GetSkillData().m_CommonWeaponData);

        // ProjectileInitParam（按声明顺序赋值）
        ProjectileInitParam param = new ProjectileInitParam();

        // ① 基础信息
        //param.m_ResName = m_SkillRuntime.GetSkillData().m_BulletName;
        param.m_Dealer = m_SkillSys.GetUnitCore();
        param.m_Side = m_SkillSys.GetUnitCore().GetBasicSystem().GetSide();

        // ② 初始物理信息
        param.m_InitialDirection = dir;
        param.m_InitialSpeed = m_SkillRuntime.GetSkillData().m_Speed;
        param.m_Accelerate = m_SkillRuntime.GetSkillData().m_Accelerate;
        param.m_MaxSpeed = m_SkillRuntime.GetSkillData().m_MaxSpeed;
        param.m_Gravity = m_SkillRuntime.GetSkillData().m_Gravity;

        // ③ 速度继承
        param.m_bInheritVec = m_SkillRuntime.GetSkillData().m_bInheritVec;
        param.m_InitialVelocity = Vector3.zero; // 如需继承载具速度，在此注入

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
        param.m_Muzzle = null; // 非枪口发射
        param.m_Weapon = null;
        param.m_BulletDamageType = m_SkillRuntime.GetSkillData().m_BulletDamageType;
        param.m_BuffData_Skill = m_SkillRuntime.GetSkillData().m_BuffData_Skill;
        // 初始化
        bullet.Initialize(param);
    }
}
