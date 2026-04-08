using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// SkillWeaponRayContinuous
// - 用途：持续性射线/光束（Beam），但指向的是“目标的延迟位置”
// - 区别于 RayContinuous：
//   * 这里每帧获取 delayPos（GetTargetDelayPos(delayTime)）并同步给 Projectile
//   * 初次发射时也朝向 delayPos（更贴合表现），随后由 Projectile 端持续追踪这个滞后点
//-----------------------------------
public class SkillWeaponRayContinuous : SkillWeaponBase
{
    protected List<ProjectileRayContinuous> m_ProjectileRayDelays;

    public SkillWeaponRayContinuous(SkillSystem skillSys, SkillRuntime skill, WeaponSlotEntryTrans weaponSlot)
        : base(skillSys, skill, weaponSlot)
    {
    }

    public override SkillWeaponType GetWeaponType()
    {
        return SkillWeaponType.WeaponRayContinuous;
    }

    //-----------------------------------
    // 开始执行：初始化容器
    //-----------------------------------
    public override void StartExecuting(UnitCore src, UnitCore target, FiringTime firingTime)
    {
        if (m_ProjectileRayDelays != null) m_ProjectileRayDelays.Clear();
        else m_ProjectileRayDelays = new List<ProjectileRayContinuous>();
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
    // 发射：初始方向朝向“延迟目标点” → 生成持续性射线
    //-----------------------------------
    public override void Fire(Vector3 firingSrcPos, Vector3 targetPosition, int index, FiringTime firingTime)
    {
        // ① 取延迟目标点（首帧朝向该点）
        float delayTime = m_SkillRuntime.GetSkillData().m_TargetDelayTime;
        Vector3 delayPos = m_SkillRuntime.GetTargetPosVariation(delayTime);

        // ② 初始方向：优先 (delayPos - firingSrcPos)，兜底用 muzzle.forward
        Vector3 baseDir = (delayPos - firingSrcPos);
        Vector3 direction = (targetPosition - firingSrcPos).normalized;

        // ③ 固定角度偏移（Yaw/Pitch，来自 FiringTime 配置）
        direction = GetOffsetDirectionMuzzle(direction, firingTime, index);

        // ④ 精度角度散布（Uniform over cone）
        direction = GetAccuracySphereAngleDeviationMuzzle(direction, m_SkillRuntime.GetSkillData().m_Accuracy);

        Quaternion spawnRotation = Quaternion.LookRotation(direction);

        // ⑤ 生成投射物（持续光束）
        GenericObjectHandle handle = GenericPoolingManager.Instance.GetItem(GenericPoolingManager.GenericType.Projectile, m_SkillRuntime.GetSkillData().m_BulletName);
        if (handle == null)
        {
            Debug.LogError("SkillWeaponRayContinuous: bullet prefab not found.");
            return;
        }

        handle.transform.position = firingSrcPos;
        handle.transform.rotation = spawnRotation;
        handle.transform.localScale = Vector3.one * m_SkillRuntime.GetSkillData().m_BulletScale;
        handle.SetActive(true);

        // ⑥ 初始化 Projectile
        ProjectileBase projBase = handle.GetComponent<ProjectileBase>();
        Debug.Assert(projBase != null);

        // ⑦ 伤害（基础 → 阵营 → 令牌）
        float dmg = m_SkillSys.GetUnitCore().GetBasicSystem().GetWeaponDamage(m_SkillRuntime.GetSkillData().m_CommonWeaponData);
        //-----------------------------------
        // ⑧ ProjectileInitParam —— 按声明顺序
        //-----------------------------------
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
        param.m_InitialVelocity = Vector3.zero; // 持续光束一般不继承；是否继承交由 Projectile 根据 flag 处理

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
        param.m_Muzzle = m_WeaponSlot.m_MuzzleTransform; // 光束从枪口发出
        param.m_Weapon = null;
        param.m_BulletDamageType = m_SkillRuntime.GetSkillData().m_BulletDamageType;
        param.m_BuffData_Skill = m_SkillRuntime.GetSkillData().m_BuffData_Skill;
        projBase.Initialize(param);

        // ⑨ 仅当是“可延迟跟踪”的 Projectile 时，加入列表并推送初始滞后点
        ProjectileRayContinuous prcd = projBase as ProjectileRayContinuous;
        if (prcd != null)
        {
            prcd.UpdateTargetPos(delayPos);
            if (m_ProjectileRayDelays == null) m_ProjectileRayDelays = new List<ProjectileRayContinuous>();
            m_ProjectileRayDelays.Add(prcd);
        }
        else
        {
            // 若预制并不是期望的类型，给出提示方便排查
            Debug.LogWarning("SkillWeaponRayContinuous: projectile is not ProjectileRayContinuousDelay.");
        }
    }

    //-----------------------------------
    // 每帧：把新的“滞后目标点”同步给活跃的光束
    //-----------------------------------
    public override void Update()
    {
        if (m_ProjectileRayDelays == null || m_ProjectileRayDelays.Count == 0) return;

        float delayTime = m_SkillRuntime.GetSkillData().m_TargetDelayTime;
        Vector3 delayPos = m_SkillRuntime.GetTargetPosVariation(delayTime);

        for (int i = m_ProjectileRayDelays.Count - 1; i >= 0; --i)
        {
            ProjectileRayContinuous p = m_ProjectileRayDelays[i];
            if (p == null)
            {
                m_ProjectileRayDelays.RemoveAt(i);
                continue;
            }
            p.UpdateTargetPos(delayPos);
        }
    }

    //-----------------------------------
    // 停止时清理列表（可选）
    //-----------------------------------
    public override void OnStop()
    {
        if (m_ProjectileRayDelays != null) m_ProjectileRayDelays.Clear();
    }
}
