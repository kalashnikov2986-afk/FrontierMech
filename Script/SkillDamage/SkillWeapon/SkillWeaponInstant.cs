using UnityEngine;

//-----------------------------------
// SkillWeaponInstant（通用“瞬间子弹”版）
// - 仍然走 Weapon→Projectile→(Damage/Buff/Effect) 统一链路
// - 子弹不移动/不寻的，在 Initialize 后立即对目标或范围生效，然后快速回收
//-----------------------------------
public class SkillWeaponInstant : SkillWeaponBase
{
    private UnitCore m_TargetUnit;
    public SkillWeaponInstant(SkillSystem skillSys, SkillRuntime skill, WeaponSlotEntryTrans weaponSlot)
        : base(skillSys, skill, weaponSlot) { }

    public override SkillWeaponType GetWeaponType()
    {
        return SkillWeaponType.WeaponInstant;
    }
    public override void StartExecuting(UnitCore src, UnitCore target, FiringTime firingTime)
    {
        base.StartExecuting(src, target, firingTime);
        m_TargetUnit = target;
    }
    // 与其它武器一致：枪口固定偏移 + 随机位置抖动
    public override void GetFiringSrcPos(Vector3 targetPosition, int index, FiringTime firingTime, out Vector3 firingSrcPos)
    {
        Vector3 spawnPosition = GetOffsetPositionMuzzle(m_WeaponSlot.m_MuzzleTransform, firingTime, index);
        spawnPosition += GetRandomizedOffsetMuzzle(m_SkillRuntime.GetSkillData().m_MuzzleRandomness);
        firingSrcPos = spawnPosition;
    }

    protected void ApplyInstBuff(UnitCore target)
    {
        //Debug.Log($"ApplyInstBuff {m_SkillRuntime.GetSkillData().name}");
        if (m_SkillRuntime.GetSkillBuffData() != null && target != null)
        {
            BuffSystem buffSystem = target.GetBuffSystem();
            BuffRuntimeBase buffInst = m_SkillRuntime.GetSkillBuffData().CreateRuntime(target, target);
            buffSystem.AddBuff(buffInst);
        }
    }
    public override void Fire(Vector3 firingSrcPos, Vector3 targetPosition, int index, FiringTime firingTime)
    {
        //Debug.Log($"Fire {m_SkillRuntime.GetSkillData().name}");
        //ApplyInstBuff(m_TargetUnit);
        // 方向（用于VFX朝向/表现；逻辑上不会移动）
        Vector3 dir = (targetPosition - firingSrcPos).normalized; ;
        dir = GetOffsetDirectionMuzzle(dir, firingTime, index);
        dir = GetAccuracySphereAngleDeviationMuzzle(dir, m_SkillRuntime.GetSkillData().m_Accuracy);
        Quaternion rot = Quaternion.LookRotation(dir);

        if (m_SkillRuntime.GetSkillData().m_BulletName == "None")
            return;
        // 生成瞬间子弹
        GenericObjectHandle handle = GenericPoolingManager.Instance.GetItem(GenericPoolingManager.GenericType.Projectile, m_SkillRuntime.GetSkillData().m_BulletName);
        if (!handle)
        {
            Debug.LogError("SkillWeaponInstant: bullet prefab not found: " + m_SkillRuntime.GetSkillData().m_BulletName);
            return;
        }
        ProjectileBase proj = handle.GetComponent<ProjectileBase>();
        handle.transform.position = firingSrcPos;
        if (!proj.m_bKeepRotation)
            handle.transform.rotation = rot;
        handle.transform.localScale = Vector3.one * m_SkillRuntime.GetSkillData().m_BulletScale;
        handle.SetActive(true);

        // 受体：有目标就对目标；无的话默认自身（NPC自施法）
        UnitCore receiver = m_SkillRuntime.m_TargetUnit != null ? m_SkillRuntime.m_TargetUnit : m_SkillSys.GetUnitCore();

        // 伤害（保留统一链；若是纯BUFF，Projectile里可忽略/覆盖该数值）
        float dmg = m_SkillSys.GetUnitCore().GetBasicSystem().GetWeaponDamage(m_SkillRuntime.GetSkillData().m_CommonWeaponData);
        if (dmg < 0.01f)
            dmg = 0;
        // ---- ProjectileInitParam（按声明顺序）----
        ProjectileInitParam param = new ProjectileInitParam();
        // ① 基础
        //param.m_ResName = m_SkillRuntime.GetSkillData().m_BulletName;
        param.m_Dealer = m_SkillSys.GetUnitCore();
        param.m_Side = m_SkillSys.GetUnitCore().GetBasicSystem().GetSide();
        // ② 物理（瞬时子弹不移动）
        param.m_InitialDirection = dir;
        param.m_InitialSpeed = 0f;
        param.m_Accelerate = 0f;
        param.m_MaxSpeed = 0f;
        param.m_Gravity = 0;

        // ③ 速度继承策略（A案）
        param.m_bInheritVec = m_SkillRuntime.GetSkillData().m_bInheritVec;
        param.m_InitialVelocity = Vector3.zero;
        // ④ 生命周期/转向
        //    给个极短寿命，或由投射体初始化后立即回收
        param.m_MaxLifeTime = Mathf.Max(0.02f, m_SkillRuntime.GetSkillData().m_MaxLifeTime);
        param.m_TurnSpeed = 0f;
        param.m_Accuracy = m_SkillRuntime.GetSkillData().m_Accuracy;
        // ⑤ 伤害与范围（Projectile中可按用途使用：瞬时点伤/瞬时AOE/仅Buff等）
        param.m_MaxDamageValue = dmg;
        param.m_DamageRadius = m_SkillRuntime.GetSkillData().m_DamageRadius;
        param.m_MaxShootingRange = 0f;
        param.m_DamageTimerInterval = 0f;
        param.m_RandomRotateSpeed = 0f;
        param.m_bHitStop = m_SkillRuntime.GetSkillData().m_bHitStop;
        // ⑥ 附属
        param.m_Muzzle = m_WeaponSlot.m_MuzzleTransform;
        param.m_Weapon = null;
        param.m_BulletDamageType = m_SkillRuntime.GetSkillData().m_BulletDamageType;
        param.m_BuffData_Skill = m_SkillRuntime.GetSkillData().m_BuffData_Skill;
        param.m_TargetUnits.Add(receiver);
        
        if (!proj)
        {
            Debug.LogError("SkillWeaponInstant: prefab has no ProjectileBase. Add your instant projectile script.");
            return;
        }
        proj.Initialize(param);
    }
}


/*
//-----------------------------------
// SkillWeaponInstant
// - 用途：瞬间为“目标或自身”施加 BUFF（无弹道/无碰撞/无爆炸判定）
// - 数据来源：沿用现有“子弹预制”上的 ProjectileBase.m_BuffData 作为 BUFF 配置来源
// - 方向/位置：仍保留与其他武器一致的起点/偏移计算，但 Fire 不生成弹体
//-----------------------------------
public class SkillWeaponInstant : SkillWeaponBase
{
    public SkillWeaponInstant(SkillSystem skillSys, SkillRuntime skill, WeaponSlotEntryTrans weaponSlot)
        : base(skillSys, skill, weaponSlot)
    {
    }

    public override SkillWeaponType GetWeaponType()
    {
        return SkillWeaponType.WeaponInstant;
    }

    // 与其它武器保持一致：支持枪口固定偏移 + 随机位置扩散（尽管本武器不会真的用到弹体）
    public override void GetFiringSrcPos(Vector3 targetPosition, int index, int count, FiringTime firingTime, out Vector3 firingSrcPos)
    {
        // 枪口固定偏移（局部->世界）
        Vector3 spawnPosition = GetOffsetPositionMuzzle(m_MuzzleMain, firingTime, index);
        // 随机位置抖动
        spawnPosition += GetRandomizedOffsetMuzzle(m_SkillRuntime.GetSkillData().m_MuzzleRandomness);
        firingSrcPos = spawnPosition;
    }

    public override void Fire(Vector3 firingSrcPos, Vector3 targetPosition, int index, int count, FiringTime firingTime)
    {
        // 1) 选择受体：有目标则给目标；否则默认给自己（典型的自施法增益）
        UnitCore receiver = m_SkillRuntime.m_TargetUnit != null
            ? m_SkillRuntime.m_TargetUnit
            : m_SkillSys.GetUnitCore();

        if (receiver == null)
        {
            Debug.LogWarning("SkillWeaponInstant: receiver is null.");
            return;
        }

        // 2) 从“子弹预制”里读取 BuffData（不真正发射/不激活弹体）
        //    这样复用你现有“把 BUFF 配在子弹上”的美术与数据工作流，无需改 SkillData 结构。
        BuffData buffData = null;
        GameObject pooled = LevelGenericPoolingManager.Instance.GetItem(m_SkillRuntime.GetSkillData().m_BulletName);
        if (pooled != null)
        {
            // 不激活，避免触发任何特效/生命周期
            bool wasActive = pooled.activeSelf;
            pooled.SetActive(false);

            ProjectileBase proto = pooled.GetComponent<ProjectileBase>();
            if (proto != null)
            {
                buffData = proto.GetComponent<ProjectileBase>().m_BuffData; // 直接取预制上序列化的 BuffData。:contentReference[oaicite:7]{index=7}
            }

            // 立刻回收（我们只是“借壳”读取配置，不用作实体）
            LevelGenericPoolingManager.Instance.RecycleItem(m_SkillRuntime.GetSkillData().m_BulletName, pooled);
        }

        if (buffData == null)
        {
            Debug.LogWarning("SkillWeaponInstant: BuffData not found on bullet prefab: " + m_SkillRuntime.GetSkillData().m_BulletName);
            return;
        }

        // 3) 创建并添加 BUFF（BuffBase / BuffSystem 运行机制见你的实现）
        //    BuffBase 内部支持瞬时或周期（m_Interval==0 则只在 Start/Apply 一次）:contentReference[oaicite:8]{index=8}
        BuffSystem buffSys = receiver.GetSubSystem<BuffSystem>();
        if (buffSys == null)
        {
            Debug.LogWarning("SkillWeaponInstant: receiver has no BuffSystem.");
            return;
        }

        // 由你项目中的 SkillBuff 工具类创建具体 BuffRuntime（与 ProjectileBase 的做法一致）:contentReference[oaicite:9]{index=9}
        BuffBase buff = SkillBuff.CreateBuff(m_SkillSys.GetUnitCore(), receiver, buffData);
        buffSys.AddBuff(buff);

        // 4) 触发技能“发射反馈”（统一风格：SkillRuntime 在开火点前已调用过 m_SkillFireFeedbackCreater）:contentReference[oaicite:10]{index=10}
        //    这里不再生成任何投射物；所有视觉/挂点由 Buff 自身负责（见 BuffBase.StartBuff() 挂载 Feedback）:contentReference[oaicite:11]{index=11}
    }
}
*/