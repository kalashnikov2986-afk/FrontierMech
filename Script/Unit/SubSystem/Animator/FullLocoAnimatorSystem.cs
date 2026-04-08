using UnityEngine;
using static DataAssetUnit;
//==================================================
// 8 方向移动（Locomotion）动画驱动
// 以 Animator 的 deltaPosition / deltaRotation 驱动物理移动与朝向
//==================================================
public class FullLocoAnimatorSystem : AIAnimatorSystem
{
    // 移动平滑
    private Vector3 m_CurrentVelocity;
    private const float m_SmoothingTime = 10.0f;
    // 转身触发（Turn）冷却
    protected const float m_TurnCooldown = 0.1f;
    protected float m_CurTurnCooldown = 0.0f;
    protected override void OnInitialize()
    {
        base.OnInitialize();
        m_CurrentVelocity = Vector3.zero;
        m_CurTurnCooldown = 0;
    }
    protected override void OnUninitialize()
    {
        base.OnUninitialize();
    }
    protected override void OnUnitSystemAwake()
    {
        base.OnUnitSystemAwake();
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.EnterVehicleEvent, OnEnterVehicle);
    }
    protected override void OnUnitSystemDestroy()
    {
        base.OnUnitSystemDestroy();
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.EnterVehicleEvent, OnEnterVehicle);
    }
    //==================================================
    // Animator 驱动（位移/转向）
    //==================================================

    public override void OnAnimatorMove()
    {
        m_CurTurnCooldown += Time.deltaTime;

        if (!GetUnitCore().GetBasicSystem().CanMove())
        {
            return;
        }
        AIMovementSystem AIMovSys = GetUnitCore().GetAIMovementSystem();
        // 1) 使用动画的旋转增量驱动朝向
        Quaternion deltaRot = m_Animator.deltaRotation;
        GetUnitCore().GetAIMovementSystem().SetRotation(deltaRot * AIMovSys.GetRotation());

        // 2) 使用动画的位移增量驱动移动
        Vector3 deltaPos = m_Animator.deltaPosition;
        AIMovSys.SetAnimatorMove(deltaPos);

        // 3) 若当前寻路未接管旋转，且技能系统允许旋转，则按 LookAt 目标进行转身逻辑
        if (!AIMovSys.IsUpdateRotation() && AIMovSys.GetAllowRotate())
        {
            bool hasLookAt = AIMovSys.HasLookAtPos();
            Vector3 lookAt = AIMovSys.GetLookAtPos();

            if (hasLookAt)
            {
                // 目标方向与夹角
                Vector3 targetDirection = (lookAt - AIMovSys.GetPosition()).normalized;
                float angle = Vector3.SignedAngle(
                    AIMovSys.GetForward(),
                    new Vector3(targetDirection.x, 0.0f, targetDirection.z),
                    Vector3.up);

                // 若仍在移动中 -> 直接朝向目标方向（触发 strafe 行为）
                if (!AIMovSys.HasReachedDestination())
                {
                    Quaternion targetRotation = Quaternion.LookRotation(new Vector3(targetDirection.x, 0.0f, targetDirection.z));
                    AIMovSys.SetRotation(
                        Quaternion.RotateTowards(
                            AIMovSys.GetRotation(),
                            targetRotation,
                            GetUnitCore().GetUnitData().m_RotateSpeed * Time.deltaTime));
                }
                else
                {
                    // 已到达目的地：按 UnitTurnLocomotionType 触发转身动画或直接旋转
                    if (GetUnitCore().GetUnitData().m_TurnLocomotionType == UnitTurnLocomotionType.Non)
                    {
                        // 非转身动作驱动：直接旋转朝向
                        Quaternion targetRotation = Quaternion.LookRotation(new Vector3(targetDirection.x, 0.0f, targetDirection.z));
                        AIMovSys.SetRotation(
                            Quaternion.RotateTowards(
                                AIMovSys.GetRotation(),
                                targetRotation,
                                GetUnitCore().GetUnitData().m_RotateSpeed * Time.deltaTime));

                        // 冷却到期且处于 Move 状态 -> 触发一次 Turn 动画（TurnValue 缩放到 [-1,1]）
                        if (m_CurTurnCooldown > m_TurnCooldown && IsAnimState(AnimatorNameID.StateName.Move, 0))
                        {
                            float turnValue = (angle / GetUnitCore().GetAttachment().m_RotateLocoDegree) * 250.0f;
                            turnValue = Mathf.Clamp(turnValue, -1.0f, 1.0f);
                            PlayAnimFloat(AnimatorNameID.ParamName.TurnValue, turnValue);
                            PlayAnimTrigger(AnimatorNameID.ParamName.Turn);
                            m_CurTurnCooldown = 0.0f;
                        }
                    }
                    else if (m_CurTurnCooldown > m_TurnCooldown && IsAnimState(AnimatorNameID.StateName.Move, 0) && Mathf.Abs(angle) > 15.0f)
                    {
                        // UnitTurnLocomotionType 非 Non：角度足够大时触发转身动画
                        float turnValue = angle / GetUnitCore().GetAttachment().m_RotateLocoDegree;
                        turnValue = Mathf.Clamp(turnValue, -1.0f, 1.0f);
                        PlayAnimFloat(AnimatorNameID.ParamName.TurnValue, turnValue);
                        PlayAnimTrigger(AnimatorNameID.ParamName.Turn);
                        m_CurTurnCooldown = 0.0f;
                    }
                }
            }
        }

        // 4) 技能过程：若要求锁定朝向目标，则强制朝向 LookAt
        if (AIMovSys.GetLockFacingTarget())
        {
            bool hasLookAt = AIMovSys.HasLookAtPos();
            Vector3 lookAt = AIMovSys.GetLookAtPos();

            if (hasLookAt)
            {
                Vector3 targetDirection = (lookAt - AIMovSys.GetPosition()).normalized;
                Quaternion targetRotation = Quaternion.LookRotation(new Vector3(targetDirection.x, 0.0f, targetDirection.z));
                AIMovSys.SetRotation(
                    Quaternion.RotateTowards(
                        AIMovSys.GetRotation(),
                        targetRotation,
                        GetUnitCore().GetUnitData().m_RotateSpeed * Time.deltaTime));
            }
        }
    }


    //==================================================
    // Per-Frame Update（参数写入与跳跃触发）
    //==================================================

    protected override void OnUnitSystemUpdate()
    {
        base.OnUnitSystemUpdate();

        if (!GetUnitCore().GetBasicSystem().CanMove())
        {
            return;
        }
        AIMovementSystem AIMovSys = GetUnitCore().GetAIMovementSystem();
        // 1) 速度平滑到 Animator（本地速度 -> SpeedX / SpeedY）
        Vector3 desiredVel = AIMovSys.GetDesiredVelocity();
        float desiredSpeed = AIMovSys.GetDesiredSpeed();
        m_CurrentVelocity = Vector3.Lerp(m_CurrentVelocity, desiredVel, m_SmoothingTime * Time.deltaTime);

        Vector3 velocity = m_CurrentVelocity;
        Vector3 localVelocity = GetUnitCore().transform.InverseTransformDirection(velocity);

        bool hasLookAt = AIMovSys.HasLookAtPos();
        Vector3 lookAt = AIMovSys.GetLookAtPos();

        // 2) 决定是否由寻路系统接管旋转（技能层不在 Base 状态时不接管）
        if (!IsAnimState(AnimatorNameID.StateName.Base, GetUnitCore().GetAttachment().m_AnimationParams.m_SkillLayer))
        {
            AIMovSys.UpdateRotation(false);
        }
        else
        {
            // 到达目的地 -> 不接管旋转；未到达 -> 无 LookAt 时接管，有 LookAt 时不接管
            if (AIMovSys.HasReachedDestination())
            {
                AIMovSys.UpdateRotation(false);
            }
            else
            {
                if (!hasLookAt)
                {
                    AIMovSys.UpdateRotation(true);
                }
                else
                {
                    AIMovSys.UpdateRotation(false);
                }
            }
        }

        // 3) 写入 Animator 参数（SpeedX / SpeedY）
        if (m_Animator)
        {
            float valuex = Mathf.Clamp(desiredSpeed != 0.0f ? localVelocity.x / desiredSpeed : 0.0f, -1.0f, 1.0f);
            float valuey = Mathf.Clamp(desiredSpeed != 0.0f ? localVelocity.z / desiredSpeed : 0.0f, -1.0f, 1.0f);

            m_Animator.SetFloat(AnimatorNameID.ParamNameIDs[(int)AnimatorNameID.ParamName.SpeedX], valuex);
            m_Animator.SetFloat(AnimatorNameID.ParamNameIDs[(int)AnimatorNameID.ParamName.SpeedY], valuey);
        }

        // 4) 跳跃触发
        if (AIMovSys.ShouldJump())
        {
            PlayAnimTrigger(AnimatorNameID.ParamName.JumpStay);
            AIMovSys.StartJump(delegate {
                PlayAnimTrigger(AnimatorNameID.ParamName.JumpLand);
            });
        }
    }
    private void OnEnterVehicle(CustomEventData arg)
    {
        EnterVehicleEventData evt = (EnterVehicleEventData)arg;
        if (evt.m_Enter)
        {
            // 切换动画类型为 NPC
            m_UnitCore.GetAttachment().m_AnimatorSwitcher?.Switch(AnimatorSwitcher.AnimatorType.NPC);
        }
        EnableSubSystem(!evt.m_Enter);
    }
}
