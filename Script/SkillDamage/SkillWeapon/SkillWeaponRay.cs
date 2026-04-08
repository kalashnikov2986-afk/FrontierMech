using UnityEngine;

//-----------------------------------
// SkillWeaponRay
// - 用途：“射线/能量束”类直射武器（本实现仍以 Projectile 表示，可在子弹侧实现“瞬时/短寿命”效果）
// - 流程：
//   GetFiringSrcPos: 枪口固定偏移 + 随机位置抖动
//   Fire: 方向 = muzzle.forward → 固定角偏移 → 精度角度散布（Uniform over cone）→ 生成 Projectile
//-----------------------------------
public class SkillWeaponRay : SkillWeaponBase
{
    public SkillWeaponRay(SkillSystem skillSys, SkillRuntime skill, WeaponSlotEntryTrans weaponSlot)
        : base(skillSys, skill, weaponSlot)
    {
    }

    public override SkillWeaponType GetWeaponType()
    {
        return SkillWeaponType.WeaponRay;
    }

    //-----------------------------------
    // 起点：枪口固定偏移 + 随机位置抖动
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
    // 发射：计算方向 → 生成“射线子弹”
    //-----------------------------------
    public override void Fire(Vector3 firingSrcPos, Vector3 targetPosition, int index, FiringTime firingTime)
    {
        // ① 初始方向：以枪口 forward 为基（更贴近“射线”直射语义）
        Vector3 direction = (targetPosition - firingSrcPos).normalized;

        // ② 固定角度偏移（Yaw/Pitch，来自 FiringTime 配置）
        direction = GetOffsetDirectionMuzzle(direction, firingTime, index);

        // ③ 精度角度散布（Uniform over cone）
        direction = GetAccuracySphereAngleDeviationMuzzle(direction, m_SkillRuntime.GetSkillData().m_Accuracy);

        Quaternion spawnRotation = Quaternion.LookRotation(direction);

        // ④ 生成投射物
        GenericObjectHandle handle = GenericPoolingManager.Instance.GetItem(GenericPoolingManager.GenericType.Projectile, m_SkillRuntime.GetSkillData().m_BulletName);
        if (handle == null)
        {
            Debug.LogError("SkillWeaponRay: bullet prefab not found.");
            return;
        }

        handle.transform.position = firingSrcPos;
        handle.transform.rotation = spawnRotation;
        handle.transform.localScale = Vector3.one * m_SkillRuntime.GetSkillData().m_BulletScale;
        handle.SetActive(true);

        // ⑤ 初始化 Projectile
        ProjectileBase bullet = handle.gameObject.GetComponent<ProjectileBase>();
        Debug.Assert(bullet != null);

        // ⑥ 伤害（基础 → 阵营 → 令牌）
        float dmg = m_SkillSys.GetUnitCore().GetBasicSystem().GetWeaponDamage(m_SkillRuntime.GetSkillData().m_CommonWeaponData);
        // ⑦ ProjectileInitParam —— 按声明顺序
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
        param.m_InitialVelocity = Vector3.zero; // 射线默认不继承位移，是否继承交给子弹内部根据 flag 决定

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
        param.m_Muzzle = m_WeaponSlot.m_MuzzleTransform; // 射线从枪口发射
        param.m_Weapon = null;
        param.m_BulletDamageType = m_SkillRuntime.GetSkillData().m_BulletDamageType;
        param.m_BuffData_Skill = m_SkillRuntime.GetSkillData().m_BuffData_Skill;
        bullet.Initialize(param);
    }
}
