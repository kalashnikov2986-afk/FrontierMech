using UnityEngine;
using System.Collections.Generic;

//-----------------------------------
// FireBulletFeedback
// - 通用反馈系统中的“发射子弹”反馈：在播放反馈时，从当前位置/给定点朝前/给定方向发射一个投射物
// - 依赖：FeedbackBase/FeedbackPlayer（参数传递）、GenericPoolingManager（对象池）、ProjectileBase（子弹逻辑）
// - 统一化：
//   * 精度扰动：SkillWeaponBase.GetAccuracySphereAngleDeviationMuzzle（与武器一致）
//   * 对象池：使用 GenericObjectHandle
//   * 初始化：严格按 ProjectileInitParam 声明顺序，new 后逐一设置
//-----------------------------------
public class FireBulletFeedback : FeedbackBase
{
    [GenericObjectDropdown(GenericPoolingManager.GenericType.Projectile)]
    [SerializeField] private string m_BulletName = "";

    [Header("物理")]
    [SerializeField] private float m_Speed = 30f;              // 初速度
    [SerializeField] private float m_MaxLifeTime = 5f;         // 生命周期(秒)
    [SerializeField] private float m_Gravity = 0f;             // 重力加速度(0 = 关闭)
    [SerializeField] private float m_TurnSpeed = 0f;           // 转向速度(反馈弹默认0)
    [SerializeField] private float m_Accelerate = 0f;          // 加速度(可为负)

    [Header("外观/命中")]
    [SerializeField] private float m_Scale = 1.0f;             // 缩放
    [SerializeField, Range(0f, 1f)] private float m_Accuracy = 1.0f; // [0,1] 精度（1=无散布）
    [SerializeField] private float m_Damage = 10f;             // 直伤
    [SerializeField] private float m_DamageRadius = 0f;        // 伤害半径（0=单体）
    [SerializeField] private float m_RandomRotateSpeed = 0f;   // 随机自旋(可选)
    [SerializeField] private bool m_bHitStop = false;          // 命中停顿(可选)

    [Header("可选：最大射程/伤害计时间隔")]
    [SerializeField] private float m_MaxShootingRange = 999f;  // 默认大射程，由寿命限制
    [SerializeField] private float m_DamageTimerInterval = Mathf.Infinity; // 持续伤害定时器(默认无)

    public override FeedbackType GetFeedbackType()
    {
        return FeedbackType.VFXFeedback;
    }

    //-----------------------------------
    // 生命周期：播放开始
    //-----------------------------------
    public override void StartFeedback()
    {
        base.StartFeedback();
        FireBulletOnce();
    }

    //-----------------------------------
    // 发射一次
    //-----------------------------------
    private void FireBulletOnce()
    {
        // ① 参数校验
        if (string.IsNullOrEmpty(m_BulletName) || m_BulletName == "None")
        {
            Debug.LogError("FireBulletFeedback: m_BulletName is empty.");
            return;
        }

        // ② 计算发射点/方向（尊重 FeedbackBase 的开关与参数）
        Vector3 firePos = transform.position;
        Vector3 fireDir = transform.forward;

        if (m_bUsePoint && m_FeedbackParams != null && m_FeedbackParams.m_bHasPoint)
        {
            firePos = m_FeedbackParams.m_Point;
        }
        if (m_bUseShooterToTargetDirection && m_FeedbackParams != null && m_FeedbackParams.m_bDirection)
        {
            fireDir = m_FeedbackParams.m_ShooterToTargetDirection;
        }

        // ③ 应用精度角度散布（与武器体系一致）
        fireDir = SkillWeaponBase.GetAccuracySphereAngleDeviationMuzzle(fireDir, m_Accuracy);
        if (fireDir == Vector3.zero) fireDir = transform.forward;

        // ④ 从对象池取弹体
        GenericObjectHandle handle = GenericPoolingManager.Instance.GetItem(GenericPoolingManager.GenericType.Projectile, m_BulletName);
        if (handle == null)
        {
            Debug.LogError($"FireBulletFeedback: bullet prefab '{m_BulletName}' not found in pool.");
            return;
        }

        handle.transform.position = firePos;
        handle.transform.rotation = Quaternion.LookRotation(fireDir);
        handle.transform.localScale = Vector3.one * m_Scale;
        handle.SetActive(true);

        // ⑤ 取 Projectile 并按“声明顺序”完整初始化参数（new 后逐一设置）
        ProjectileBase projectile = handle.GetComponent<ProjectileBase>();
        if (projectile == null)
        {
            Debug.LogError($"FireBulletFeedback: ProjectileBase missing on '{m_BulletName}'.");
            return;
        }

        // Dealer/Side：优先取父层 UnitCore；若存在，则 Side 也用其 Side（避免层与阵营不一致）
        UnitCore dealer = null;
        GameConstants.Side side = GameConstants.Side.Neutral;
        if (m_Parent != null)
        {
            dealer = m_Parent.GetComponentInParent<UnitCore>();
            if (dealer != null)
            {
                side = dealer.GetBasicSystem().GetSide();
            }
        }

        // --------- 严格对齐 ProjectileInitParam 声明顺序逐一设置 ---------
        ProjectileInitParam param = new ProjectileInitParam();

        // ① 基础信息
        //param.m_ResName = m_BulletName;
        param.m_Dealer = dealer;
        param.m_Side = side;

        // ② 初始物理信息
        param.m_InitialDirection = fireDir;          // 单位向量
        param.m_InitialSpeed = m_Speed;
        param.m_Accelerate = m_Accelerate;
        param.m_MaxSpeed = m_Speed;                  // 默认=初速；如需限速可单独配置
        param.m_Gravity = m_Gravity;

        // ③ 初始速度继承
        param.m_bInheritVec = false;                 // 反馈弹默认不继承
        param.m_InitialVelocity = Vector3.zero;

        // ④ 生命周期与转向
        param.m_MaxLifeTime = m_MaxLifeTime;
        param.m_TurnSpeed = m_TurnSpeed;
        param.m_Accuracy = m_Accuracy;

        // ⑤ 伤害与范围
        param.m_MaxDamageValue = m_Damage;
        param.m_DamageRadius = m_DamageRadius;
        param.m_MaxShootingRange = m_MaxShootingRange;
        param.m_DamageTimerInterval = m_DamageTimerInterval;
        param.m_RandomRotateSpeed = m_RandomRotateSpeed;
        param.m_bHitStop = m_bHitStop;

        // ⑥ 附属引用
        param.m_Muzzle = transform;
        param.m_Weapon = null;
        param.m_BulletDamageType = GameConstants.BulletDamageType.Bullet;
        param.m_TargetUnits = new List<UnitCore>();  // new 后逐一定义，不使用集合初始化器
        // -------------------------------------------------------------

        projectile.Initialize(param);
    }
}
