using System.Collections.Generic;
using System.Runtime.ConstrainedExecution;
using UnityEngine;

//-----------------------------------
// ChargeSystem
// - 冲锋 / 闪避 / 悬停 控制（以帧驱动）
//-----------------------------------
public class ChargeSystem : UnitSystemBase
{
    [Header("Charge Settings")]
    private const float m_ChargeDistance = 15f;          // 冲锋总距离
    private const float m_ChargeDuration = 0.3f;         // 冲锋持续时间
    private const float m_RotationSpeed = 120f;          // 冲锋转向速度
    private bool m_IsCharging = false;
    private float m_ChargeTimer = 0f;
    private float m_ActualChargeTime = 0f;
    private Vector3 m_ChargeDirection;
    private float m_ChargeSpeed;
    private List<UnitCore> m_ChargeList = new List<UnitCore>();
    private ChargeTrigger m_ChargeTrigger;

    [Header("Dash Settings")]
    private float m_DashRotationSpeed = 720f;      // 闪避转向速度
    private bool m_IsDashing = false;
    private float m_DashTimer = 0f;
    private float m_ActualDashTime = 0f;
    private Vector3 m_DashDirection;
    private float m_DashSpeed;

    [Header("Hover Settings")]
    private bool m_IsHovering = false;             // 悬停状态
    private bool m_bReadyForHovering = false;      // 进入悬停的准备态（由 Dash 结束时触发）
    protected float m_Acceleration = 2.0f;         // 悬停加速
    protected float m_Deceleration = 9.0f;         // 悬停减速
    protected float m_DirectionAcc = 15.0f;        // 方向变化的“加速度”
    protected float m_CurrentSpeed = 0f;
    protected Vector3 m_CurrentDir = Vector3.zero; // 当前方向（世界系）

    // 倾斜（机体前倾/横滚）
    private float m_TiltDegrees = 20f;             // 机体前后俯仰角（正=前俯）
    private float m_TiltBlend = 10f;               // 倾斜平滑速度（指数插值系数 k）
    private float m_TiltRollDegrees = 20f;         // 左右横滚最大角

    private Quaternion m_TargetRotation;

    [SerializeField] private float m_TiltAnimBlend = 12f; // 动画参数平滑速度（指数 k）
    private float m_CurrentTiltParam = 0f;                // 当前动画倾斜值（[-1,1]）
    protected override void OnUnitSystemAwake()
    {
        base.OnUnitSystemAwake();
        m_ChargeTrigger = m_UnitCore.GetAttachment().m_ChargeTrigger;
        m_ChargeTrigger?.Bind(m_UnitCore, this);
    }
    //-----------------------------------
    // 帧更新（核心状态机）
    //-----------------------------------
    protected override void OnUnitSystemUpdate()
    {
        if (/*!m_IsCharging && */!m_IsDashing && !m_IsHovering)
        {
            m_UnitCore.GetBasicSystem().GetDynamicData().m_CurDash.Cur += Time.deltaTime * m_UnitCore.GetBasicSystem().GetDashRecoveryRate();
        }


        // -------- 状态：Charging --------
        if (m_IsCharging)
        {
            m_ChargeTimer += Time.deltaTime;

            Quaternion rot = Quaternion.RotateTowards(m_UnitCore.GetPlayerControlMovementSystem().GetRotation(), m_TargetRotation, m_RotationSpeed * Time.deltaTime);
            m_UnitCore.GetPlayerControlMovementSystem().SetRotation(rot);
            //m_UnitCore.GetPlayerControlMovementSystem().SetRotation(Quaternion.Slerp(
            //    m_UnitCore.GetPlayerControlMovementSystem().GetRotation(),
            //    m_TargetRotation,
            //    m_RotationSpeed * Time.deltaTime
            //));

            float normalizedTime = m_ChargeTimer / m_ActualChargeTime;
            m_ChargeSpeed = GameConstants.Instance.m_DashSpeedCurve.Evaluate(normalizedTime) * (m_ChargeDistance / m_ChargeDuration);
            Vector3 chargeStep = m_ChargeDirection * m_ChargeSpeed * Time.deltaTime;

            if (m_UnitCore.GetBasicSystem().CanMove())
            {
                m_UnitCore.GetPlayerControlMovementSystem().AddFrameAccumulatedMove(chargeStep);
            }

            if (m_ChargeTimer >= m_ActualChargeTime)
            {
                m_UnitCore.GetPlayerControlMovementSystem().EnableAnimatorApplyMove(true);

                if (m_UnitCore.GetAttachment() != null && m_UnitCore.GetAttachment().m_FlameEngine != null)
                {
                    m_UnitCore.GetAttachment().m_FlameEngine.StopFlameVFXs();
                }

                m_IsCharging = false;
                m_ChargeTrigger?.SetEnabled(false);
            }

            m_CurrentSpeed = m_ChargeSpeed;
            m_CurrentDir = m_ChargeDirection.normalized;
            UpdateLean(new Vector2(0f, +1f));                   // 前倾（Y 正）
        }
        // -------- 状态：Dashing --------
        else if (m_IsDashing)
        {
            m_DashTimer += Time.deltaTime;

            if (!m_UnitCore.GetAttachment().m_AnimationParams.m_DashAnim)
            {
                Quaternion rot = Quaternion.RotateTowards(m_UnitCore.GetPlayerControlMovementSystem().GetRotation(), m_TargetRotation, m_DashRotationSpeed * Time.deltaTime);
                m_UnitCore.GetPlayerControlMovementSystem().SetRotation(rot);
                //m_UnitCore.GetPlayerControlMovementSystem().SetRotation(Quaternion.Slerp(
                //m_UnitCore.GetPlayerControlMovementSystem().GetRotation(),
                //m_TargetRotation,
                //m_DashRotationSpeed * Time.deltaTime
                //));
                float normalizedTime = m_DashTimer / m_ActualDashTime;
                m_DashSpeed = GameConstants.Instance.m_DashSpeedCurve.Evaluate(normalizedTime) * (m_UnitCore.GetUnitData().m_DashDistance / m_UnitCore.GetUnitData().m_DashDuration);

                Vector3 dashStep = m_DashDirection * m_DashSpeed * Time.deltaTime;
                if (m_UnitCore.GetBasicSystem().CanMove())
                {
                    m_UnitCore.GetPlayerControlMovementSystem().AddFrameAccumulatedMove(dashStep);
                }
            }
            else
            {

            }
            if (m_DashTimer >= m_ActualDashTime)
            {
                if (m_bReadyForHovering)
                {
                    //m_UnitCore.GetPlayerControlMovementSystem().EnableAnimatorApplyMove(false);
                    StartHovering(true);
                }
                else
                {
                    m_UnitCore.GetPlayerControlMovementSystem().EnableAnimatorApplyMove(true);
                }

                if (m_UnitCore.GetAttachment().m_FlameEngine != null)
                {
                    m_UnitCore.GetAttachment().m_FlameEngine.StopFlameVFXs();
                }

                m_IsDashing = false;
            }
            m_CurrentSpeed = m_DashSpeed;
            m_CurrentDir = m_DashDirection.normalized;
            if (!m_UnitCore.GetAttachment().m_AnimationParams.m_DashAnim)
            {
                UpdateLean(new Vector2(0f, +1f));                   // 前倾（Y 正）
            }
        }
        // -------- 状态：Hovering --------
        else if (m_IsHovering)
        {
            if (m_UnitCore.GetBasicSystem().GetDynamicData().m_CurDash.Cur > 0.05f)
            {
                m_UnitCore.GetBasicSystem().GetDynamicData().m_CurDash.Cur -= GameConstants.m_HoverCostSpeed * Time.deltaTime;

                
            }
            else
            {
                StartHovering(false);
                return;
            }
            if(!m_UnitCore.GetAttachment().m_AnimationParams.m_HoverAnim)
            {
                m_UnitCore.GetPlayerControlMovementSystem().EnableAnimatorApplyMove(false);

                Vector3 move = m_UnitCore.GetPlayerControlMovementSystem() != null ? m_UnitCore.GetPlayerControlMovementSystem().GetMovement() : Vector3.zero;

                float targetHoverSpeed = m_UnitCore.GetBasicSystem().GetHoverMoveSpeed();
                m_CurrentSpeed = Mathf.Lerp(m_CurrentSpeed, targetHoverSpeed, m_Acceleration * Time.deltaTime);
                m_CurrentSpeed = Mathf.Clamp(m_CurrentSpeed, 0f, targetHoverSpeed);
                m_CurrentDir = Vector3.Lerp(m_CurrentDir, move.normalized, m_DirectionAcc * Time.deltaTime).normalized;

                if (m_UnitCore.GetBasicSystem().CanMove())
                {
                    m_UnitCore.GetPlayerControlMovementSystem().AddFrameAccumulatedMove(m_CurrentDir * Time.deltaTime * m_CurrentSpeed);
                }

                if (m_UnitCore.GetAttachment().m_FlameEngine != null)
                {
                    Vector3 worldXZ = move;
                    worldXZ.Normalize();
                    m_UnitCore.GetAttachment().m_FlameEngine.UpdateHoverVFX(worldXZ);
                }

                Vector2 move01 = Vector2.zero;
                if (move.sqrMagnitude > 1e-6f)
                {
                    Vector3 local = m_UnitCore.transform.InverseTransformDirection(move.normalized);
                    move01 = new Vector2(-local.x, local.z); // x: 左右(右为+)，y: 前后(前为+)
                }
                UpdateLean(move01);         // 跟随输入方向的四向倾斜
                //UpdateLean(Vector2.zero);   // 回正
                SetTiltAnim(-move01.x);     // 横滚动画参数
            }
            else
            {
                if(m_UnitCore.GetPlayerAnimatorSystem() != null)
                    m_UnitCore.GetPlayerAnimatorSystem().PlayAnimFloat(AnimatorNameID.ParamName.Sprint, 1.0f);
            }
        }
        // -------- 状态：减速回正 --------
        else if (m_CurrentSpeed > 0.1f)
        {
            Vector3 move = m_UnitCore.GetPlayerControlMovementSystem() != null ? m_UnitCore.GetPlayerControlMovementSystem().GetMovement() : Vector3.zero;

            float targetHoverSpeed = m_UnitCore.GetBasicSystem().GetHoverMoveSpeed();
            m_CurrentSpeed = Mathf.Lerp(m_CurrentSpeed, 0f, m_Deceleration * Time.deltaTime);
            m_CurrentSpeed = Mathf.Clamp(m_CurrentSpeed, 0f, targetHoverSpeed);
            m_CurrentDir = Vector3.Lerp(m_CurrentDir, move.normalized, m_DirectionAcc * Time.deltaTime).normalized;

            if (m_UnitCore.GetBasicSystem().CanMove())
            {
                m_UnitCore.GetPlayerControlMovementSystem().AddFrameAccumulatedMove(m_CurrentDir * Time.deltaTime * m_CurrentSpeed);
            }

            UpdateLean(Vector2.zero);
            SetTiltAnim(0f);
            if(m_UnitCore.GetPlayerAnimatorSystem() != null)
                m_UnitCore.GetPlayerAnimatorSystem().PlayAnimFloat(AnimatorNameID.ParamName.Sprint, 0);
        }
        // -------- 空闲：回正 --------
        else
        {
            UpdateLean(Vector2.zero);
            SetTiltAnim(0f);
        }
    }

    //-----------------------------------
    // 悬停：开始/结束
    //-----------------------------------
    public void StartHovering(bool b)
    {
        m_IsHovering = b;
        if (!b)
        {
            m_bReadyForHovering = false;
        }

        MovementSystemBase moveSys = m_UnitCore.GetPlayerControlMovementSystem();

        if (/*!m_IsDashing && */moveSys != null)
        {
            if (m_UnitCore.GetAttachment().m_AnimationParams.m_HoverAnim)
                moveSys.EnableAnimatorApplyMove(true);
            else
                moveSys.EnableAnimatorApplyMove(!b);
        }

        if (m_UnitCore.GetAttachment().m_FlameEngine != null)
        {
            if (b)
            {
                m_UnitCore.GetAttachment().m_FlameEngine.PlayHoverVFX();
            }
            else
            {
                m_UnitCore.GetAttachment().m_FlameEngine.StopHoverVFX();
            }
        }
    }

    //-----------------------------------
    // 冲锋：开始
    //-----------------------------------
    public void StartCharge(Vector3 planeDirection)
    {
        if (m_IsCharging || m_IsDashing)
        {
            return;
        }
        
        BasicSystem bs = m_UnitCore.GetBasicSystem();
        if (bs == null) return;

        //if (bs.GetDynamicData().m_CurDash.Cur >= GameConstants.m_DashCost)
        //{
        //    bs.GetDynamicData().m_CurDash.Cur -= GameConstants.m_DashCost;
        //}
       //else
       // {
        //    return;
        //}

        m_ChargeList.Clear();

        MovementSystemBase moveSys = m_UnitCore.GetPlayerControlMovementSystem();
        if (moveSys != null)
        {
            moveSys.EnableAnimatorApplyMove(false);
        }

        Vector3 forward = planeDirection;
        forward.y = 0f;
        forward.Normalize();
        m_ChargeDirection = forward;

        m_TargetRotation = Quaternion.LookRotation(m_ChargeDirection, Vector3.up);
        m_ChargeSpeed = m_ChargeDistance / m_ChargeDuration;

        m_IsCharging = true;
        LevelCameraManager.Instance?.TriggerBurstFov(m_ActualChargeTime);
        m_ChargeTrigger?.SetEnabled(true);
        m_ChargeTimer = 0f;
        m_ActualChargeTime = m_ChargeDuration;

        if (m_UnitCore.GetAttachment().m_FlameEngine != null)
        {
            m_UnitCore.GetAttachment().m_FlameEngine.PlayFlameVFX(m_ChargeDirection);
        }
    }

    //-----------------------------------
    // 闪避：开始
    //-----------------------------------
    public void StartDash(Vector3 planeDirection)
    {
        if (m_IsDashing || m_IsCharging)
        {
            return;
        }
        UnitCore core = m_UnitCore;
        BasicSystem bs = core.GetBasicSystem();
        if (bs == null) return;

        if (bs.GetDynamicData().m_CurDash.Cur >= GameConstants.m_DashCost)
        {
            bs.GetDynamicData().m_CurDash.Cur -= GameConstants.m_DashCost;
        }
        else
        {
            return;
        }

        MovementSystemBase moveSys = core.GetPlayerControlMovementSystem();
        if (moveSys != null)
        {
            if (!m_UnitCore.GetAttachment().m_AnimationParams.m_DashAnim)
                moveSys.EnableAnimatorApplyMove(false);
        }

        Vector3 forward = planeDirection;
        forward.y = 0f;
        forward.Normalize();
        m_DashDirection = forward;
        
        m_TargetRotation = Quaternion.LookRotation(m_DashDirection, Vector3.up);
        m_DashSpeed = core.GetUnitData().m_DashDistance / core.GetUnitData().m_DashDuration;

        LevelCameraManager.Instance?.TriggerBurstFov(m_ActualDashTime);
        m_IsDashing = true;
        m_DashTimer = 0f;
        m_ActualDashTime = core.GetUnitData().m_DashDuration;
        LevelPostProcessManager.Instance.TriggerDash(0.1f, m_ActualDashTime - 0.2f, 0.2f, 0.6f);
        if (core.GetAttachment().m_FlameEngine != null)
        {
            m_UnitCore.GetAttachment().m_FlameEngine.PlayFlameVFX(m_DashDirection);
        }
        if(m_UnitCore.GetAttachment().m_AnimationParams.m_DashAnim)
        {
            if (core.GetPlayerAnimatorSystem() != null)
            {

                Transform refTransform = core.transform;
                float animSpeedX, animSpeedY;
                Utility.GetRelativeCardinalAnimXY(m_DashDirection, refTransform, out animSpeedX, out animSpeedY);
                //core.GetPlayerAnimatorSystem().PlayAnimFloat(AnimatorNameID.ParamName.SpeedX, animSpeedX);
                //core.GetPlayerAnimatorSystem().PlayAnimFloat(AnimatorNameID.ParamName.SpeedY, animSpeedY);
                if (animSpeedX > 0.5f)
                {
                    core.GetPlayerAnimatorSystem().PlayAnimTrigger(AnimatorNameID.ParamName.Skill);
                    core.GetPlayerAnimatorSystem().PlayAnimInt(AnimatorNameID.ParamName.SkillDash, 1);
                }
                else if (animSpeedX < -0.5f)
                {
                    core.GetPlayerAnimatorSystem().PlayAnimTrigger(AnimatorNameID.ParamName.Skill);
                    core.GetPlayerAnimatorSystem().PlayAnimInt(AnimatorNameID.ParamName.SkillDash, 2);
                }
                else if (animSpeedY > 0.5f)
                {
                    core.GetPlayerAnimatorSystem().PlayAnimTrigger(AnimatorNameID.ParamName.Skill);
                    core.GetPlayerAnimatorSystem().PlayAnimInt(AnimatorNameID.ParamName.SkillDash, 3);
                }
                else if (animSpeedY < -0.5f)
                {
                    core.GetPlayerAnimatorSystem().PlayAnimTrigger(AnimatorNameID.ParamName.Skill);
                    core.GetPlayerAnimatorSystem().PlayAnimInt(AnimatorNameID.ParamName.SkillDash, 4);
                }
                //core.GetPlayerAnimatorSystem().PlayAnimTrigger(AnimatorNameID.ParamName.Skill);
                //core.GetPlayerAnimatorSystem().PlayAnimInt(AnimatorNameID.ParamName.SkillDash, 1);
            }
        }
    }

    public bool IsCharging()
    {
        return m_IsCharging;
    }

    public bool IsDashing()
    {
        return m_IsDashing;
    }

    //-----------------------------------
    // 冲锋命中尝试：去重 + 方向推击
    //-----------------------------------
    public void TryCharge(Collider other)
    {
        if (other.gameObject.layer == GameConstants.UnitALayerIndex
            || other.gameObject.layer == GameConstants.UnitBLayerIndex
            || other.gameObject.layer == GameConstants.UnitCLayerIndex)
        {
            if (IsCharging())
            {
                UnitCore enemyUnit = other.GetComponent<UnitCore>();
                if (enemyUnit != null && enemyUnit.GetBasicSystem().CanBeDamage())
                {
                    GameConstants.Side side = m_UnitCore.GetBasicSystem().GetSide();
                    GameConstants.Side targetSide = enemyUnit.GetBasicSystem().GetSide();

                    //if ((side != GameConstants.Side.SideA && targetSide == GameConstants.Side.SideA)
                    //     || (side == GameConstants.Side.SideB && targetSide == GameConstants.Side.SideB))
                    //{
                    //    return;
                    //}
                    if (side == targetSide) return;

                    if (!m_ChargeList.Contains(enemyUnit))
                    {
                        m_ChargeList.Add(enemyUnit);

                        Vector3 pushDirection = Utility.PlaneDirection(m_ChargeDirection);

                        KnockbackSystem kbSys = enemyUnit.GetKnockbackSystem();
                        if (kbSys != null)
                        {
                            kbSys.StartKnockback(
                                pushDirection,
                                m_ChargeSpeed,
                                m_ActualChargeTime - m_ChargeTimer,
                                GameConstants.Instance.m_ChargeImmediateDamage,
                                GameConstants.Instance.m_ChargePerSecDamage,
                                m_UnitCore,
                                m_UnitCore.GetPosition()
                            );
                        }
                    }
                }
            }
        }
    }

    public void ReadyForHovering()
    {
        m_bReadyForHovering = true;
    }

    //-----------------------------------
    // 生命周期钩子（当前无额外逻辑）
    //-----------------------------------
    protected override void OnInitialize() { }
    protected override void OnUninitialize() { }

    //-----------------------------------
    // 工具：帧率无关指数平滑（t = 1 - exp(-k*dt)）
    //-----------------------------------
    private static float ExpLerp01(float k, float dt)
    {
        float kk = Mathf.Max(0f, k);
        float ddt = Mathf.Max(0f, dt);
        return 1f - Mathf.Exp(-kk * ddt);
    }

    //-----------------------------------
    // 倾斜更新（本地 Z=横滚，X=俯仰）
    //-----------------------------------
    private void UpdateLean(Vector2 tilt01)
    {
        Transform node = GetTiltNode();
        if (node == null)
        {
            return;
        }

        tilt01 = Vector2.ClampMagnitude(tilt01, 1f);

        Quaternion targetLocal =
            Quaternion.AngleAxis(tilt01.x * m_TiltRollDegrees, Vector3.forward) *
            Quaternion.AngleAxis(tilt01.y * m_TiltDegrees, Vector3.right);

        float t = ExpLerp01(m_TiltBlend, Time.deltaTime);

        Quaternion rot = Quaternion.RotateTowards(node.localRotation, targetLocal, t);
        node.localRotation = rot;
        //node.localRotation = Quaternion.Slerp(node.localRotation, targetLocal, t);

    }

    private Transform GetTiltNode()
    {
        if (m_UnitCore.GetAttachment() == null ||
            m_UnitCore.GetAttachment().m_AnimatorSwitcher == null ||
            m_UnitCore.GetAttachment().m_AnimatorSwitcher.GetAnimator() == null)
        {
            return null;
        }
        return m_UnitCore.GetAttachment().m_AnimatorSwitcher.GetAnimator().transform;
    }

    private void SetTiltAnim(float targetTilt)
    {
        AnimatorSystemBase animSys = m_UnitCore.GetAnimatorSystem();
        if (animSys == null)
        {
            return;
        }

        float t = ExpLerp01(m_TiltAnimBlend, Time.deltaTime);
        m_CurrentTiltParam = Mathf.Lerp(m_CurrentTiltParam, targetTilt, t);

        animSys.PlayAnimFloat(AnimatorNameID.ParamName.Tilt, m_CurrentTiltParam);
    }
}
