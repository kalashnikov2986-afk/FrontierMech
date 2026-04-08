using System.Collections;
using UnityEngine;

//-----------------------------------
// SkillWeaponBase
// - 技能“武器”基类：负责计算开火源位置/方向、目标偏移（固定/随机）、精度偏差、抛射物静态解算等
// - 依赖：FiringTime（时间片/序列，包含目标与发射口偏移配置）、WeaponSlotEntryTrans（插槽/枪口变换）
//-----------------------------------
public abstract class SkillWeaponBase
{
    //public Transform m_MuzzleMain;                  // 主枪口（世界空间基准）
    public WeaponSlotEntryTrans m_WeaponSlot;       // 武器挂点/插槽（外部数据结构）
    protected SkillRuntime m_SkillRuntime;                 // 技能运行时
    protected SkillSystem m_SkillSys;               // 技能系统
    public enum WeaponState
    {
        Idle,
        Reloading,
    }
    [Header("武器状态")]
    [SerializeField] protected WeaponState m_WeaponState = WeaponState.Idle;
    public bool WeaponCanFire() { return m_WeaponState == WeaponState.Idle; }
    //-----------------------------------
    // 构造
    //-----------------------------------
    public SkillWeaponBase(SkillSystem skillSys, SkillRuntime skill, WeaponSlotEntryTrans weaponSlot)
    {
        m_SkillSys = skillSys;
        m_SkillRuntime = skill;
        m_WeaponSlot = weaponSlot;
        //m_MuzzleMain = (weaponSlot != null) ? weaponSlot.m_MuzzleTransform : null;
    }

    //-----------------------------------
    // 目标水平面固定偏移（固定量）——返回“最终位置 Position”
    //-----------------------------------
    public static Vector3 GetGroundOffsetTarget(Vector3 targetPosition, Transform muzzleMain, FiringTime firingTime, int index)
    {
        if (muzzleMain == null || firingTime == null || firingTime.m_Time == null)
            return targetPosition;

        if (index < 0 || index >= firingTime.m_Time.Count)
            return targetPosition;

        // 读取配置偏移（单位：米；X=右、Y=前）
        Vector2 offset2D = firingTime.m_Time[index].m_TargetPosOffset;

        // 计算“射手水平面”的前向/右向基
        Vector3 forwardDir = targetPosition - muzzleMain.position;
        Vector3 forwardXZ = Vector3.ProjectOnPlane(forwardDir, Vector3.up).normalized;
        if (forwardXZ == Vector3.zero)
            forwardXZ = Vector3.forward; // 垂直射击时的兜底

        Vector3 right = Vector3.Cross(Vector3.up, forwardXZ); // 水平右向

        // 将2D偏移映射到世界3D
        Vector3 offset = right * offset2D.x + forwardXZ * offset2D.y;
        return targetPosition + offset; // 返回“最终位置”
    }

    //-----------------------------------
    // 目标水平面随机偏移（随机量）——返回“偏移量 Offset”
    //-----------------------------------
    public static Vector3 GetGroundOffsetRandomizedTarget(Vector3 targetPosition, Transform muzzleMain, float randomness)
    {
        if (muzzleMain == null || randomness <= 0f)
            return Vector3.zero;

        // 射手平面基
        Vector3 forwardDir = targetPosition - muzzleMain.position;
        Vector3 forwardXZ = Vector3.ProjectOnPlane(forwardDir, Vector3.up).normalized;
        if (forwardXZ == Vector3.zero)
            forwardXZ = Vector3.forward;

        Vector3 right = Vector3.Cross(Vector3.up, forwardXZ);

        // 圆形分布的2D随机
        Vector2 randCircle = Random.insideUnitCircle * randomness;

        // 2D -> 3D 映射为偏移量（注意：仅水平面，无高度变化）
        Vector3 offset = right * randCircle.x + forwardXZ * randCircle.y;
        return offset; // 返回“偏移量”
    }

    //-----------------------------------
    // 枪口位置固定偏移
    //-----------------------------------
    public static Vector3 GetOffsetPositionMuzzle(Transform muzzleMain, FiringTime firingTime, int index)
    {
        if (muzzleMain == null || firingTime == null || firingTime.m_Time == null)
            return (muzzleMain != null) ? muzzleMain.position : Vector3.zero;

        if (index < 0 || index >= firingTime.m_Time.Count)
            return muzzleMain.position;

        Vector3 localOffset = firingTime.m_Time[index].m_FireSrcPosOffset;
        Vector3 worldPos = muzzleMain.TransformPoint(localOffset);
        return worldPos; // 返回“最终位置（世界）”
    }
    //-----------------------------------
    // 枪口角度/位置随机偏移
    //-----------------------------------
    public static Vector3 GetRandomizedSphereAngleMuzzle(Vector3 baseDir, float randomness, float maxSpreadDeg = 5.0f)
    {
        return GetAccuracySphereAngleDeviationMuzzle(baseDir, randomness, maxSpreadDeg);  
    }
    //-----------------------------------
    // 枪口位置随机偏移
    //-----------------------------------
    public static Vector3 GetRandomizedOffsetMuzzle(float randomness)
    {
        Vector3 randSphere = Random.insideUnitSphere * randomness;
        return randSphere; // 返回“偏移量”（方向扰动）
    }
    //-----------------------------------
    // 枪口角度随机精度偏差
    //-----------------------------------
    public static Vector3 GetAccuracySphereAngleDeviationMuzzle(Vector3 baseDir, float accuracy, float maxSpreadDeg = 5.0f)
    {
        // 参数校验与归一
        Vector3 axis = baseDir;
        if (axis == Vector3.zero)
            axis = Vector3.forward;
        axis.Normalize();

        // 将精度 [0,1] 转换为散布角度（半角）
        float acc = Mathf.Clamp01(accuracy);
        float halfAngleDeg = Mathf.Lerp(maxSpreadDeg, 0f, acc);
        if (halfAngleDeg <= 0.0001f)
            return axis;

        float halfAngleRad = halfAngleDeg * Mathf.Deg2Rad;
        float cosA = Mathf.Cos(halfAngleRad);

        //-----------------------------------
        // 球冠均匀采样
        // - 通过 cosθ = Lerp(1, cos(α), u) 保证立体角均匀分布
        // - φ = 2πv 为随机方位角
        //-----------------------------------
        float u = Random.value;
        float v = Random.value;

        float cosTheta = Mathf.Lerp(1.0f, cosA, u);
        float sinTheta = Mathf.Sqrt(1.0f - cosTheta * cosTheta);
        float phi = 2.0f * Mathf.PI * v;

        //-----------------------------------
        // 构建局部正交基
        //-----------------------------------
        Vector3 helper = (Mathf.Abs(axis.y) < 0.999f) ? Vector3.up : Vector3.right;
        Vector3 right = Vector3.Normalize(Vector3.Cross(helper, axis));
        Vector3 up = Vector3.Cross(axis, right);

        //-----------------------------------
        // 球面坐标 -> 世界坐标
        //-----------------------------------
        Vector3 dir =
            right * (Mathf.Cos(phi) * sinTheta) +
            up * (Mathf.Sin(phi) * sinTheta) +
            axis * cosTheta;

        if (dir == Vector3.zero)
            dir = axis;

        return dir.normalized;
    }

    //-----------------------------------
    // 目标随机精度水平面偏差
    //-----------------------------------
    public static Vector3 GetAccuracyGroundOffsetDeviationTarget(Vector3 targetPosition, float accuracy, /*bool bHasToken,*/ float maxRadius = 100f)
    {
        float acc = Mathf.Clamp01(accuracy);
        float accSample = Random.Range(acc, 1.0f);
        float deviation = 1.0f - accSample;

        // 水平2D偏移
        Vector2 offset2D = Random.insideUnitCircle * deviation * Mathf.Max(0f, maxRadius);
        Vector3 finalPos = targetPosition + new Vector3(offset2D.x, 0f, offset2D.y);

        // 贴地：使用你项目里的 Utility（fromPos=toPos=finalPos 的垂直检测）
        return Utility.GetGroundPosRaycast(finalPos, finalPos);
    }

    //-----------------------------------
    // 枪口角度固定偏移（Yaw/Pitch，度）
    //-----------------------------------
    public static Vector3 GetOffsetDirectionMuzzle(Vector3 centerForward, FiringTime firingTime, int index)
    {
        Vector3 forward = centerForward.normalized;
        if (forward == Vector3.zero)
            forward = Vector3.forward;

        if (firingTime == null || firingTime.m_Time == null || index < 0 || index >= firingTime.m_Time.Count)
            return forward;

        Vector2 offsetAngle = firingTime.m_Time[index].m_FireSrcDirOffset; // x: yaw, y: pitch (degrees)

        // 构建局部坐标系（以世界Up=Y为基）
        Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
        if (right == Vector3.zero)
            right = Vector3.right; // 当 forward 接近 Up 时的兜底

        Vector3 up = Vector3.Cross(forward, right).normalized;

        // 应用偏转
        Quaternion yawRotation = Quaternion.AngleAxis(offsetAngle.x, up);    // 水平角
        Quaternion pitchRotation = Quaternion.AngleAxis(offsetAngle.y, right); // 垂直角

        Vector3 result = yawRotation * pitchRotation * forward;
        if (result == Vector3.zero)
            result = forward;

        return result.normalized;
    }

    //-----------------------------------
    // 抛射物静态解算（给定命中时间）——返回“单位方向”，并输出初速度
    //-----------------------------------
    public static Vector3 AimBallisticStatic(
        Vector3 muzzlePos,
        ref Vector3 targetPosition,
        float accuracy,
        float gravity,
        float hitTime,
        out float initialSpeed)
    {
        // 基本参数校验
        float t = Mathf.Max(0.0001f, hitTime);
        float g = gravity; // 允许 g 为 0（无重力），但不允许 NaN

        // 施加“水平面不准偏移” + 贴地
        float acc = Mathf.Clamp01(accuracy);
        float accSample = Random.Range(acc, 1.0f);
        float deviation = 1.0f - accSample;

        Vector3 inaccuracyOffset = Vector3.zero;
        if (deviation > 0f)
        {
            // 仅水平面扰动（更符合“弹着点散布”的直觉）
            Vector2 off2D = Random.insideUnitCircle * deviation * 100.0f; // 100 可做常量/参数
            inaccuracyOffset = new Vector3(off2D.x, 0f, off2D.y);
        }

        targetPosition += inaccuracyOffset;
        targetPosition = Utility.GetGroundPosRaycast(targetPosition, targetPosition);

        // 计算目标相对量
        Vector3 toTarget = targetPosition - muzzlePos;
        float horizontalDist = new Vector3(toTarget.x, 0f, toTarget.z).magnitude;
        float verticalDist = toTarget.y;

        // 兜底：水平距离过小，直接朝向目标
        if (horizontalDist < 0.0001f)
        {
            initialSpeed = horizontalDist / t; // ~0
            Vector3 fallback = (toTarget == Vector3.zero) ? Vector3.forward : toTarget.normalized;
            return fallback;
        }

        // 重力影响项（s = v*t + 0.5*a*t^2）
        float gravityEffect = 0.5f * g * t * t;

        // 由位移近似反推初速（水平+垂直合成）
        // 注：这是工程近似，便于快速得到“给定命中时长”的抛射初速
        float numerator = (horizontalDist * horizontalDist) + Mathf.Pow(verticalDist - gravityEffect, 2);
        float denom = t * t;
        initialSpeed = Mathf.Sqrt(Mathf.Max(0f, numerator / denom));

        if (float.IsNaN(initialSpeed) || float.IsInfinity(initialSpeed))
        {
            Debug.LogError("AimBallisticStatic: Invalid initial speed calculation. Check parameters.");
            initialSpeed = 0f;
            Vector3 fallback = (toTarget == Vector3.zero) ? Vector3.forward : toTarget.normalized;
            return fallback;
        }

        // 俯仰角（以水平距离为邻边）
        float pitchTan = (verticalDist - gravityEffect) / Mathf.Max(0.0001f, horizontalDist);
        float pitchAngle = Mathf.Atan(pitchTan); // 弧度

        // 水平朝向
        Vector3 flatDir = new Vector3(toTarget.x, 0f, toTarget.z).normalized;
        if (flatDir == Vector3.zero) flatDir = Vector3.forward;

        // 绕水平右轴旋转至正确俯仰角
        Vector3 rightAxis = Vector3.Cross(flatDir, Vector3.up);
        if (rightAxis == Vector3.zero) rightAxis = Vector3.right;

        Vector3 aimDirection = Quaternion.AngleAxis(Mathf.Rad2Deg * pitchAngle, rightAxis) * flatDir;
        if (aimDirection == Vector3.zero) aimDirection = flatDir;

        return aimDirection.normalized;
    }

    //-----------------------------------
    // 生命周期（可选重写）
    //-----------------------------------
    public virtual void Update()
    {
        // 基类默认无逻辑；子类按需覆盖
    }

    //-----------------------------------
    // 抽象接口（由具体武器实现）
    //-----------------------------------
    public abstract void GetFiringSrcPos(Vector3 targetPosition, int index, FiringTime firingTime, out Vector3 firingSrcPos);
    public abstract void Fire(Vector3 firingSrcPos, Vector3 targetPosition, int index, FiringTime firingTime);

    public virtual void FireWeapon(Vector3 firingSrcPos, Vector3 targetPosition, int index, FiringTime firingTime)
    {
        SkillData skillData = m_SkillRuntime.GetSkillData();
        if (skillData.m_CommonWeaponData.m_AmmoType != LootAmmoType.None)
        {
            LootBindSystem lbs = m_SkillSys.GetUnitCore().GetLootBindSystem();
            if (lbs == null)
            {
                return;
            }

            // 用技能的 AmmoConsumePerFire（如果你技能也复用这个字段）
            int ammoNeed = Mathf.Max(1, skillData.m_CommonWeaponData.m_AmmoConsumePerFire);

            int consumed = lbs.ConsumeWeaponAmmo(skillData.m_SlotPart, ammoNeed);
            if (consumed < ammoNeed)
            {
                return; // 弹药不足：不发射
            }
        }

        Fire(firingSrcPos, targetPosition, index, firingTime);
    }
    public abstract SkillWeaponType GetWeaponType();

    //-----------------------------------
    // 执行期回调（可选覆盖）
    //-----------------------------------
    public virtual void StartExecuting(UnitCore src, UnitCore target, FiringTime firingTime) { }
    public virtual void OnStop() { }

    public bool CanWeaponFire()
    {
        SkillData skillData = m_SkillRuntime.GetSkillData();
        if (skillData.m_CommonWeaponData.m_AmmoType == LootAmmoType.None)
            return true;

        LootBindSystem lbs = m_SkillSys.GetUnitCore().GetLootBindSystem();
        if (lbs == null)
            return false;

        int ammoNeed = Mathf.Max(1, skillData.m_CommonWeaponData.m_AmmoConsumePerFire);
        return lbs.CanWeaponFire(skillData.m_SlotPart, ammoNeed);
    }
    public virtual bool IsReadyToFire()
    {
        return true;
    }
}
