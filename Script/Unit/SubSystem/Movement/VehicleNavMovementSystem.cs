using UnityEngine;
public class VehicleNavMovementSystem : NavMeshMovementSystem
{
    private Vector3 m_LastPosition;
    private float m_StuckTimer = 0f;
    private const float STUCK_CHECK_INTERVAL = 1.5f;
    private const float STUCK_MOVE_THRESHOLD = 0.1f;
    private const float REVERSE_DURATION = 0.5f;
    private float m_ReverseTimer = 0f;
    private float m_CurrentSpeed = 0f;

    private float m_MaxForwardSpeed = 6f;
    private float m_MaxReverseSpeed = -3f;
    private float m_Acceleration = 10f;
    private float m_Deceleration = 8f;
    private float m_TurnSpeedRate = 0.01f;

    private Quaternion m_LastRotation;
    private float m_TurnAnimParam = 0f;

    protected override void OnUnitSystemAwake()
    {
        base.OnUnitSystemAwake();
        m_MaxForwardSpeed = m_UnitCore.GetBasicSystem().GetMoveSpeed();
        m_MaxReverseSpeed = -m_UnitCore.GetBasicSystem().GetMoveSpeed() * 0.5f;
        m_Acceleration = m_UnitCore.GetUnitData().m_Acceleration * 0.4f;
        m_Deceleration = m_UnitCore.GetUnitData().m_Acceleration * 0.4f;
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.EnterVehicleEvent, OnEnterVehicle);
    }

    protected override void OnUnitSystemDestroy()
    {
        base.OnUnitSystemDestroy();
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.EnterVehicleEvent, OnEnterVehicle);
    }


    protected override void ApplyMove(Vector3 dMove)
    {
        if (!IsEnableSubSystem()) return;

        Vector3 desiredDir = m_NavMeshAgent.steeringTarget - GetPosition();
        desiredDir.y = 0;
        if (desiredDir.sqrMagnitude < 0.01f)
            desiredDir = GetForward();

        desiredDir.Normalize();
        Quaternion targetRot = Quaternion.LookRotation(desiredDir);
        float rotateSpeed = m_UnitCore.GetUnitData().m_RotateSpeed;

        // ----- STUCK CHECK -----
        m_StuckTimer += Time.deltaTime;
        if (m_StuckTimer >= STUCK_CHECK_INTERVAL)
        {
            float movedDist = Vector3.Distance(m_LastPosition, GetPosition());
            if (movedDist < STUCK_MOVE_THRESHOLD)
            {
                m_ReverseTimer = REVERSE_DURATION;
            }
            m_LastPosition = GetPosition();
            m_StuckTimer = 0f;
        }

        bool isReversing = m_ReverseTimer > 0f;
        if (isReversing)
            m_ReverseTimer -= Time.deltaTime;

        Vector3 forward = GetForward();
        float angleDiff = Quaternion.Angle(GetRotation(), targetRot);

        // ----- ACCELERATION LOGIC -----
        float targetSpeed = 0f;

        if (!m_UnitCore.GetUnitData().m_bUseSteeringInplace)
        {
            if (isReversing)
            {
                targetSpeed = m_MaxReverseSpeed;
            }
            else if (angleDiff < 90f)
            {
                targetSpeed = m_MaxForwardSpeed;
            }
            // else stay stopped
        }
        else
        {
            targetSpeed = m_MaxForwardSpeed;
        }

        // Accelerate or decelerate toward targetSpeed
        float accel = (Mathf.Abs(targetSpeed) > Mathf.Abs(m_CurrentSpeed)) ? m_Acceleration : m_Deceleration;
        m_CurrentSpeed = Mathf.MoveTowards(m_CurrentSpeed, targetSpeed, accel * Time.deltaTime);

        // ----- ROTATE ONLY WHILE MOVING -----
        if(!m_UnitCore.GetUnitData().m_bUseSteeringInplace)
        {
            if (Mathf.Abs(m_CurrentSpeed) > 0.1f)
            {
                Quaternion newRot = Quaternion.RotateTowards(GetRotation(), targetRot, rotateSpeed * Mathf.Abs(m_CurrentSpeed * m_TurnSpeedRate) * Time.deltaTime);
                SetRotation(newRot);
            }
        }
        else
        {
            Quaternion newRot = Quaternion.RotateTowards(GetRotation(), targetRot, rotateSpeed * Time.deltaTime);
            SetRotation(newRot);
        }

        

        // ----- APPLY MOVEMENT -----
        dMove = forward * m_CurrentSpeed * Time.deltaTime;
        if (m_UnitCore.GetUnitData().m_MovementType == UnitMovementType.Vehicle
                || m_UnitCore.GetUnitData().m_MovementType == UnitMovementType.Biped)
            dMove.y += GameConstants.GravityValue * Time.deltaTime;

        m_CharacterController.Move(dMove);
        m_NavMeshAgent.nextPosition = m_UnitCore.transform.position;

        //Animation
        float deltaYaw = Quaternion.Angle(m_LastRotation, GetRotation());
        Vector3 currentForward = GetForward();
        Vector3 lastForward = m_LastRotation * Vector3.forward;

        // Determine sign of yaw (clockwise vs counterclockwise)
        float turnDirection = Vector3.SignedAngle(lastForward, currentForward, Vector3.up);
        m_TurnAnimParam = turnDirection / Time.deltaTime; // Degrees per second (signed)

        m_LastRotation = GetRotation(); // Update for next frame

        m_UnitCore.GetAnimatorSystem().PlayAnimFloat(AnimatorNameID.ParamName.SpeedX, -m_TurnAnimParam / m_UnitCore.GetUnitData().m_RotateSpeed);
        m_UnitCore.GetAnimatorSystem().PlayAnimFloat(AnimatorNameID.ParamName.SpeedY, m_CurrentSpeed / m_UnitCore.GetBasicSystem().GetMoveSpeed());
    }
    private void OnEnterVehicle(CustomEventData arg)
    {
        EnterVehicleEventData evt = (EnterVehicleEventData)arg;
        EnableSubSystem(!evt.m_Enter);
        /*
        if (evt.m_Enter)
        {
            Anchor(null);
        }
        else
        {

        }
        */
    }
}
