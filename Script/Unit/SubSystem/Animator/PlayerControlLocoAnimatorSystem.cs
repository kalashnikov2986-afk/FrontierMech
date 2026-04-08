using UnityEngine;
using static DataAssetUnit;
//==================================================
// 玩家可控移动的 Locomotion 动画驱动
// 以 Animator 的 deltaPosition 推动位移；朝向由输入方向与旋转速度驱动
//==================================================

public class PlayerControlLocoAnimatorSystem : PlayerAnimatorSystem
{
    // 输入朝向（前进方向，XZ 平面归一化）
    protected Vector3 m_Forward = Vector3.zero;
    // 动画参数平滑
    protected const float m_AnimationSmooth = 10.0f;
    protected PilotAttachment m_PilotAttachment;
    // 转身触发（Turn）冷却
    protected const float m_TurnCooldown = 0.1f;
    protected float m_CurTurnCooldown = 0.0f;
    protected override void OnInitialize()
    {
        base.OnInitialize();
        m_Forward = Vector3.zero;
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
        m_PilotAttachment = GetUnitCore().GetComponent<PilotAttachment>();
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
        //if (!GetUnitCore().GetBasicSystem().CanMove())
        //{
        //    return;
        //}
        PlayerControlMovementSystem MovSys = GetUnitCore().GetPlayerControlMovementSystem();
        // 1) 读输入移动向量
        Vector3 move = MovSys.GetMovement();
        //Debug.Log(move);
        // 2) 使用动画位移
        Vector3 deltaPos = m_Animator.deltaPosition;
        if (MovSys.IsEnableAnimatorApplyMove())
        {
            MovSys.SetAnimatorMove(deltaPos);
        }
        // 应用动画旋转
        Quaternion deltaRot = m_Animator.deltaRotation;
        GetUnitCore().transform.rotation = deltaRot * GetUnitCore().transform.rotation;

        // 3) 根据输入朝向旋转机体（只有移动速度足够时才旋转）
        Vector3 targetDirection = m_Forward;
        float angle = Vector3.SignedAngle(GetUnitCore().transform.forward, targetDirection, Vector3.up);

        if (move.sqrMagnitude / Time.deltaTime > 0.01f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(new Vector3(targetDirection.x, 0.0f, targetDirection.z));
            GetUnitCore().transform.rotation = Quaternion.RotateTowards(
                GetUnitCore().transform.rotation,
                targetRotation,
                GetUnitCore().GetUnitData().m_RotateSpeed * Time.deltaTime);
        }
    }


    //==================================================
    // Per-Frame Update（输入触发、参数写入）
    //==================================================

    protected override void OnUnitSystemUpdate()
    {
        base.OnUnitSystemUpdate();

        //if (!GetUnitCore().GetBasicSystem().CanMove())
        //{
        //    m_Animator.SetFloat(AnimatorNameID.ParamNameIDs[(int)AnimatorNameID.ParamName.SpeedX], 0.0f);
         //   m_Animator.SetFloat(AnimatorNameID.ParamNameIDs[(int)AnimatorNameID.ParamName.SpeedY], 0.0f);
        //    return;
        //}
        PlayerControlMovementSystem MovSys = GetUnitCore().GetPlayerControlMovementSystem();
        // 1) 基于输入触发“进入移动”动画
        Vector3 move = MovSys.GetMovement();
        float horizontal = move.x;
        float vertical = move.z;

        if (Mathf.Abs(horizontal) > 0.1f || Mathf.Abs(vertical) > 0.1f)
        {
            PlayAnimTrigger(AnimatorNameID.ParamName.Move);
        }

        // 2) 更新“前进方向”用于朝向控制
        SetForward(MovSys.GetDirection());

        // 3) 写入 Animator SpeedX / SpeedY（或清零）
        if (MovSys.IsEnableAnimatorApplyMove())
        {
            // 转本地坐标，得到局部 XZ 速度
            Vector3 localXZ = GetUnitCore().transform.InverseTransformDirection(move);

            if (m_Animator != null)
            {
                bool hasInput = move.sqrMagnitude > 0.01f;
                if (hasInput)
                {
                    float x = Mathf.Lerp(
                    m_Animator.GetFloat(AnimatorNameID.ParamNameIDs[(int)AnimatorNameID.ParamName.SpeedX]),
                    localXZ.x,
                    Time.deltaTime * m_AnimationSmooth);
                    m_Animator.SetFloat(AnimatorNameID.ParamNameIDs[(int)AnimatorNameID.ParamName.SpeedX], x);

                    float z = Mathf.Lerp(
                        m_Animator.GetFloat(AnimatorNameID.ParamNameIDs[(int)AnimatorNameID.ParamName.SpeedY]),
                        localXZ.z,
                        Time.deltaTime * m_AnimationSmooth);
                    m_Animator.SetFloat(AnimatorNameID.ParamNameIDs[(int)AnimatorNameID.ParamName.SpeedY], z);
                }
                else
                {
                    m_Animator.SetFloat(AnimatorNameID.ParamNameIDs[(int)AnimatorNameID.ParamName.SpeedX], 0.0f);
                    m_Animator.SetFloat(AnimatorNameID.ParamNameIDs[(int)AnimatorNameID.ParamName.SpeedY], 0.0f);
                }
                
            }

            // Debug: 输出 x/z 可按需启用
            // Debug.Log(x + " / " + z);
        }
        else
        {
            if (m_Animator != null)
            {
                m_Animator.SetFloat(AnimatorNameID.ParamNameIDs[(int)AnimatorNameID.ParamName.SpeedX], 0.0f);
                m_Animator.SetFloat(AnimatorNameID.ParamNameIDs[(int)AnimatorNameID.ParamName.SpeedY], 0.0f);
            }
        }
        m_CurTurnCooldown += Time.deltaTime;
    }
    //==================================================
    // Helpers
    //==================================================
    public void SetForward(Vector3 forward)
    {
        forward.y = 0.0f;
        forward.Normalize();
        m_Forward = forward;
    }
    private void OnEnterVehicle(CustomEventData arg)
    {
        EnterVehicleEventData evt = (EnterVehicleEventData)arg;
        if (evt.m_Enter)
        {
            // 切换动画类型为 TPS
            m_UnitCore.GetAttachment().m_AnimatorSwitcher?.Switch(AnimatorSwitcher.AnimatorType.TPS);
        }
        EnableSubSystem(evt.m_Enter);
    }
    //-----------------------------------
    // 简单版本：从摄像机向前取一个较远的瞄准点
    //-----------------------------------
    private Vector3 CalculateAimTargetPositionSimple()
    {
        Camera cam = Camera.main;

        // 让目标点在摄像机正前方 100 米处
        float distance = 300f;
        return cam.transform.position + cam.transform.forward * distance;
    }
    public override void OnAnimatorIK(int layerIndex)
    {
        
        if (m_UnitCore.GetPilotSystem().IsAiming())
        {
            // --- 头 + 胸朝向目标 ---
            // 全局权重
            float globalWeight = GameConstants.m_LookWeight;
            // 身体（胸腔）参与权重
            float bodyWeight = GameConstants.m_ChestWeight;       // 新增变量：胸腔转动权重（0-1）
                                                  // 头部参与权重
            float headWeight = GameConstants.m_HeadWeightValue;   // 新增变量：头转动权重（0-1）
                                                  // 眼睛（如果你有眼睛方向的话）可设为0
            float eyesWeight = 0f;
            // 夹角限制权重（0-1）
            float clampWeight = GameConstants.m_ClampWeightValue; // 新增变量：夹角限制（0-1）

            m_Animator.SetLookAtWeight(globalWeight, bodyWeight, headWeight, eyesWeight, clampWeight);
            m_Animator.SetLookAtPosition(CalculateAimTargetPositionSimple());
          
            /*
            if(m_PilotAttachment)
            {
                // --- 手臂 IK（如果还需要） ---
                m_Animator.SetIKPositionWeight(AvatarIKGoal.RightHand, 1.0f);
                m_Animator.SetIKRotationWeight(AvatarIKGoal.RightHand, 1.0f);
                m_Animator.SetIKPosition(AvatarIKGoal.RightHand, m_PilotAttachment.m_RightHandIK.position);
                m_Animator.SetIKRotation(AvatarIKGoal.RightHand, m_PilotAttachment.m_RightHandIK.rotation);

                // 可添加左手
                m_Animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, 1.0f);
                m_Animator.SetIKRotationWeight(AvatarIKGoal.LeftHand, 1.0f);
                m_Animator.SetIKPosition(AvatarIKGoal.LeftHand, m_PilotAttachment.m_LeftHandIK.position);
                m_Animator.SetIKRotation(AvatarIKGoal.LeftHand, m_PilotAttachment.m_LeftHandIK.rotation);

            }

            */
        }
        else
        {
            // 重置所有 IK 权重／LookAt 权重
            m_Animator.SetLookAtWeight(0f, 0f, 0f, 0f, 0f);
     
            //m_Animator.SetIKPositionWeight(AvatarIKGoal.RightHand, 0f);
            //m_Animator.SetIKRotationWeight(AvatarIKGoal.RightHand, 0f);
           // m_Animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, 0f);
            //m_Animator.SetIKRotationWeight(AvatarIKGoal.LeftHand, 0f);
    
        }
        
    }
    //-----------------------------------
    // 驾驶员瞄准腰部/骨骼对齐：骨骼 = m_AimingPoint，目标 = 摄像机射线
    //-----------------------------------
    //-----------------------------------
    // 驾驶员瞄准：旋转 m_AimingPoint，使 m_AimingVirtualNode 对齐摄像机前方
    //-----------------------------------
    protected override void OnUnitSystemLateUpdate()
    {
        base.OnUnitSystemLateUpdate();

        if (m_UnitCore.GetUnitCoreType() == GameConstants.UnitCoreType.UnitCorePilot)
        {

            HumanoidAiming();
            HumanoidAdjustLowerBody();
        }
    }
    private void HumanoidAiming()
    {
        PilotSystem pilotSys = m_UnitCore.GetPilotSystem();
        PilotAttachment attach = pilotSys.m_PilotAttachment;

        Transform trans = attach.m_AimingPoint;
        Transform virtualNode = attach.m_AimingVirtualNode;

        if (pilotSys.IsAiming() && trans != null && virtualNode != null)
        {
            Vector3 targetPos = CalculateAimTargetPositionSimple();

            // 当前子节点的朝向
            Vector3 virtualForward = virtualNode.forward;

            // 目标方向：从子节点指向摄像机射线目标
            Vector3 dirToTarget = (targetPos - virtualNode.position).normalized;

            // 计算旋转增量，使子节点 forward 指向摄像机方向
            Quaternion deltaRot = Quaternion.FromToRotation(virtualForward, dirToTarget);

            // 将增量作用到父节点（m_AimingPoint）
            trans.rotation = deltaRot * trans.rotation;
        }
        else
        {
            // 非瞄准状态可留空或恢复默认
        }

    }
    //-----------------------------------
    // HumanoidAdjustLowerBody：处理瞄准时上/下半身协调旋转
    //-----------------------------------
    private void HumanoidAdjustLowerBody()
    {
        PilotSystem pilotSys = m_UnitCore.GetPilotSystem();
        PilotAttachment attach = pilotSys.m_PilotAttachment;

        Transform trans = attach.m_AimingPoint;
        Transform virtualNode = attach.m_AimingVirtualNode;
        if (pilotSys.IsAiming() && trans != null && virtualNode != null)
        {
            //-----------------------------------
            // 计算摄像机与角色前方的偏差角
            //-----------------------------------
            Vector3 cameraForward = LevelCameraManager.Instance.GetCamera().transform.forward;
            cameraForward.y = 0;
            cameraForward.Normalize();

            Vector3 characterForward = m_UnitCore.transform.forward;
            float yawDelta = Vector3.SignedAngle(characterForward, cameraForward, Vector3.up);
            float absYawDelta = Mathf.Abs(yawDelta);
            float yawThreshold = 45.0f;

            //-----------------------------------
            // 超出阈值：触发转身动画或直接旋转
            //-----------------------------------
            if (absYawDelta > yawThreshold)
            {
                // 计算目标方向
                Vector3 targetDir = new Vector3(cameraForward.x, 0.0f, cameraForward.z);
                Quaternion targetRot = Quaternion.LookRotation(targetDir, Vector3.up);

                // 判断使用哪种转身机制
                if (GetUnitCore().GetUnitData().m_TurnLocomotionType == UnitTurnLocomotionType.Non)
                {
                    // 非动画驱动：直接旋转
                    GetUnitCore().transform.rotation = Quaternion.RotateTowards(
                        GetUnitCore().transform.rotation,
                        targetRot,
                        GetUnitCore().GetUnitData().m_RotateSpeed * Time.deltaTime
                    );

                    // 冷却检查 + 处于移动状态时触发一次转身动画
                    if (m_CurTurnCooldown > m_TurnCooldown && IsAnimState(AnimatorNameID.StateName.Move, 0))
                    {
                        float turnValue = (yawDelta / GetUnitCore().GetAttachment().m_RotateLocoDegree) * 250.0f;
                        turnValue = Mathf.Clamp(turnValue, -1.0f, 1.0f);

                        PlayAnimFloat(AnimatorNameID.ParamName.TurnValue, turnValue);
                        PlayAnimTrigger(AnimatorNameID.ParamName.Turn);

                        m_CurTurnCooldown = 0.0f;
                    }
                }
                else if (m_CurTurnCooldown > m_TurnCooldown &&
                         IsAnimState(AnimatorNameID.StateName.Move, 0) &&
                         Mathf.Abs(yawDelta) > 15.0f)
                {
                    // UnitTurnLocomotionType 非 Non：足够角度时触发动画
                    float turnValue = yawDelta / GetUnitCore().GetAttachment().m_RotateLocoDegree;
                    turnValue = Mathf.Clamp(turnValue, -1.0f, 1.0f);

                    PlayAnimFloat(AnimatorNameID.ParamName.TurnValue, turnValue);
                    PlayAnimTrigger(AnimatorNameID.ParamName.Turn);

                    m_CurTurnCooldown = 0.0f;
                }
            }
            else
            {
                // 阈值内：只上半身随镜头旋转
                // （上半身对齐逻辑在 OnUnitSystemLateUpdate 中继续执行）
            }
        }
    }
}
