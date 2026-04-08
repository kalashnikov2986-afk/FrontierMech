using System;
using UnityEngine;
using FluffyUnderware.Curvy;

public class SplineMovementSystem : AIMovementSystem
{
    private CurvySpline m_CurvySpline;
    private float m_Distance = 0f;
    private float m_Speed = 3f;

    private bool m_IsMoving = false;
    private bool m_IsPaused = false;

    private Action m_OnSplineMovementFinished;
    private AnimationCurve m_SpeedCurve = null;

    protected override void OnUnitSystemAwake()
    {
        base.OnUnitSystemAwake();
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.DeadEvent, OnDead);
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.DownedEvent, OnDowned);
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.EnterVehicleEvent, OnEnterVehicle);
    }

    protected override void OnUnitSystemDestroy()
    {
        base.OnUnitSystemDestroy();
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.DeadEvent, OnDead);
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.DownedEvent, OnDowned);
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.EnterVehicleEvent, OnEnterVehicle);
    }
    public void StartSplineMovement(CurvySpline spline, float startDistance, float baseSpeed, Action onFinished = null, Action<bool> moveFinishedCB = null, AnimationCurve speedCurve = null)
    {
        m_CurvySpline = spline;
        m_Distance = Mathf.Clamp(startDistance, 0f, spline.Length);
        m_Speed = baseSpeed;
        m_SpeedCurve = speedCurve;
        m_IsMoving = true;
        m_IsPaused = false;
        m_OnSplineMovementFinished = onFinished;
        m_MoveFinishCB = moveFinishedCB;
        OnUnitSystemUpdate();
    }


    public void StopSplineMovement()
    {
        m_IsMoving = false;
        m_IsPaused = false;
    }

    public void PauseSplineMovement() => m_IsPaused = true;
    public void ResumeSplineMovement() => m_IsPaused = false;

    public bool IsPaused => m_IsPaused;
    public bool IsMoving => m_IsMoving && !m_IsPaused;

    protected override void OnUnitSystemUpdate()
    {
        if (!IsMoving || m_CurvySpline == null || !IsEnableSubSystem() || !m_CurvySpline.IsInitialized)
            return;

        float distance01 = m_Distance / m_CurvySpline.Length;
        float curveMultiplier = m_SpeedCurve != null ? m_SpeedCurve.Evaluate(distance01) : 1f;
        float deltaDistance = m_Speed * curveMultiplier * Time.deltaTime;

        m_Distance += deltaDistance;

        if (m_Distance >= m_CurvySpline.Length)
        {
            m_Distance = m_CurvySpline.Length;
            StopSplineMovement();
            m_MoveFinishCB?.Invoke(true);
            m_MoveFinishCB = null;
            m_OnSplineMovementFinished?.Invoke();
            m_OnSplineMovementFinished = null;
            return;
        }

        Vector3 position = m_CurvySpline.InterpolateByDistance(m_Distance, Space.World);
        Vector3 direction = m_CurvySpline.GetTangentByDistance(m_Distance, Space.World);

        SetPosition(position);

        if (m_UnitCore.GetUnitData().m_bLookSpline)
        {
            Quaternion targetRot;

            if (m_UnitCore.GetUnitData().m_bLockPitchRotation)
            {
                Vector3 flatDirection = new Vector3(direction.x, 0, direction.z);
                targetRot = flatDirection.sqrMagnitude > 0.0001f
                    ? Quaternion.LookRotation(flatDirection.normalized, Vector3.up)
                    : GetRotation();
            }
            else
            {
                // Use Up vector from orientation if needed
                Vector3 up = m_CurvySpline.GetOrientationUpFast(m_CurvySpline.DistanceToTF(m_Distance), Space.World);
                targetRot = Quaternion.LookRotation(direction, up);
            }

            Quaternion currentRot = GetRotation();
            Quaternion smoothRot = Quaternion.Slerp(currentRot, targetRot, Time.deltaTime * 10f);
            SetRotation(smoothRot);
        }
    }

    public override bool PlanMove(Vector3 destination, Action<bool> func)
    {
        Debug.LogWarning("SplineMovementSystem: Use StartSplineMovement instead of PlanMove.");
        return false;
    }

    public override bool HasReachedDestination() => !m_IsMoving;
    private void OnDead(CustomEventData arg)
    {
        DeadEventData evt = (DeadEventData)arg;
        if (evt.m_Phase == DeadEventData.Phase.PreDead)
        {
            StopSplineMovement();
        }
    }
    private void OnDowned(CustomEventData arg)
    {
        DownedEventData evt = (DownedEventData)arg;
        StopSplineMovement();
    }
    private void OnEnterVehicle(CustomEventData arg)
    {
        EnterVehicleEventData evt = (EnterVehicleEventData)arg;
        EnableSubSystem(!evt.m_Enter);
        if (evt.m_Enter)
        {
            //Anchor(null);
        }
        else
        {

        }
    }
}
