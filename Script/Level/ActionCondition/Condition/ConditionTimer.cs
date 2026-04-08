using UnityEngine;

//-----------------------------------
// ConditionTimer
// 等待指定时间后触发
//-----------------------------------
public class ConditionTimer : ConditionBase
{
    [SerializeField] private float m_WaitTime = 5f;
    private float m_ElapsedTime = 0f;
    private bool m_Started = false;

    protected override bool InternalCheckCondition()
    {
        if (!m_Started) { m_Started = true; m_ElapsedTime = 0f; }
        return m_ElapsedTime >= m_WaitTime;
    }

    protected override void ConditionUpdate()
    {
        if (m_Started) m_ElapsedTime += Time.deltaTime;
    }

    public override void SetActiveState(bool state)
    {
        base.SetActiveState(state);
        if (!state) { m_Started = false; m_ElapsedTime = 0f; }
    }
}
