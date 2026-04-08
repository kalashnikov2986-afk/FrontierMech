using System;
using UnityEngine;
using UnityEngine.Events;

//-----------------------------------
// ConditionBase
// 一种触发条件，触发后执行绑定的动作或事件
//-----------------------------------
public abstract class ConditionBase : MonoBehaviour
{
    public enum ActionState { NotTriggered, Triggering, Triggered }

    [SerializeField] public UnityEvent m_OnActionEvents;   // Inspector 回调
    public event Action m_OnActionCB;                      // 代码回调
    [SerializeField] public ActionBase m_Action;           // 触发的动作
    [SerializeField] protected bool m_bEnable = true;

    protected ActionState m_ActionState = ActionState.NotTriggered;

    // 每帧：更新条件 → 检查触发 → 驱动动作
    private void Update()
    {
        ConditionUpdate();
        ConditionCheck();
        ActionUpdate();
    }

    // 条件内部所需的数据更新
    protected abstract void ConditionUpdate();

    // 返回条件是否成立
    protected abstract bool InternalCheckCondition();

    // 条件检测与进入触发态
    protected void ConditionCheck()
    {
        if (m_ActionState != ActionState.NotTriggered || !m_bEnable) return;
        if (!InternalCheckCondition()) return;

        m_OnActionEvents?.Invoke();
        m_OnActionCB?.Invoke();

        if (m_Action != null && m_Action.IsEnable())
        {
            m_Action.StartExecute(this);
            m_ActionState = ActionState.Triggering;
        }
        else
        {
            m_ActionState = ActionState.Triggered;
        }
    }

    // 动作中更新与结束判断
    private void ActionUpdate()
    {
        if (m_ActionState != ActionState.Triggering) return;

        if (m_Action == null)
        {
            m_ActionState = ActionState.Triggered;
            return;
        }

        m_Action.UpdateExecute();

        if (m_Action.IsComplete())
        {
            m_Action.EndExecute();
            m_ActionState = ActionState.Triggered;
        }
    }

    // 设置该条件是否启用
    public virtual void SetActiveState(bool state)
    {
        m_bEnable = state;
    }

    // 将条件重置为未触发
    public virtual void ResetCondition()
    {
        m_ActionState = ActionState.NotTriggered;
    }
}
