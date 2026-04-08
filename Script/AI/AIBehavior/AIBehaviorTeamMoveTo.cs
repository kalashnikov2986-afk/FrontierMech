using UnityEngine;
public class AIBehaviorTeamMoveTo : AIBehaviorBase
{
    private bool m_bArrived = false;
    public Vector3 m_MoveToDest = Vector3.zero;
    public bool m_bOpenFire = true;
    private const float m_TryMoveInterval = 5.0f;
    private float m_CurTryMoveInterval = 0;
    public AIBehaviorTeamMoveTo(PawnAISystem ai, AIRoleBase roleState) : base(ai, roleState)
    {
        m_MoveSys = ai.GetUnitCore().GetAIMovementSystem();
    }
    public override BehaviorType GetBehaviorType()
    {
        return BehaviorType.MoveTo;
    }
    public override void Start(AIRoleBase roleState)
    { 
        base.Start(roleState);
        m_MoveSys.Stop();
        m_bArrived = false;
        Vector3 dest = Utility.GetGroundPosCompound(m_MoveToDest, m_MoveToDest);
        Vector3 src = Utility.GetGroundPosRaycast(m_AI.GetUnitCore().transform.position, m_MoveToDest);
        float len = Utility.GetPathDistance(src, dest);
        m_MoveToDest = dest;
        m_MoveSys.PlanMove(dest, (bool success) =>
        {
            m_bArrived = success;
        });

        //Debug.Log($"AIBehaviorMoveTo [{m_SkillSystem.GetUnitCore().name}] Start:<color=#f39c12> {m_MoveToDest}</color>");
        if (m_AI.GetUnitCore().GetBasicSystem().IsFlyUnit())
        {
            float v = Random.value;
            //float height = v < 0.5f ? m_AI.GetUnitCore().GetUnitData().m_NavOffsetMin : m_AI.GetUnitCore().GetUnitData().m_NavOffsetMax;
            float height = m_AI.GetUnitCore().GetUnitData().m_NavOffset;

            m_MoveSys.SetFlyHeight(height);
        }
    }
    public override bool Execute()
    {
        base.Execute();
        m_CurTryMoveInterval += Time.deltaTime;
        if (m_bOpenFire)
        {
            if (!TryEmergencySkill())
                TryMovementSkill();
        }
        else
        {
            TryEmergencySkill();
        }
        if(m_CurTryMoveInterval > m_TryMoveInterval)
        {
            m_CurTryMoveInterval = 0;
            m_MoveSys.PlanMove(m_MoveToDest, success => { m_bArrived = success; });
            /*
            if (m_AI.GetTeam().m_Leader == m_AI)
            {
                m_MoveSys.PlanMove(m_MoveToDest, success => { m_bArrived = success; });
            }
            else
            {
                Vector3 slotPos = m_AI.GetFormationTarget();
                m_MoveSys.PlanMove(slotPos, success => { });

                float dist = Vector3.Distance(m_AI.GetUnitCore().transform.position, slotPos);
                float speedRate = dist > 7.5f ? 1.5f : dist < 0.5f ? 0.5f : 1.0f;
                m_MoveSys.SetMaxSpeedRate(speedRate);
            }
            */
        }
        return m_bArrived;
    }
}
