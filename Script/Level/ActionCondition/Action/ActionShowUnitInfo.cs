using UnityEngine;

//-----------------------------------
// ActionShowUnitInfo
// 显示/清空战斗顶部当前单位信息
//-----------------------------------
public class ActionShowUnitInfo : ActionBase
{
    public UnitCore m_UnitCore;
    public string m_ObjectName;
    public string m_ShowNameKey;
    public bool m_bSet = true;

    public override void StartExecute(ConditionBase condition)
    {
        if (m_bSet)
        {
            if (m_UnitCore == null)
            {
                GameObject foundObject = GameObject.Find(m_ObjectName);
                if (foundObject != null)
                    m_UnitCore = foundObject.GetComponent<UnitCore>();
            }
        }
    }

    public override bool IsComplete() { return true; }
    public override void UpdateExecute() { }
    public override void EndExecute() { }
}
