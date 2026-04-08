using UnityEngine;
public class AIBehaviorIndividualMoveTo : AIBehaviorBase
{
    private bool m_bArrived = false;
    public Vector3 m_MoveToDest = Vector3.zero;
    public bool m_bOpenFire = true;
    private float m_TryMoveInterval = 999999.0f;
    private float m_CurTryMoveInterval = 0;
    public AIBehaviorIndividualMoveTo(PawnAISystem ai, AIRoleBase roleState) : base(ai, roleState)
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

        //Debug.Log($"AIBehaviorMoveTo [{m_SkillSystem.GetUnitCore().name}] Start:<color=#f39c12> {m_MoveToDest }</color>");
        if (m_AI.GetUnitCore().GetBasicSystem().IsFlyUnit())
        {
            float v = Random.value;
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
        }
        return m_bArrived;
    }
}
