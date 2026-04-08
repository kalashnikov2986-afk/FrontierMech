using System;
using System.Collections.Generic;
using UnityEngine;
public abstract class MovementSystemBase : UnitSystemBase
{
    protected CharacterController m_CharacterController;
    protected Vector3 m_Destination = Vector3.zero;
    protected bool m_bStopped = true;
    protected Action<bool> m_MoveFinishCB = null;
    protected Vector3 m_LookAtPos = Vector3.zero;
    protected bool m_bHasLookAtPos = false;
    protected bool m_bEnableLookAt = true;
    protected bool m_bUpdatePosition = true;
    protected bool m_bUpdateRotation = true;
    protected bool m_bAllowRotateWhenUsingSkill = true;
    
    protected bool m_bJumping = false;
    protected Vector3 m_StartPos;
    protected Vector3 m_EndPos;
    protected Vector3 m_AnimatorDeltaMove;
    protected bool m_bAnimatorApplyMove = true;
    protected Vector3 m_FrameAccumulatedMove;
    private bool m_bLockFacingTarget = false;

    private float m_FlyFloatTimer = 0;

    private float m_CurrentAimAdjustmentAngle = 0f; // Add this to your class
    protected Transform m_AnchorParent;
    protected Vector3 m_LastPlatformPos;
    protected Quaternion m_LastPlatformRot;
    protected override void OnInitialize()
    {
        m_Destination = m_UnitCore.transform.position;
        m_bStopped = true;
        m_MoveFinishCB = null;
        m_LookAtPos = Vector3.zero;
        m_bHasLookAtPos = false;
        m_bUpdatePosition = true;
        m_bUpdateRotation = true;
        m_bAllowRotateWhenUsingSkill = true;
        m_FlyFloatTimer = UnityEngine.Random.Range(0, 100.0f);
    }
    protected override void OnUninitialize()
    {
        
    }
    protected override void OnUnitSystemAwake()
    {
        base.OnUnitSystemAwake();
        m_CharacterController = m_UnitCore.GetAttachment().m_CharacterController;
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.DeadEvent, OnDead);
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.DownedEvent, OnDowned);
    }
    protected override void OnUnitSystemDestroy()
    {
        base.OnUnitSystemDestroy();
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.DeadEvent, OnDead);
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.DownedEvent, OnDowned);
    }
    public virtual void SetSprint(bool v)
    {
        
    }

    protected override void OnUnitSystemUpdate()
    {
        bool reachDest = HasReachedDestination();
        if (reachDest)
        {
            if (m_MoveFinishCB != null)
            {
                Action<bool> act = m_MoveFinishCB;
                m_MoveFinishCB = null;
                act.Invoke(true);
            }
        }

        ApplyMove(m_AnimatorDeltaMove + m_FrameAccumulatedMove);
        m_AnimatorDeltaMove = Vector3.zero;
        m_FrameAccumulatedMove = Vector3.zero;

        //飞行高度变化
        m_FlyFloatTimer += Time.deltaTime;
        // Apply sine-based vertical motion to model only
        if (m_UnitCore.GetUnitData().m_MovementType == UnitMovementType.Fly && m_UnitCore.GetAttachment().m_AnimatorSwitcher.GetAnimator() != null)
        {
            float yOffset = Mathf.Sin(m_FlyFloatTimer * m_UnitCore.GetUnitData().m_FlyFloatFrequency) * m_UnitCore.GetUnitData().m_FlyFloatAmplitude;
            m_UnitCore.GetAttachment().m_AnimatorSwitcher.GetAnimator().transform.localPosition = new Vector3(0, yOffset, 0);
        }
    }
    public virtual void UpdateRotation(bool v)
    {
        //Debug.Log("UpdateRotation:" + v);
        m_bUpdateRotation = v;
    }
    public bool IsUpdateRotation()
    {
        return m_bUpdateRotation;
    }
    public virtual void UpdatePosition(bool v)
    {
        m_bUpdatePosition = v;
    }
    public bool IsUpdatePosition()
    {
        return m_bUpdatePosition;
    }
    public virtual bool PlanMove(Vector3 destination, Action<bool> func)
    {
        Debug.Assert(IsEnableSubSystem());
        if (!m_UnitCore.GetBasicSystem().CanMove())
            return false;
        if (ShouldMove(destination))
        {
            m_bStopped = false;
        }
        
        if (m_MoveFinishCB != null)
        {
            Action<bool> act = m_MoveFinishCB;
            m_MoveFinishCB = null;
            act.Invoke(false);
        }
        m_Destination = destination;
        m_MoveFinishCB = func;
        return true;
    }

    public virtual void SetAnimatorMove(Vector3 dMove)
    {
        m_AnimatorDeltaMove = dMove;
    }

    protected virtual void ApplyMove(Vector3 dMove)
    {
        if (!IsEnableSubSystem())
            return;
        if (!m_UnitCore.GetBasicSystem().CanMove())
        {
            dMove = Vector3.zero;
        }
        m_CharacterController.Move(dMove);
        if (dMove.magnitude > GameConstants.UpdateGridThreshold)
            m_UnitCore.UpdatePosition();
    }
    public void ClearLookAtPos()
    {
        m_bHasLookAtPos = false;

    }
    public void SetLookAt(Vector3 lookAtPos)
    {
        m_bHasLookAtPos = true;
        m_LookAtPos = lookAtPos;

    }
    public bool HasLookAtPos()
    {
        return m_bHasLookAtPos && m_bEnableLookAt;
    }
    public Vector3 GetLookAtPos()
    {
        return m_LookAtPos;
    }
    //public virtual void SetDesiredRotation(float degree) { }

    //public virtual float GetDesiredRotation() { return 0; }

    public virtual void SetLockFacingTarget(bool v) { m_bLockFacingTarget = v; }

    public virtual bool GetLockFacingTarget() { return m_bLockFacingTarget; }

    public void AllowRotate(bool v)
    {
        m_bAllowRotateWhenUsingSkill = v;
    }
    public bool GetAllowRotate()
    {
        //return true;
        return m_bAllowRotateWhenUsingSkill;
    }
    private void OnDead(CustomEventData eventData)
    {
        DeadEventData evt = (DeadEventData)eventData;
        if(evt.m_Phase == DeadEventData.Phase.PreDead)
        {
            Stop();
        }
    }
    private void OnDowned(CustomEventData eventData)
    {
        DownedEventData evt = (DownedEventData)eventData;
        Stop();
    }
    public virtual bool HasReachedDestination()
    {
        if(m_UnitCore.GetBasicSystem().GetMoveSpeed() <= 0.0001f)
        {
            m_bStopped = true;
            return m_bStopped;
        }
        if(m_bStopped == false)
        {
            Vector3 pos = m_UnitCore.GetPosition();
            Vector3 dest = m_Destination;
            float dist = Utility.PlaneDistance(pos, dest);// Vector3.Distance(pos, dest);

            if (dist < m_UnitCore.GetUnitData().m_StopDistance * (1.0f + GameConstants.StopAvoidJitter))
            {
                m_bStopped = true;
            }
        }
        return m_bStopped;
    }

    public virtual bool ShouldMove(Vector3 dest)
    {
        Vector3 pos = m_UnitCore.GetPosition();
        float dist = Vector3.Distance(pos, dest);

        if (dist > m_UnitCore.GetUnitData().m_StopDistance)
        {
            return true;
        }
        return false;
    }

    public virtual void Stop()
    {
        //Debug.Assert(IsEnableSubSystem());
        m_bStopped = true;
        if (m_MoveFinishCB != null)
        {
            Action<bool> act = m_MoveFinishCB;
            m_MoveFinishCB = null;
            act.Invoke(false);
        }
        m_MoveFinishCB = null;
        m_Destination = m_UnitCore.GetPosition();
    }

    public bool IsTeleportUnit()
    {
        return m_UnitCore.GetBasicSystem().GetMoveSpeed() < 0.001f || m_UnitCore.GetBasicSystem().GetMoveSpeed() > 1024.0f;
    }

    public void SetRotation(Quaternion rot)
    {
        m_UnitCore.transform.rotation = rot;
    }

    public virtual void SetPosition(Vector3 pos)
    {
        m_CharacterController.enabled = false;
        m_UnitCore.transform.position = pos;
        m_CharacterController.enabled = true;
        m_UnitCore.UpdatePosition();
    }

    public Quaternion GetRotation()
    {
        return m_UnitCore.transform.rotation;
    }

    public Vector3 GetPosition()
    {
        return m_UnitCore.transform.position;
    }

    public Vector3 GetForward()
    {
        return m_UnitCore.transform.forward;
    }
    public virtual Vector3 GetDesiredVelocity()
    {

        if (HasReachedDestination())
        {
            return Vector3.zero;
        }
        else
        {
            Vector3 vecMove = m_Destination - m_UnitCore.GetPosition();
            float speed = m_UnitCore.GetBasicSystem().GetMoveSpeed();
            return ClampVelocity(vecMove.normalized * speed);
        }
    }
    protected Vector3 ClampVelocity(Vector3 velocity)
    {
        // First, we calculate the direction of movement in terms of forward, right (strafe), and up (Y-axis).
        Vector3 localVelocity = m_UnitCore.transform.InverseTransformDirection(velocity); // Transform to local space

        // Forward/backward and strafe velocities in local space
        float forwardVelocity = localVelocity.z;  // Z-axis corresponds to forward/backward
        float strafeVelocity = localVelocity.x;   // X-axis corresponds to strafe
        float speed = m_UnitCore.GetBasicSystem().GetMoveSpeed();
        // Clamp forward/backward speed
        if (forwardVelocity > 0)
        {
            forwardVelocity = Mathf.Min(forwardVelocity, speed);  // Moving forward
        }
        else if (forwardVelocity < 0)
        {
            forwardVelocity = Mathf.Max(forwardVelocity, -speed);  // Moving backward
        }

        // Clamp strafe speed (always positive, no matter direction)
        strafeVelocity = Mathf.Clamp(strafeVelocity, -speed, speed);

        // Rebuild the velocity with the clamped values, and convert it back to world space
        localVelocity.z = forwardVelocity;
        localVelocity.x = strafeVelocity;

        // Convert back to world space and return the velocity
        return m_UnitCore.transform.TransformDirection(localVelocity);
    }

    public virtual float GetDesiredSpeed()
    {
        if (HasReachedDestination())
        {
            return 0;
        }
        else
        {
            return m_UnitCore.GetBasicSystem().GetMoveSpeed();
        }
    }
    public virtual float GetSpeed()
    {
        return m_UnitCore.GetBasicSystem().GetVelocity().magnitude;
    }
    public Vector3 GetDestination()
    {
        return m_Destination;
    }

    public virtual bool ShouldJump()
    {
        return false;
    }
    public virtual void StartJump(Action landCallback)
    {

    }

    public void EnableAnimatorApplyMove(bool b)
    {
        m_bAnimatorApplyMove = b;
    }
    public bool IsEnableAnimatorApplyMove()
    {
        return m_bAnimatorApplyMove;
    }
    public void EnableLookAt(bool v)
    {
        m_bEnableLookAt = v;
    }
    Quaternion RotateTowards(Quaternion from, Quaternion to, float rotateSpeed)
    {
        float angle = Quaternion.Angle(from, to);
        if (angle == 0)
        {
            return to;
        }
        float t = Mathf.Min(1f, rotateSpeed * Time.deltaTime / angle);
        return Quaternion.RotateTowards(from, to, rotateSpeed * Time.deltaTime);
    }
    protected void RotateTowardsTarget(Vector3 targetPosition)
    {
        var attachment = m_UnitCore.GetAttachment();
        var unitData = m_UnitCore.GetUnitData();

        //-----------------------------------
        // Yaw（世界空间）
        //-----------------------------------
        Transform yawNode = attachment.m_BodyRotateYawNode;
        if (yawNode == null)
            return;

        Vector3 dirYaw = targetPosition - yawNode.position;
        dirYaw.y = 0f;

        if (dirYaw.sqrMagnitude > 0.0001f)
        {
            Quaternion targetYawRotation = Quaternion.LookRotation(dirYaw.normalized) * attachment.m_RotationOffsetYaw;
            yawNode.rotation = Quaternion.RotateTowards(
                yawNode.rotation,
                targetYawRotation,
                unitData.m_RotateSpeed * Time.deltaTime
            );
        }

        //-----------------------------------
        // Pitch（Yaw 局部空间）
        //-----------------------------------
        Transform pitchNode = attachment.m_BodyRotatePitchNode;
        if (pitchNode == null)
            return;

        Vector3 dirWorld = targetPosition - pitchNode.position;

        // 关键：Pitch 一定在 Yaw 的局部空间解算
        Vector3 dirLocal = yawNode.InverseTransformDirection(dirWorld);

        if (dirLocal.sqrMagnitude < 0.0001f)
            return;

        Quaternion targetLocalPitchRotation =
            Quaternion.LookRotation(dirLocal.normalized, Vector3.up) *
            attachment.m_RotationOffsetPitch;

        //-----------------------------------
        // 取 Pitch（X 轴）
        //-----------------------------------
        float targetPitch =
            Utility.NormalizeAngle(targetLocalPitchRotation.eulerAngles.x);

        //-----------------------------------
        // 技能修正角（你原来的逻辑）
        //-----------------------------------
        float aimAdjustmentTarget =
            m_UnitCore.GetSkillSystem().GetAimAdjustmentAngle();

        m_CurrentAimAdjustmentAngle = Mathf.MoveTowards(
            m_CurrentAimAdjustmentAngle,
            aimAdjustmentTarget,
            90f * Time.deltaTime
        );

        float finalPitch = targetPitch + m_CurrentAimAdjustmentAngle;

        //-----------------------------------
        // 构造最终 Pitch（只动 X）
        //-----------------------------------
        Quaternion finalLocalRotation =
            Quaternion.Euler(finalPitch, 0f, 0f);

        //-----------------------------------
        // 平滑应用（保留你的 Slerp）
        //-----------------------------------
        pitchNode.localRotation = Quaternion.Slerp(
            pitchNode.localRotation,
            finalLocalRotation,
            5.0f * Time.deltaTime
        );
    }

    protected override void OnUnitSystemLateUpdate()
    {
        if(m_UnitCore.GetAttachment().m_bTurret)
        {
            if(!m_UnitCore.GetBasicSystem().IsControlledByPlayer())
            {
                bool hasLookAt = HasLookAtPos();
                Vector3 lookAt = GetLookAtPos();
                if (hasLookAt)
                {
                    RotateTowardsTarget(lookAt);
                }
            }
            else
            {
                UnitAttachment attachment = m_UnitCore.GetAttachment();

                Transform yawNode = attachment.m_BodyRotateYawNode;
                Transform pitchNode = attachment.m_BodyTurretRotatePitchNode;

                Camera cam = Camera.main;
                if (cam != null && yawNode != null)
                {
                    // 1) 只取摄像机水平 yaw
                    Vector3 camForward = cam.transform.forward;
                    camForward.y = 0f;

                    if (camForward.sqrMagnitude > 0.0001f)
                    {
                        Quaternion camYawRot = Quaternion.LookRotation(camForward.normalized, Vector3.up);

                        // 2) 先对齐摄像机 yaw，再乘“玩家炮塔 yaw 偏移”
                        //    (乘法顺序很重要：cameraYaw * offset 表示先对齐再修正) :contentReference[oaicite:2]{index=2}
                        Quaternion targetYaw = camYawRot * attachment.m_RotationOffsetYaw;

                        yawNode.rotation = targetYaw;
                    }
                }

                if (cam != null && yawNode != null && pitchNode != null)
                {
                    Vector3 targetPos = cam.transform.position + cam.transform.forward * 300f;

                    Vector3 dirWorld = targetPos - pitchNode.position;
                    Vector3 dirLocal = yawNode.InverseTransformDirection(dirWorld);

                    if (dirLocal.sqrMagnitude > 0.0001f)
                    {
                        dirLocal.Normalize();

                        // 1) 俯仰轴：统一到 yawNode 局部空间
                        Vector3 pitchAxis =
                            yawNode.InverseTransformDirection(
                                pitchNode.TransformDirection(attachment.m_PlayerTurretPitchAxisLocal)
                            ).normalized;

                        // 2) 参考前向：用“中立姿态下的前向”，而不是硬写 Vector3.forward
                        //    否则当 pitchAxis 恰好接近 forward 时，ProjectOnPlane 可能退化为 0 向量导致整段跳过
                        Vector3 refForward = (attachment.m_RotationOffsetPitch * Vector3.forward).normalized;

                        // 3) 投影到“垂直 pitchAxis 的平面”上（SignedAngle 不会自动投影）:contentReference[oaicite:3]{index=3}
                        Vector3 refProj = Vector3.ProjectOnPlane(refForward, pitchAxis);
                        Vector3 dirProj = Vector3.ProjectOnPlane(dirLocal, pitchAxis);

                        if (refProj.sqrMagnitude > 0.0001f && dirProj.sqrMagnitude > 0.0001f)
                        {
                            refProj.Normalize();
                            dirProj.Normalize();

                            // 4) 得到带符号角度（范围 -180..180）:contentReference[oaicite:4]{index=4}
                            float pitchDeg = Vector3.SignedAngle(refProj, dirProj, pitchAxis);

                            // 5) 绝对设定：AngleAxis + Offset（不累加）
                            pitchNode.localRotation = Quaternion.AngleAxis(pitchDeg, pitchAxis) * attachment.m_RotationOffsetPitch;
                        }
                    }
                }
            }
        }
        if (!m_AnchorParent)
            base.OnUnitSystemLateUpdate();
        else
        {
            // 平台增量
            Vector3 deltaPos = m_AnchorParent.position - m_LastPlatformPos;
            Quaternion deltaRot = m_AnchorParent.rotation * Quaternion.Inverse(m_LastPlatformRot);

            // 选择平台上的一个枢轴（通常用平台 Transform 的位置即可）
            Vector3 pivot = m_AnchorParent.position;

            // 旋转引起的位置变化（绕 pivot 旋转）
            Vector3 curPos = m_UnitCore.GetPosition();
            Vector3 rotatedPos = deltaRot * (curPos - pivot) + pivot;

            // 总跟随增量 = 旋转位移 + 平台平移
            Vector3 totalDelta = (rotatedPos - curPos) + deltaPos;

            // 瞬移保护：平台大跳动时直接同步（避免穿透/弹飞）
            const float teleportDistSqr = 100.0f; // 阈值自行调整
            if (totalDelta.sqrMagnitude > teleportDistSqr && false)
            {
                m_CharacterController.enabled = false;
                m_UnitCore.transform.position = m_UnitCore.transform.position + deltaPos;
                m_CharacterController.enabled = true;
            }
            else
            {
                // 正常跟随：先 Move 位移，再附加旋转
                if (totalDelta.sqrMagnitude > 0.0f)
                    m_CharacterController.Move(totalDelta);
            }
            // 刷新参考位姿
            m_LastPlatformPos = m_AnchorParent.position;
            m_LastPlatformRot = m_AnchorParent.rotation;
        }
    }
  
    //public virtual void SetMaxSpeedRate(float speed){}
  
    public void AddFrameAccumulatedMove(Vector3 dMove)
    {
        m_FrameAccumulatedMove += dMove;
    }
     public virtual bool IsAnchered()
    {
        return m_AnchorParent;
    }
    /*
    public virtual void Anchor(Transform parent)
    {
        if (m_AnchorParent == parent)
            return;
        m_AnchorParent = parent;
        if (parent != null)
        {
            Stop();
            m_LastPlatformPos = parent.position;
            m_LastPlatformRot = parent.rotation;
        }
    }
    */
    public virtual void Mount(Transform mountTransform)
    {
        if (mountTransform)
        {
            Stop();
        }
    }
    //-----------------------------------
    // SnapFacingToCameraYawImmediate
    // - 立即把角色朝向对齐到摄像机“水平朝向”（只对齐Yaw，忽略Pitch）
    //-----------------------------------
    public void SnapFacingToCameraYawImmediate()
    {
        Camera cam = LevelCameraManager.Instance.GetCamera();
        if (cam == null)
            return;

        // 摄像机前向投影到水平面（等价于 forward.y = 0，但更通用）
        Vector3 camForward = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up);
        if (camForward.sqrMagnitude < 0.0001f)
            return;

        Quaternion targetRot = Quaternion.LookRotation(camForward.normalized, Vector3.up);
        m_UnitCore.transform.rotation = targetRot;
    }
    public void SnapFacingToTargetImmediate(Vector3 targetWorldPos)
    {
        Transform tr = GetUnitCore().transform;

        Vector3 dir = targetWorldPos - tr.position;
        dir.y = 0.0f;

        if (dir.sqrMagnitude <= GameConstants.kEps)
            return;

        Quaternion rot = Quaternion.LookRotation(dir.normalized, Vector3.up);
        tr.rotation = rot;
    }
}

public class PlayerMovementSystem : MovementSystemBase
{

}

public class AIMovementSystem : MovementSystemBase
{
    public virtual void SetFlyHeight(float y){}
    public virtual void ResetFlyHeight(){}

    public virtual bool HasPath(){ return true; }

    /*
    public virtual Vector3 GetNavVelocity()
    {
        return Vector3.zero;
    }
    */
}
