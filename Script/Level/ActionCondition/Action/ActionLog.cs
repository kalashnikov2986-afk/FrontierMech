using UnityEngine;

//-----------------------------------
// ActionLog
// 输出一条日志
//-----------------------------------
public class ActionLog : ActionBase
{
    [SerializeField] protected string m_LogContent;

    public override void StartExecute(ConditionBase condition)
    {
        Debug.Log(m_LogContent);
    }

    public override bool IsComplete() { return true; }
    public override void UpdateExecute() { }
    public override void EndExecute() { }
}
