using UnityEngine;

//-----------------------------------
// ActionTriggerCondition
// 手动触发指定 ConditionLogic
//-----------------------------------
public class ActionTriggerCondition : ActionBase
{
    public ConditionLogic m_Condition;
    public string m_ConditionObjectName;

    public override void StartExecute(ConditionBase condition)
    {
        if (m_Condition != null)
            m_Condition.Trigger();

        if (!string.IsNullOrEmpty(m_ConditionObjectName))
        {
            GameObject obj = GameObject.Find(m_ConditionObjectName);
            if (obj)
            {
                ConditionLogic con = obj.GetComponent<ConditionLogic>();
                if (con != null)
                    con.Trigger();
            }
        }
    }

    public override bool IsComplete() { return true; }
    public override void UpdateExecute() { }
    public override void EndExecute() { }
}
