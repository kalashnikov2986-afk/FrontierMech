using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// ActionSet
// 组合运行多个 Action（并行或顺序）
//-----------------------------------
public class ActionSet : ActionBase
{
    public enum ExecutionMode { Parallel, Sequence }
    public ExecutionMode m_Mode = ExecutionMode.Parallel;

    public List<ActionBase> m_Actions = new List<ActionBase>();
    private int m_CurrentIndex = 0;
    private bool m_IsExecuting = false;

    public override void StartExecute(ConditionBase condition)
    {
        for (int i = m_Actions.Count - 1; i >= 0; i--)
            if (m_Actions[i] == null || !m_Actions[i].IsEnable())
                m_Actions.RemoveAt(i);

        if (m_Mode == ExecutionMode.Parallel)
            ExecuteParallel(condition);
        else
            StartSequentialExecution(condition);
    }

    public override bool IsComplete()
    {
        if (m_Mode == ExecutionMode.Parallel)
        {
            foreach (ActionBase action in m_Actions)
                if (!action.IsComplete()) return false;
            return true;
        }
        else
        {
            if (!m_IsExecuting) return true;
            ActionBase currentAction = m_Actions[m_CurrentIndex];
            if (currentAction.IsComplete())
            {
                m_CurrentIndex++;
                ExecuteNext(null);
            }
            return !m_IsExecuting;
        }
    }

    public override void UpdateExecute()
    {
        if (m_Mode == ExecutionMode.Parallel)
            foreach (ActionBase action in m_Actions) action.UpdateExecute();
        else if (m_IsExecuting)
            m_Actions[m_CurrentIndex].UpdateExecute();
    }

    public override void EndExecute() { }

    private void ExecuteParallel(ConditionBase condition)
    {
        foreach (ActionBase action in m_Actions)
            action.StartExecute(condition);
    }

    private void StartSequentialExecution(ConditionBase condition)
    {
        m_CurrentIndex = 0;
        m_IsExecuting = true;
        ExecuteNext(condition);
    }

    private void ExecuteNext(ConditionBase condition)
    {
        if (m_CurrentIndex < m_Actions.Count)
            m_Actions[m_CurrentIndex].StartExecute(condition);
        else
            m_IsExecuting = false;
    }
}
