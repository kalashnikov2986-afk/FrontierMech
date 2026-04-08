using UnityEngine;
//-----------------------------------
//主动进攻模式下，缩小与目标的距离至m_CombatMaxDist
//-----------------------------------
public class AIBehaviorEngageCloseToTarget : AIBehaviorBase
{
    private bool m_bInRange = false;
    private float m_TimeDelay = 0.5f;
    private float m_CurTimeDelay = 0;

    public AIBehaviorEngageCloseToTarget(PawnAISystem ai, AIRoleBase roleState) : base(ai, roleState) 
    {
        m_MoveSys = ai.GetUnitCore().GetAIMovementSystem();
    }
    public override BehaviorType GetBehaviorType()
    {
        return BehaviorType.CloseToTarget;
    }
    public override void Start(AIRoleBase roleState)
    {
        base.Start(roleState);
        m_CurTimeDelay = 0;
        UnitCore target = m_AI.GetCurTarget();
        if (target != null && target.GetBasicSystem().CanBeTarget())
        {
            Vector3 targetPosition = target.transform.position;
            float distance = Utility.PlaneDistance(m_AI.GetUnitCore().transform.position, targetPosition);
            bool canSeeTarget = LevelAIManager.Instance.IsTargetVisible(m_AI.GetUnitCore(), target, 0, Vector3.forward, 0);
            if (distance < m_AI.GetAIData().m_EngageCloseToTargetDistMax && canSeeTarget)
            {
                m_CurTimeDelay = m_TimeDelay;
                m_bInRange = true;
            }
            else
            {
                m_bInRange = false;
            }
        }
    }
    public override bool Execute()
    {
        base.Execute();
        UnitCore target = m_AI.GetCurTarget();
        if (target == null || !target.GetBasicSystem().CanBeTarget())
        {
            return true;
        }
        
        //Close to target
        Vector3 targetPosition = target.transform.position;
        float distance = Utility.PlaneDistance(m_AI.GetUnitCore().transform.position, targetPosition);
        //bool canSeeTarget = LevelAIManager.Instance.IsTargetVisible(m_AI.GetUnitCore(), target, 0, Vector3.forward, 0);
        bool canSeeTarget = true;
        if (distance < m_AI.GetAIData().m_EngageCloseToTargetDistIdeal && canSeeTarget)
        {
            m_bInRange = true;
        }
        if (distance > m_AI.GetAIData().m_EngageCloseToTargetDistMax || !canSeeTarget)
        {
            m_bInRange = false;
        }
        if (!m_bInRange || !canSeeTarget)
        {
            targetPosition = Utility.GetGroundPosCompound(targetPosition, targetPosition);
            m_MoveSys.PlanMove(targetPosition, null);
        }
        if (m_bInRange && canSeeTarget)
        {
            m_CurTimeDelay += Time.deltaTime;
            if (m_CurTimeDelay > m_TimeDelay)
            {
                m_MoveSys.Stop();
                return true;
            }
            else
            {
                return false;
            }
        }
        m_CurTimeDelay = 0;

        if (!TryEmergencySkill())
            TryMovementSkill();

        return false;
    }
}
