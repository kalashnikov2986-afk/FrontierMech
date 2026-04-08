using UnityEngine;
using UnityEngine.UIElements;
public class AIBehaviorIdle : AIBehaviorBase
{
    private float m_CurInterval = 0;
    private float m_IntervalMin = 1.0f;
    private float m_IntervalMax = 1.5f;
    public bool m_bInfinite = false; 

    public AIBehaviorIdle(PawnAISystem ai, AIRoleBase roleState) : base(ai, roleState)
    {

    }
    public override BehaviorType GetBehaviorType()
    {
        return BehaviorType.Idle;
    }
    public override void Start(AIRoleBase roleState)
    {
        base.Start(roleState);
        m_CurInterval = Random.Range(m_IntervalMin, m_IntervalMax);
    }
   
    public override bool Execute()
    {
        base.Execute();
        m_CurInterval -= Time.deltaTime;
        if(m_bInfinite)
        {
            return false;
        }
        return m_CurInterval <= 0;
    }

    public void SetTime(float timeMin, float timeMax)
    {
        m_IntervalMin = timeMin;
        m_IntervalMax = timeMax;
    }
}