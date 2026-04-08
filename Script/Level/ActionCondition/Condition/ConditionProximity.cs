using UnityEngine;

//-----------------------------------
// ConditionProximity
// Collider 进入后触发（按Name/Player/Side判定）
//-----------------------------------
public class ConditionProximity : ConditionBase
{
    public enum TriggerType { Name, Player, Side }
    [SerializeField] protected TriggerType m_TriggerType;
    [SerializeField] protected Collider m_Proximity;
    [SerializeField] protected string m_EnterUnitCoreName;
    [SerializeField] protected GameConstants.Side m_Side;

    private bool m_bEntered = false;

    void OnTriggerStay(Collider other)
    {
        if (m_ActionState == ActionState.NotTriggered && m_bEnable)
        {
            if (m_TriggerType == TriggerType.Name)
            {
                if (other.gameObject.layer == GameConstants.UnitALayerIndex
                 || other.gameObject.layer == GameConstants.UnitBLayerIndex)
                {
                    UnitCore targetUC = other.GetComponent<UnitCore>();
                    if (targetUC.name == m_EnterUnitCoreName)
                        m_bEntered = true;
                }
            }
            else if (m_TriggerType == TriggerType.Player)
            {
                UnitCore uc = LevelUnitManager.Instance.GetCurrentControl();
                UnitCore targetUC = other.GetComponent<UnitCore>();
                if (targetUC == uc)
                    m_bEntered = true;
            }
            else if (m_TriggerType == TriggerType.Side)
            {
                UnitCore targetUC = other.GetComponent<UnitCore>();
                if (targetUC && targetUC.GetBasicSystem().GetSide() == m_Side)
                    m_bEntered = true;
            }
        }
    }

    protected override void ConditionUpdate() { }
    protected override bool InternalCheckCondition() { return m_bEntered; }

    public override void ResetCondition()
    {
        base.ResetCondition();
        m_bEntered = false;
    }
}
