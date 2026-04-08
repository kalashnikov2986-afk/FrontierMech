using UnityEngine;
public class AIBehaviorDefendIdle : AIBehaviorBase
{
    public float m_RotationSpeed = 2f;
    public float m_LookDuration = 2f;

    // Private variables to store state
    private float m_TimeToChangeDirection;
    private Vector3 m_CurrentLookAtPos;
    public AIBehaviorDefendIdle(PawnAISystem ai, AIRoleBase roleState) : base(ai, roleState)
    {
    }
    public override BehaviorType GetBehaviorType()
    {
        return BehaviorType.TurretIdle;
    }
    public override void Start(AIRoleBase roleState)
    {
        base.Start(roleState);
        SetRandomTargetDirection();

    }

    public override bool Execute()
    {
        if (Time.time >= m_TimeToChangeDirection)
        {
            SetRandomTargetDirection();
        }

        m_MoveSys.SetLookAt(m_CurrentLookAtPos);

        return false;
    }

    private void SetRandomTargetDirection()
    {
        Vector3 dir = GetRandomDirectionAtSameHeight();
        m_CurrentLookAtPos = dir * 1000.0f + m_AI.GetUnitCore().GetCenter();
        m_MoveSys.SetLookAt(m_CurrentLookAtPos);
        m_TimeToChangeDirection = Time.time + m_LookDuration;
    }

    private Vector3 GetRandomDirectionAtSameHeight()
    {
        // Generate a random horizontal direction
        Vector3 randomDirection = Random.insideUnitSphere;
        randomDirection.y = 0;
        // Ensure the turret stays at the same height by setting the Y value to the current turret height
       
        return randomDirection.normalized;
    }
}
