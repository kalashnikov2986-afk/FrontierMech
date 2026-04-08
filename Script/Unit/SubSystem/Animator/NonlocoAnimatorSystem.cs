using UnityEngine;
using UnityEngine.UIElements;
//==================================================
// 无 Locomotion 的移动动画驱动：以 Animator 的 deltaPosition / deltaRotation 推动位移与朝向
// 旋转接管：在不同条件下由 AI 移动系统或动画来控制
//==================================================

public class NonLocoAnimatorSystem : AIAnimatorSystem
{
    // 速度平滑
    private Vector3 m_CurrentVelocity;
    private const float m_SmoothingTime = 10.0f;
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
    // Per-Frame Update（速度平滑与旋转接管决策）
    //==================================================

    protected override void OnUnitSystemUpdate()
    {
        base.OnUnitSystemUpdate();

        if (!GetUnitCore().GetBasicSystem().CanMove())
        {
            return;
        }
        AIMovementSystem AIMovSys = GetUnitCore().GetAIMovementSystem();
        // 1) 平滑期望速度（用于非 Locomotion 的位移修正）
        Vector3 desiredVel = AIMovSys.GetDesiredVelocity();
        float desiredSpeed = AIMovSys.GetDesiredSpeed();
        m_CurrentVelocity = Vector3.Lerp(m_CurrentVelocity, desiredVel, m_SmoothingTime * Time.deltaTime);

        // 2) 转本地速度（当前类未写 Animator 参数，但保留原代码语义）
        Vector3 localVelocity = GetUnitCore().transform.InverseTransformDirection(m_CurrentVelocity);

        // 3) LookAt 信息（保留原变量以维持语义清晰）
        bool hasLookAt = AIMovSys.HasLookAtPos();
        Vector3 lookAt = AIMovSys.GetLookAtPos();

        // 4) 非 Locomotion：此时由动画侧推动旋转，移动系统默认不接管
        AIMovSys.UpdateRotation(false);
    }
    //==================================================
    // Animator 驱动（位移/转向）
    //==================================================
    public override void OnAnimatorMove()
    {
        if (!GetUnitCore().GetBasicSystem().CanMove())
        {
            return;
        }
        AIMovementSystem AIMovSys = GetUnitCore().GetAIMovementSystem();
        // 1) 使用动画的旋转增量驱动朝向
        Quaternion deltaRot = m_Animator.deltaRotation;
        AIMovSys.SetRotation(deltaRot * AIMovSys.GetRotation());

        // 2) 使用动画的位移增量驱动移动（技能层在 Base 状态时叠加平滑速度）
        Vector3 deltaPos = m_Animator.deltaPosition;
        if (IsAnimState(AnimatorNameID.StateName.Base, GetUnitCore().GetAttachment().m_AnimationParams.m_SkillLayer))
        {
            deltaPos += m_CurrentVelocity * Time.deltaTime;
        }
        AIMovSys.SetAnimatorMove(deltaPos);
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
        }*/
        // 3) 若当前寻路未接管旋转，且允许旋转 -> 按 LookAt 目标进行朝向调整
        if (!AIMovSys.IsUpdateRotation() && AIMovSys.GetAllowRotate())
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

                // 非 Locomotion：直接旋向目标（保持原注释逻辑与行为）
                Quaternion targetRotation = Quaternion.LookRotation(new Vector3(targetDirection.x, 0.0f, targetDirection.z));
                AIMovSys.SetRotation(
                    Quaternion.RotateTowards(
                        AIMovSys.GetRotation(),
                        targetRotation,
                        GetUnitCore().GetUnitData().m_RotateSpeed * Time.deltaTime));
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
