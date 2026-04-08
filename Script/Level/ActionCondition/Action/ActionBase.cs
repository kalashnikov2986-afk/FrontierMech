using UnityEngine;

//-----------------------------------
// ActionBase
// 条件触发后要执行的动作基类
//-----------------------------------
public abstract class ActionBase : MonoBehaviour
{
    [SerializeField] private bool m_bEnable = true;

    // 开始执行动作
    public abstract void StartExecute(ConditionBase condition);

    // 动作执行中（逐帧）
    public abstract void UpdateExecute();

    // 动作结束收尾
    public abstract void EndExecute();

    // 是否已经完成
    public abstract bool IsComplete();

    // 是否启用
    public bool IsEnable()
    {
        return m_bEnable;
    }
}