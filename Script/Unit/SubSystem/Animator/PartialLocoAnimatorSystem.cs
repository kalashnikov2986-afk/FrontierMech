using UnityEngine;
using static DataAssetUnit;
//==================================================
// 仅“前进/后退”方向的 Locomotion 动画驱动
// 以 Animator 的 deltaPosition / deltaRotation 推动物理位移与朝向
//==================================================
public class PartialLocoAnimatorSystem : AIAnimatorSystem
{
    // 速度平滑
    private Vector3 m_CurrentVelocity;
    private const float m_SmoothingTime = 10.0f;
    // 转身触发（Turn）冷却
    protected const float m_TurnCooldown = 0.1f;
    protected float m_CurTurnCooldown = 0.0f;
    protected override void OnInitialize()
    {
        base.OnInitialize();
        m_CurrentVelocity = Vector3.zero;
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

        if(!GetUnitCore().GetBasicSystem().CanMove())
        {
            return;
        }
        AIMovementSystem AIMovSys = GetUnitCore().GetAIMovementSystem();
        // 1) 使用动画的旋转增量驱动朝向
        Quaternion deltaRot = m_Animator.deltaRotation;
        AIMovSys.SetRotation(deltaRot * AIMovSys.GetRotation());
        //Debug.Log($"SetRotation2 {deltaRot}");

        // 2) 使用动画的位移增量驱动移动
        Vector3 deltaPos = m_Animator.deltaPosition;
        AIMovSys.SetAnimatorMove(deltaPos);

        // 3) UnitTurnLocomotionType == Non：到达目的地后用 Turn 动画进行转身
        if (GetUnitCore().GetUnitData().m_TurnLocomotionType == UnitTurnLocomotionType.Non)
        {
            bool hasLookAt = AIMovSys.HasLookAtPos();
            Vector3 lookAt = AIMovSys.GetLookAtPos();

            if (hasLookAt)
            {
                Vector3 targetDirection = (lookAt - AIMovSys.GetPosition()).normalized;
                float angle = Vector3.SignedAngle(
                    AIMovSys.GetForward(),
                    new Vector3(targetDirection.x, 0.0f, targetDirection.z),
                    Vector3.up);

                if (AIMovSys.HasReachedDestination())
                {
                    // 到达目的地：依据角度触发一次 Turn 动画（基本层在 Move 状态）
                    Quaternion targetRotation = Quaternion.LookRotation(new Vector3(targetDirection.x, 0.0f, targetDirection.z));

                    if (m_CurTurnCooldown > m_TurnCooldown &&
                        IsAnimState(AnimatorNameID.StateName.Move, GetUnitCore().GetAttachment().m_AnimationParams.m_BaseLayer) &&
                        Mathf.Abs(angle) > 15.0f)
                    {
                        float turnValue = angle / GetUnitCore().GetAttachment().m_RotateLocoDegree;
                        turnValue = Mathf.Sign(turnValue);
                        PlayAnimFloat(AnimatorNameID.ParamName.TurnValue, turnValue);
                        //Debug.Log($"到达目的地 Turn {turnValue}");
                        PlayAnimTrigger(AnimatorNameID.ParamName.Turn);
                        m_CurTurnCooldown = 0.0f;
                    }

                    // 若当前正在 Turn 状态且技能层处于 Base：持续朝目标旋转并更新 TurnValue 方向
                    if (IsAnimState(AnimatorNameID.StateName.Turn, GetUnitCore().GetAttachment().m_AnimationParams.m_BaseLayer) &&
                        IsAnimState(AnimatorNameID.StateName.Base, GetUnitCore().GetAttachment().m_AnimationParams.m_SkillLayer))
                    {
                        float turnValueInTurn = angle / GetUnitCore().GetAttachment().m_RotateLocoDegree;
                        turnValueInTurn = Mathf.Sign(turnValueInTurn);
                        PlayAnimFloat(AnimatorNameID.ParamName.TurnValue, turnValueInTurn);
                        //Debug.Log($"若当前正在 Turn Turn {turnValueInTurn}");

                        AIMovSys.SetRotation(
                            Quaternion.RotateTowards(
                                AIMovSys.GetRotation(),
                                targetRotation,
                                GetUnitCore().GetUnitData().m_RotateSpeed * Time.deltaTime));
                        //Debug.Log($"SetRotation3 {targetRotation}");
                    }
                }
            }
        }
        /*
        if (AIMovSys.IsUpdateRotation())
        {
            Vector3 dir = AIMovSys.GetNavVelocity();
            dir.y = 0f; // 保证只在水平面旋转
            if (dir.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(dir);
                AIMovSys.SetRotation(
                    Quaternion.RotateTowards(
                        AIMovSys.GetRotation(),
                        targetRot,
                        GetUnitCore().GetUnitData().m_RotateSpeed * Time.deltaTime));
            }
        }
        else */
        // 4) 非 Non：若寻路未接管旋转且允许旋转 -> 依据 LookAt 进行朝向调整/Turn 触发
        if (!AIMovSys.IsUpdateRotation() && AIMovSys.GetAllowRotate())
        {
            bool hasLookAtElse = AIMovSys.HasLookAtPos();
            Vector3 lookAtElse = AIMovSys.GetLookAtPos();

            if (hasLookAtElse)
            {
                Vector3 targetDirectionElse = (lookAtElse - AIMovSys.GetPosition()).normalized;
                float angleElse = Vector3.SignedAngle(
                    AIMovSys.GetForward(),
                    new Vector3(targetDirectionElse.x, 0.0f, targetDirectionElse.z),
                    Vector3.up);

                if (!AIMovSys.HasReachedDestination())
                {
                    Quaternion targetRotationElse = Quaternion.LookRotation(new Vector3(targetDirectionElse.x, 0.0f, targetDirectionElse.z));
                    AIMovSys.SetRotation(
                        Quaternion.RotateTowards(
                            AIMovSys.GetRotation(),
                            targetRotationElse,
                            GetUnitCore().GetUnitData().m_RotateSpeed * Time.deltaTime));
                    //Debug.Log($"SetRotation4 {targetRotationElse}");
                }
                else if (m_CurTurnCooldown > m_TurnCooldown &&
                         IsAnimState(AnimatorNameID.StateName.Move, 0) &&
                         Mathf.Abs(angleElse) > 15.0f)
                {
                    float turnValue = angleElse / GetUnitCore().GetAttachment().m_RotateLocoDegree;
                    //Debug.Log($"非 Non Turn {angleElse}");
                    turnValue = Mathf.Clamp(turnValue, -1.0f, 1.0f);
                    PlayAnimFloat(AnimatorNameID.ParamName.TurnValue, turnValue);
                    
                    PlayAnimTrigger(AnimatorNameID.ParamName.Turn);
                    m_CurTurnCooldown = 0.0f;
                }
            }
        }

        // 5) 技能过程：若要求锁定朝向目标，则强制朝向 LookAt
        if (AIMovSys.GetLockFacingTarget())
        {
            bool hasLookAtLock = AIMovSys.HasLookAtPos();
            Vector3 lookAtLock = AIMovSys.GetLookAtPos();

            if (hasLookAtLock)
            {
                Vector3 targetDirection = (lookAtLock - AIMovSys.GetPosition()).normalized;
                Quaternion targetRotation = Quaternion.LookRotation(new Vector3(targetDirection.x, 0.0f, targetDirection.z));
                AIMovSys.SetRotation(
                    Quaternion.RotateTowards(
                        AIMovSys.GetRotation(),
                        targetRotation,
                        GetUnitCore().GetUnitData().m_RotateSpeed * Time.deltaTime));
                //Debug.Log($"SetRotation1 {targetRotation}");
            }
        }
    }


    //==================================================
    // Per-Frame Update（速度平滑与旋转接管决策、参数写入、跳跃）
    //==================================================

    protected override void OnUnitSystemUpdate()
    {
        base.OnUnitSystemUpdate();

        if (!GetUnitCore().GetBasicSystem().CanMove())
        {
            return;
        }
        AIMovementSystem AIMovSys = GetUnitCore().GetAIMovementSystem();
        // 1) 速度平滑（用于前进/后退速度写入）
        Vector3 desiredVel = AIMovSys.GetDesiredVelocity();
        float desiredSpeed = AIMovSys.GetDesiredSpeed();
        m_CurrentVelocity = Vector3.Lerp(m_CurrentVelocity, desiredVel, m_SmoothingTime * Time.deltaTime);

        Vector3 velocity = m_CurrentVelocity;
        Vector3 localVelocity = GetUnitCore().transform.InverseTransformDirection(velocity);

        bool hasLookAt = AIMovSys.HasLookAtPos();
        Vector3 lookAt = AIMovSys.GetLookAtPos();

        // 2) 旋转接管：技能层非 Base -> 不接管；否则到达目的地不接管，移动中接管
        if (!IsAnimState(AnimatorNameID.StateName.Base, GetUnitCore().GetAttachment().m_AnimationParams.m_SkillLayer))
        {
            AIMovSys.UpdateRotation(false);
        }
        else
        {
            if (AIMovSys.HasReachedDestination())
            {
                AIMovSys.UpdateRotation(false);
            }
            else
            {
                AIMovSys.UpdateRotation(true);
            }
        }

        // 3) 前后速度写入（SpeedY）
        if (m_Animator)
        {
            float valuey = Mathf.Clamp(desiredSpeed != 0.0f ? localVelocity.z / desiredSpeed : 0.0f, -1.0f, 1.0f);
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
