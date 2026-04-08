using System;
using UnityEngine;

public class PlayerControlMovementSystem : PlayerMovementSystem
{
    private float m_CameraYaw = 0f;
    private float m_CameraPitch = 0f;

    protected bool m_IsGrounded;
    protected Vector3 m_Velocity;

    protected Vector3 m_Movement;
    protected Vector3 m_Direction;

    private bool m_bEnableMovement = true;
    //private float m_LastAimYawDelta;

    protected override void OnInitialize()
    {
        base.OnInitialize();
        m_CameraYaw = 0f;
        m_CameraPitch = 0f;
        m_IsGrounded = false;
        m_Velocity = Vector3.zero;
        m_Movement = Vector3.zero;
        m_Direction = Vector3.zero;
    }
    protected override void OnUninitialize()
    {
        base.OnUninitialize();
    }
    protected override void OnUnitSystemAwake()
    {
        base.OnUnitSystemAwake();
        m_CameraPitch = 0;
        m_CameraYaw = 0;
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.EnterVehicleEvent, OnEnterVehicle);
        if(!m_UnitCore.GetBasicSystem().CanMove())
        {
            EnableMovement(false);
        }
    }
    protected override void OnUnitSystemDestroy()
    {
        base.OnUnitSystemDestroy();
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.EnterVehicleEvent, OnEnterVehicle);
    }
    public void EnableMovement(bool enable)
    {
        m_bEnableMovement = enable;
        if (m_bEnableMovement)
        {
            m_CharacterController.enabled = true;
        }
        else
        {
            m_CharacterController.enabled = false;
        }
    }
    public bool IsEnableMovement()
    {
        return m_bEnableMovement;
    }
   
    protected override void OnUnitSystemUpdate()
    {
        m_Movement = UpdateInput();
        Vector3 forward = LevelCameraManager.Instance.GetCamera().transform.forward;
        forward.y = 0;
        forward.Normalize();
        m_Direction = forward;
        if (m_UnitCore.GetMountSystem() != null && m_UnitCore.GetMountSystem().IsMounted())
        {
            m_Movement = Vector3.zero;
            return;
        }
            
        if (m_bAnimatorApplyMove)
        {
            ApplyMove(m_AnimatorDeltaMove + m_FrameAccumulatedMove);
            m_AnimatorDeltaMove = Vector3.zero;
            m_FrameAccumulatedMove = Vector3.zero;
        }
        else
        {
            ApplyMove(m_FrameAccumulatedMove);
            m_AnimatorDeltaMove = Vector3.zero;
            m_FrameAccumulatedMove = Vector3.zero;
        }
        
        if(!IsEnableMovement())
        {
            m_UnitCore.UpdatePosition();
        }
    }
    private Vector3 UpdateInput()
    {
        if (LevelCombatLevelManager.Instance != null && LevelCombatLevelManager.Instance.m_LevelCombatPhaseSwitcher.GetCurPhaseEnum() != CombatLevelPhase.Phase.GamePlayPhase)
        {
            return Vector3.zero;
        }

        //LevelCombatLevelManager.Instance.m_LevelCombatPlayerControl.IsEnableControl(out bool bRotate, out bool bFireAndMovement);
        // Get WASD input direction
        Vector3 forward = Camera.main.transform.forward;
        forward.y = 0;
        forward.Normalize();
        Vector3 right = Camera.main.transform.right;
        right.y = 0;
        right.Normalize();
        Vector2 inputMoveDirection = GlobalInputManager.Instance.m_MoveDirection;
        Vector3 moveDirection = right * inputMoveDirection.x + forward * inputMoveDirection.y;
        moveDirection = moveDirection.normalized;  // Normalize to prevent faster diagonal movement
        if (!m_UnitCore.GetBasicSystem().CanMove())
        {
            moveDirection = Vector3.zero;
        }
        float mouseSensitivity = GameConstants.m_MouseSensitivity;
        if (LevelCameraManager.Instance.IsAim())
            mouseSensitivity = GameConstants.m_ScopeMouseSensitivity;
        float rotationSpeedMouse = mouseSensitivity * Time.deltaTime;

        float m_JoystickSensitivity = GameConstants.m_GamepadSensitivity;
        if (LevelCameraManager.Instance.IsAim())
            m_JoystickSensitivity = GameConstants.m_ScopeGamepadSensitivity;

        float rotationSpeedJoyStick = mouseSensitivity * Time.deltaTime;

        if (GameMain.Instance.IsLockCursor() && GameMain.Instance.IsInputEnable())
        {
            if(LevelCameraManager.Instance.GetViewMode() == LevelCameraManager.ViewMode.TPS 
                || LevelCameraManager.Instance.GetViewMode() == LevelCameraManager.ViewMode.FPS)
            {
                float yawChange = GlobalInputManager.Instance.m_MouseDelta.x * rotationSpeedMouse + GlobalInputManager.Instance.m_JoystickDelta.x * rotationSpeedJoyStick;
                m_CameraYaw += yawChange;

                float invertMouseY = 1.0f;
                if (GameConstants.m_InvertMouseY)
                    invertMouseY = -1.0f;
                float invertGamePadY = 1.0f;
                if (GameConstants.m_InvertGamePadMouseY)
                    invertGamePadY = -1.0f;

                float pitchChange = -(GlobalInputManager.Instance.m_MouseDelta.y * invertMouseY * rotationSpeedMouse + GlobalInputManager.Instance.m_JoystickDelta.y * invertGamePadY * rotationSpeedJoyStick);
                m_CameraPitch = Mathf.Clamp(m_CameraPitch + pitchChange, m_UnitCore.GetAttachment().m_CameraPitchClampMin, m_UnitCore.GetAttachment().m_CameraPitchClampMax); // Clamp the pitch between -90 and 90 degrees

                LevelCameraManager.Instance.RotateCamera(m_CameraYaw, m_CameraPitch);
            }
        }
        if (!GameMain.Instance.IsInputEnable())
        {
            return Vector3.zero;
        }
        return moveDirection;
    }

    protected override void ApplyMove(Vector3 dMove)
    {
        if (!IsEnableSubSystem())
            return;
        //if (!IsEnableMovement())
        //    return;
        dMove += m_Velocity * Time.deltaTime;
        m_IsGrounded = m_CharacterController.isGrounded;
        if (m_IsGrounded && m_Velocity.y < 0)
        {
            m_Velocity.y = -2f;  // Keeps the character grounded
        }
        if (m_UnitCore.GetUnitData().m_MovementType == UnitMovementType.Vehicle
                || m_UnitCore.GetUnitData().m_MovementType == UnitMovementType.Biped)
            m_Velocity.y += GameConstants.GravityValue * Time.deltaTime;
        if(m_UnitCore.GetBasicSystem().CanMove())
            m_CharacterController.Move(dMove);
        m_UnitCore.UpdatePosition();
    }

   
    public override bool PlanMove(Vector3 destination, Action<bool> func)
    {
        Debug.Assert(IsEnableSubSystem());
        Debug.Assert(IsEnableMovement());
        return false;
    }
    public override bool HasReachedDestination()
    {
        return false;
    }
    public override bool ShouldMove(Vector3 dest)
    {
        return false;
    }
    public override void Stop()
    {

    }
    public Vector3 GetMovement()
    {
        return m_Movement;
    }
    public Vector3 GetDirection()
    {
        return m_Direction;
    }

    protected override void OnUnitSystemControllerColliderHit(ControllerColliderHit hit)
    {
        base.OnUnitSystemControllerColliderHit(hit);
        CollideToDestroy ctd = hit.gameObject.GetComponent<CollideToDestroy>();
        if(ctd)
        {
            ctd.OnCollideWithUnit(m_UnitCore);
        }
    }

    private void OnEnterVehicle(CustomEventData arg)
    {
        EnterVehicleEventData evt = (EnterVehicleEventData)arg;
        EnableSubSystem(evt.m_Enter);
        if (evt.m_Enter)
        {
            Vector3 forward = GetUnitCore().transform.forward;
            m_CameraYaw = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
        }
        else
        {
            m_CameraYaw = 0;
        }
    }
    public override void Mount(Transform mountTransform)
    {
        base.Mount(mountTransform);
        if(mountTransform)
        {
            SetPosition(mountTransform.position);
            SetRotation(mountTransform.rotation);
        }
        EnableMovement(!mountTransform);
    }
    //-----------------------------------
    // ResetVerticalVelocity
    // - 悬浮/击退/强制位移等：清掉重力累计，避免解锁瞬间下砸
    //-----------------------------------
    public void ResetVerticalVelocity()
    {
        m_Velocity.y = 0.0f;
    }

    //-----------------------------------
    // ResetAllVelocity (可选)
    //-----------------------------------
    public void ResetAllVelocity()
    {
        m_Velocity = Vector3.zero;
    }
}
