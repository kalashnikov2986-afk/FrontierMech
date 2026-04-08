using UnityEngine;

//-----------------------------------
// TimeWaitAction
// 随机等待一段时间后完成
//-----------------------------------
public class TimeWaitAction : ActionBase
{
    [SerializeField] private float m_WaitTimeMin = 5f;
    [SerializeField] private float m_WaitTimeMax = 5f;
    private float m_CurTime = 0;
    private float m_ElapsedTime = 0f;
    private bool m_IsExecuting = false;

    private void GetNextRandomTime()
    {
        m_CurTime = Random.Range(m_WaitTimeMin, m_WaitTimeMax);
    }

    public override void StartExecute(ConditionBase condition)
    {
        GetNextRandomTime();
        if (!m_IsExecuting)
        {
            m_IsExecuting = true;
            m_ElapsedTime = 0f;
        }
    }

    public override bool IsComplete()
    {
        if (!m_IsExecuting) return false;
        if (m_ElapsedTime >= m_CurTime)
        {
            m_IsExecuting = false;
            return true;
        }
        return false;
    }

    public override void UpdateExecute() { m_ElapsedTime += Time.deltaTime; }
    public override void EndExecute() { }
}
