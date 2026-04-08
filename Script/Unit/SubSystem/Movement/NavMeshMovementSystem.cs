using System;
using UnityEngine;
using UnityEngine.AI;

public class NavMeshMovementSystem : AIMovementSystem
{
    protected NavMeshAgent m_NavMeshAgent;
    protected NavMeshPath m_Path;
    protected float m_TargetFlyHeight;
    protected float m_CurFlyHeight;
    protected float m_DeltaHeight;

    public float m_JumpHeight = 8f; // Maximum height of the jump
    public float m_JumpDuration = 1f; // Duration of the jump
    private float m_JumpElapsedTime = 0f;
    protected Action m_ActionJumpCallback;

   

    protected override void OnInitialize()
    {
        base.OnInitialize();
        m_TargetFlyHeight = m_NavMeshAgent.baseOffset;
        m_DeltaHeight = 0;
        m_NavMeshAgent.enabled = true;
    }
    protected override void OnUninitialize()
    {
        base.OnUninitialize();
    }

    protected override void OnUnitSystemAwake()
    {
        base.OnUnitSystemAwake();
        m_CharacterController = m_UnitCore.GetAttachment().m_CharacterController;
        m_NavMeshAgent = m_UnitCore.GetAttachment().m_NavMeshAgent;
        m_Path = new NavMeshPath();
        m_NavMeshAgent.stoppingDistance = m_UnitCore.GetUnitData().m_StopDistance;
        m_NavMeshAgent.speed = m_UnitCore.GetBasicSystem().GetMoveSpeed();
        m_NavMeshAgent.angularSpeed = m_UnitCore.GetUnitData().m_RotateSpeed;
        m_NavMeshAgent.acceleration = m_UnitCore.GetUnitData().m_Acceleration;
        m_NavMeshAgent.baseOffset = m_UnitCore.GetUnitData().m_NavOffset;
        m_TargetFlyHeight = m_NavMeshAgent.baseOffset;
        m_NavMeshAgent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
        UpdatePosition(false);
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.DeadEvent, OnDead);
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.DownedEvent, OnDowned);
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.SpeedChangeEvent, OnSpeedChange);
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.EnterVehicleEvent, OnEnterVehicle);
    }
    protected override void OnUnitSystemDestroy()
    {
        base.OnUnitSystemDestroy();
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.DeadEvent, OnDead);
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.DownedEvent, OnDowned);
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.SpeedChangeEvent, OnSpeedChange);
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.EnterVehicleEvent, OnEnterVehicle);
    }
    private void OnDead(CustomEventData eventData)
    {
        DeadEventData evt = (DeadEventData)eventData;
        if (evt.m_Phase == DeadEventData.Phase.PreDead)
        {
            EnableNavAgent(false);
        }
    }
    private void OnDowned(CustomEventData eventData)
    {
        DownedEventData evt = (DownedEventData)eventData;
        EnableNavAgent(false);
    }
    public override bool HasReachedDestination()
    {
        if (m_bStopped)
            return true;
        if (m_NavMeshAgent == null || !m_NavMeshAgent.enabled)
        {
            m_bStopped = true;
            return true;
        }
        // 1. 还在算路径
        if (m_NavMeshAgent.pathPending)
            return false;
        // 2. 距离是否已经小于停止距离 + 一点误差
        float stopDist = m_NavMeshAgent.stoppingDistance * (1.0f + GameConstants.StopAvoidJitter);
        if (m_NavMeshAgent.remainingDistance > stopDist)
            return false;
        // 关键：不要用 agent.velocity 做“到达阻塞条件”
        // 在 root-motion/CC 同步结构里，velocity 在终点附近很不可靠
        //if (m_NavMeshAgent.hasPath && m_NavMeshAgent.desiredVelocity.sqrMagnitude > 0.0004f)
        //    return false;
        m_bStopped = true;
        // 到达时顺手清路径，避免继续“修正性旋转”
        if (m_NavMeshAgent.hasPath)
        {
            m_NavMeshAgent.isStopped = true;
            m_NavMeshAgent.ResetPath();
        }
        return true;
    }
    private void OnSpeedChange(CustomEventData eventData)
    {
        SpeedChangeData evt = (SpeedChangeData)eventData;
        m_NavMeshAgent.speed = m_UnitCore.GetBasicSystem().GetMoveSpeed();
    }
    private void OnEnterVehicle(CustomEventData arg)
    {
        EnterVehicleEventData evt = (EnterVehicleEventData)arg;
        EnableSubSystem(!evt.m_Enter);
        if(evt.m_Enter)
        {
            //Anchor(null);
        }
        else
        {

        }
    }

    public override bool ShouldJump()
    {
        if(m_NavMeshAgent.isOnOffMeshLink && !m_bJumping)
        {
            return true;
        }
        return false;
    }
    public override void StartJump(Action landCallback)
    {
        if (m_AnchorParent)
            return;
        Debug.Assert(!m_bJumping);
        m_ActionJumpCallback = landCallback;
        m_bJumping = true;

        // Get the Off-Mesh Link data
        OffMeshLinkData linkData = m_NavMeshAgent.currentOffMeshLinkData;
        m_StartPos = linkData.startPos;
        m_EndPos = linkData.endPos;
        m_NavMeshAgent.isStopped = true;
        float dist = Utility.PlaneDistance(m_StartPos, m_EndPos);
        m_JumpDuration = dist / (m_UnitCore.GetBasicSystem().GetMoveSpeed() * 1.5f);
        m_JumpHeight = Mathf.Max(m_StartPos.y, m_EndPos.y);

        m_JumpElapsedTime = 0f;
    }

    private void CompleteJump()
    {
        if (m_AnchorParent)
            return;
        Action jumpCallback = m_ActionJumpCallback;
        m_ActionJumpCallback = null;
        
        // Snap to the final position
        m_CharacterController.Move(m_EndPos - m_UnitCore.GetPosition());

        // Resume the NavMeshAgent
        m_NavMeshAgent.CompleteOffMeshLink();
        m_NavMeshAgent.isStopped = false;

        if (jumpCallback != null)
            jumpCallback.Invoke();
        // Reset jump state
        m_bJumping = false;
    }

    public override void UpdateRotation(bool v)
    {
        base.UpdateRotation(v);
        m_NavMeshAgent.updateRotation = v;
        //m_NavMeshAgent.updateRotation = false;
    }
    public override void UpdatePosition(bool v)
    {
        base.UpdatePosition(v);
        m_NavMeshAgent.updatePosition = v;
    }
    public override bool PlanMove(Vector3 destination, Action<bool> func)
    {
        if (m_AnchorParent)
            return false;
        //Debug.Log($"{m_UnitCore.name} PlanMove " + destination);
        if (!m_UnitCore.GetBasicSystem().CanMove())
            return false;
        if (!m_NavMeshAgent.enabled)
            return false;
        if (!m_NavMeshAgent.isOnNavMesh)
            return false;

        // Validate the destination
        if (!IsValidVector3(destination))
        {
            Debug.LogError("Invalid destination vector");
            return false;
        }

        NavMeshHit hit;
        if (NavMesh.SamplePosition(destination, out hit, GameConstants.SampleDistance, NavMesh.AllAreas))
        {
            m_NavMeshAgent.SetDestination(destination);
            m_NavMeshAgent.CalculatePath(destination, m_Path);

            if (m_bStopped && ShouldMove(destination))
            {
                m_bStopped = false;
                m_NavMeshAgent.isStopped = false;
            }
            if (m_MoveFinishCB != null)
            {
                Action<bool> act = m_MoveFinishCB;
                m_MoveFinishCB = null;
                act.Invoke(false);
            }
            m_Destination = destination;//hit.position;
            m_MoveFinishCB = func;
            return true;
        }
        return false;
    }

    // Utility function to check if a Vector3 is valid
    private bool IsValidVector3(Vector3 vector)
    {
        return !(float.IsNaN(vector.x) || float.IsNaN(vector.y) || float.IsNaN(vector.z) ||
                 float.IsInfinity(vector.x) || float.IsInfinity(vector.y) || float.IsInfinity(vector.z));
    }

    protected override void ApplyMove(Vector3 dMove)
    {
        if (m_AnchorParent)
            return;
        if (!IsEnableSubSystem())
            return;

        if (!m_UnitCore.GetBasicSystem().CanMove())
        {
            dMove = Vector3.zero;
        }

        if (m_UnitCore.GetUnitData().m_MovementType == UnitMovementType.Fly)
        {
            float lastHeight = m_CurFlyHeight;
            m_CurFlyHeight = Mathf.Lerp(m_CurFlyHeight, m_TargetFlyHeight, Time.deltaTime * 2.0f);
            m_NavMeshAgent.baseOffset = m_CurFlyHeight;
            dMove.y += m_CurFlyHeight - lastHeight;
        }
        else if (m_bJumping)
        {
            // Increment time
            m_JumpElapsedTime += Time.deltaTime;

            // Calculate jump progress (0 to 1)
            float t = m_JumpElapsedTime / m_JumpDuration;

            if (t >= 1f)
            {
                // End the jump
                CompleteJump();
                return;
            }

            // Calculate horizontal and vertical movement
            Vector3 horizontalPosition = Vector3.Lerp(m_StartPos, m_EndPos, t);
            float height = Mathf.Sin(Mathf.PI * t) * m_JumpHeight;

            // Combine horizontal and vertical movement
            Vector3 newPosition = horizontalPosition + Vector3.up * height;

            // Move the CharacterController
            dMove = newPosition - m_UnitCore.GetPosition();
        }
        else
        {
            if(m_UnitCore.GetUnitData().m_MovementType == UnitMovementType.Vehicle 
                || m_UnitCore.GetUnitData().m_MovementType == UnitMovementType.Biped)
                dMove.y += GameConstants.GravityValue * Time.deltaTime;
        }
        if(m_NavMeshAgent.enabled)
        {
            //m_CharacterController.Move(dMove);

            // 1) 先按动画/CC推进
            m_CharacterController.Move(dMove);

            // 2) 再把高度贴回 NavMesh（解决台阶卡住 + 脱钩）
            Vector3 p = m_UnitCore.transform.position;
            Vector3 navP = m_NavMeshAgent.nextPosition;  // NavMesh高度
            float dy = navP.y - p.y;
            if (Mathf.Abs(dy) > 0.001f)
            {
                m_CharacterController.Move(new Vector3(0, dy, 0));
            }

            // 3) 最后再同步 agent
            m_NavMeshAgent.nextPosition = m_UnitCore.transform.position;
        }

        //if(!HasReachedDestination())
        //{
            m_NavMeshAgent.nextPosition = m_UnitCore.GetPosition();
        //}
        if (dMove.magnitude > GameConstants.UpdateGridThreshold)
            m_UnitCore.UpdatePosition();
    }

    public override bool ShouldMove(Vector3 dest)
    {
        if (m_AnchorParent)
            return false;
        Vector3 pos = m_UnitCore.GetPosition();
        //pos.y = dest.y;
        float dist = Utility.PlaneDistance(pos, dest);
        //float dist = Vector3.Distance(pos, dest);

        if (dist > m_UnitCore.GetUnitData().m_StopDistance)
        {
            return true;
        }
        return false;
    }

    public NavMeshAgent GetNavMeshAgent()
    {
        return m_NavMeshAgent;
    }


    public void EnableNavAgent(bool bEnable)
    {
        if (bEnable && !m_UnitCore.GetBasicSystem().CanMove())
            return;
        m_NavMeshAgent.enabled = bEnable;
        if (bEnable)
        {
            m_NavMeshAgent.isStopped = false;
            m_NavMeshAgent.SetDestination(m_Destination);
        }
    }
    public override void Stop()
    {
        base.Stop();
        //Debug.Log($"{m_UnitCore.name} Stop " );
        if (m_NavMeshAgent.enabled && m_NavMeshAgent.isOnNavMesh && m_NavMeshAgent.hasPath)
        {
            //lijpnav
            m_NavMeshAgent.isStopped = true;
            m_NavMeshAgent.ResetPath();
        }
    }

    public override Vector3 GetDesiredVelocity()
    {
        if (m_NavMeshAgent == null)
            return Vector3.zero;

        return ClampVelocity(m_NavMeshAgent.desiredVelocity);
    }
    public override float GetDesiredSpeed()
    {
        return m_NavMeshAgent.speed;
    }
    public override float GetSpeed()
    {
        if (m_NavMeshAgent == null)
            return 0.0f;

        return m_NavMeshAgent.desiredVelocity.magnitude;
    }
    protected override void OnUnitSystemEnable(bool bEnable)
    {
        if (bEnable)
        {
            MountSystem ms = m_UnitCore.GetMountSystem();
            if (ms != null && ms.IsMounted())
            {
                m_NavMeshAgent.enabled = false;
                return;
            }
        }

        m_NavMeshAgent.enabled = bEnable;
    }

    public override void SetPosition(Vector3 pos)
    {
        pos += new Vector3(0, m_UnitCore.GetUnitData().m_NavOffset, 0);
        m_CharacterController.enabled = false;
        m_UnitCore.transform.position = pos;
        m_CharacterController.enabled = true;
        m_NavMeshAgent.Warp(pos);
        ResetFlyHeight();
        m_UnitCore.UpdatePosition();
    }

    public override void SetFlyHeight(float height)
    {
        m_TargetFlyHeight = height;
        float groundHeightAbs = GetHeightFromNavMesh();
        float curHeightAbs = m_UnitCore.GetPosition().y;
        m_CurFlyHeight = curHeightAbs - groundHeightAbs;
        m_NavMeshAgent.baseOffset = height;
    }
    public override void ResetFlyHeight()
    {
        float v = UnityEngine.Random.value;
        float height = m_UnitCore.GetUnitData().m_NavOffset;
        SetFlyHeight(height);
    }

    public float GetHeightFromNavMeshRaycast()
    {
        RaycastHit hit;
        float maxRayDistance = 500f;  // Maximum distance for raycast (adjust as needed)
        Vector3 startPosition = m_UnitCore.GetPosition();

        // Perform a raycast directly downward from the current position
        if (Physics.Raycast(startPosition + Vector3.up * 100.0f, Vector3.down, out hit, maxRayDistance, GameConstants.ObstacleLayerMask))
        {
            return hit.point.y;
        }

        // If the raycast doesn't hit anything, return a large value or handle it differently
        Debug.LogWarning("No ground detected below the unit!");
        return -1f;  // Return -1 or another invalid value if no ground is detected
    }


    public float GetHeightFromNavMesh()
    {
        NavMeshHit navHit;
        float maxDistance = 500f;  // Maximum distance to search for the NavMesh below

        // Sample the NavMesh below the agent's current position
        if (NavMesh.SamplePosition(m_UnitCore.GetPosition() + Vector3.up * 100.0f, out navHit, maxDistance, NavMesh.AllAreas))
        {
            return navHit.position.y;
        }

        // If no NavMesh is found below, return an invalid value
        Debug.LogWarning("No NavMesh found below the unit!");
        return -1f;  // Return -1 or another value if no NavMesh is detected
    }
    //public override void SetMaxSpeedRate(float speedScale) 
    //{
    //    m_UnitCore.GetBasicSystem().GetDynamicData().m_SpeedModify = speedScale;

    //    SpeedChangeData data = new SpeedChangeData();
    //    m_UnitCore.GetEventSystem().Dispatch(CustomEventData.EventType.SpeedChangeEvent, data);
    //}
    public override bool HasPath()
    {
        return m_NavMeshAgent != null && m_NavMeshAgent.hasPath && !m_NavMeshAgent.pathPending;
    }
   /*
    public override void Anchor(Transform parent)
    {
        base.Anchor(parent);
        if (parent != null)
        {
            m_NavMeshAgent.enabled = false;
        }
        else
        {
            m_NavMeshAgent.enabled = true;
        }
    }
   */
    public override void Mount(Transform mountTransform)
    {
        base.Mount(mountTransform);
        if(mountTransform)
        {
            m_NavMeshAgent.enabled = false;
            SetPosition(mountTransform.position);
            SetRotation(mountTransform.rotation);
        }
        else
        {
            m_NavMeshAgent.enabled = true;
        }
        
    }
    /*
    public override Vector3 GetNavVelocity()
    {
        return m_NavMeshAgent.desiredVelocity;
    }
    */
}
