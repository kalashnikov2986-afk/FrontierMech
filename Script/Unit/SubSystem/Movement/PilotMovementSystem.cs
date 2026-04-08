using System;
using UnityEngine;
public class PilotMovementSystem : PlayerMovementSystem
{
    private float m_CameraYaw = 0f;
    private float m_CameraPitch = 0f;

    protected bool m_IsGrounded;
    protected Vector3 m_Velocity;
    protected override void OnInitialize()
    {
        base.OnInitialize();
        m_CameraYaw = 0f;
        m_CameraPitch = 0f;
        m_IsGrounded = false;
        m_Velocity = Vector3.zero;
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

    }
    protected override void OnUnitSystemDestroy()
    {
        base.OnUnitSystemDestroy();
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.EnterVehicleEvent, OnEnterVehicle);
    }
    protected override void OnUnitSystemUpdate()
    {
        Vector3 dMove = Vector3.zero;
        dMove = UpdateInput();
        ApplyMove(dMove * Time.deltaTime * m_UnitCore.GetBasicSystem().GetMoveSpeed() + m_FrameAccumulatedMove);
        m_FrameAccumulatedMove = Vector3.zero;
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

        // Check if Shift is pressed to increase movement speed
        //float speedMultiplier = GlobalInputManager.Instance.m_ShiftKeyValue ? m_SprintMultiplier : 1.0f;

        // Handle rotation via mouse input (MouseMove)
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
            if (LevelCameraManager.Instance.GetViewMode() == LevelCameraManager.ViewMode.TPS
                || LevelCameraManager.Instance.GetViewMode() == LevelCameraManager.ViewMode.FPS)
            {
                float yawChange = GlobalInputManager.Instance.m_MouseDelta.x * rotationSpeedMouse + GlobalInputManager.Instance.m_JoystickDelta.x * m_JoystickSensitivity;
                m_CameraYaw += yawChange;

                //Vector3 yawRotation = new Vector3(0, InputManager.Instance.m_MouseDelta.x * rotationSpeed, 0);
                //m_CharacterController.transform.Rotate(yawRotation);
                float invertMouseY = 1.0f;
                if (GameConstants.m_InvertMouseY)
                    invertMouseY = -1.0f;
                float invertGamePadY = 1.0f;
                if (GameConstants.m_InvertGamePadMouseY)
                    invertGamePadY = -1.0f;
                float pitchChange = -(GlobalInputManager.Instance.m_MouseDelta.y * invertMouseY * rotationSpeedMouse + GlobalInputManager.Instance.m_JoystickDelta.y * invertGamePadY * m_JoystickSensitivity);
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

    public override bool PlanMove(Vector3 destination, Action<bool> func)
    {
        Debug.Log("PlanMove " + destination);
        Debug.Assert(IsEnableSubSystem());
        return false;
    }

    protected override void ApplyMove(Vector3 dMove)
    {
        if (!IsEnableSubSystem())
            return;
        dMove += m_Velocity * Time.deltaTime;
        m_IsGrounded = m_CharacterController.isGrounded;
        if (m_IsGrounded && m_Velocity.y < 0)
        {
            m_Velocity.y = -2f;  // Keeps the character grounded
        }
        if (m_UnitCore.GetUnitData().m_MovementType == UnitMovementType.Vehicle
                || m_UnitCore.GetUnitData().m_MovementType == UnitMovementType.Biped)
            m_Velocity.y += GameConstants.GravityValue * Time.deltaTime;
        m_CharacterController.Move(dMove);
        m_UnitCore.UpdatePosition();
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
    protected override void OnUnitSystemEnable(bool bEnable)
    {
        m_CharacterController.enabled = bEnable;
    }
    private void OnEnterVehicle(CustomEventData arg)
    {
        EnterVehicleEventData evt = (EnterVehicleEventData)arg;
        EnableSubSystem(evt.m_Enter);
    }
}
