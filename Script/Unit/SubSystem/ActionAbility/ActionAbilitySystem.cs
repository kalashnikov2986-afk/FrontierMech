using UnityEngine;

//-----------------------------------
// 临时门控使能系统
//-----------------------------------
public class ActionAbilitySystem : UnitSystemBase
{
    //-----------------------------------
    // 动作枚举（单项/组合皆可）
    //-----------------------------------
    [System.Flags]
    public enum AbilityAction
    {
        None = 0,
        Move = 1 << 0,//能移动
        Turn = 1 << 1,//能旋转
        Fire = 1 << 2,//能攻击
        UseSkill = 1 << 3,//能使用技能
        BeDamage = 1 << 4,//能被击
        BeTarget = 1 << 5,//能成为目标
        Think = 1 << 6,//能AI
        Lock = 1 << 7,//能锁定,AI自动攻击
    }

    //-----------------------------------
    // 操作类型
    //-----------------------------------
    public enum AbilityOp
    {
        Block = 0,  // 叠加阻塞（+1）
        Unblock = 1,  // 叠加解除（-1，饱和到0）
        Reset = 2   // 清零计数
    }
    protected override void OnInitialize() 
    {
        // 门控：重置移动/开火/技能/转身
        Apply((int)(AbilityAction.Move |
                AbilityAction.Turn |
                AbilityAction.Fire |
                AbilityAction.UseSkill |
                AbilityAction.BeDamage |
                AbilityAction.BeTarget |
                AbilityAction.Think),
                AbilityOp.Reset);
    }
    protected override void OnUninitialize() { }
    //-----------------------------------
    // 固定顺序映射（数组下标 <-> 位标识）
    //-----------------------------------
    private static readonly AbilityAction[] s_FlagsOrder = new AbilityAction[]
    {
        AbilityAction.Move,
        AbilityAction.Turn,
        AbilityAction.Fire,
        AbilityAction.UseSkill,
        AbilityAction.BeDamage,
        AbilityAction.BeTarget,
        AbilityAction.Think,
        AbilityAction.Lock,
    };

    //-----------------------------------
    // 叠加阻塞计数
    //-----------------------------------
    private readonly int[] m_BlockRefCounts = new int[s_FlagsOrder.Length];

    // 仅依据计数判断（mask 内任一位被阻塞则返回 false）
    public bool IsAllowed(int mask)
    {
        if (mask == 0) { return true; }
        for (int i = 0; i < s_FlagsOrder.Length; i++)
        {
            int bit = (int)s_FlagsOrder[i];
            if ((mask & bit) != 0 && m_BlockRefCounts[i] > 0)
            {
                return false;
            }
        }
        return true;
    }
    //-----------------------------------
    // Apply：支持跃迁回调
    //-----------------------------------
    public void Apply(int mask, AbilityOp op)
    {
        for (int i = 0; i < s_FlagsOrder.Length; i++)
        {
            int bit = (int)s_FlagsOrder[i];
            if ((mask & bit) == 0)
            {
                continue;
            }

            int before = m_BlockRefCounts[i];
            int after = before;

            if (op == AbilityOp.Block)
            {
                after = before + 1;
            }
            else if (op == AbilityOp.Unblock)
            {
                int next = before - 1;
                after = next < 0 ? 0 : next;
            }
            else if (op == AbilityOp.Reset)
            {
                after = 0;
            }

            // 赋值
            m_BlockRefCounts[i] = after;

            // 跃迁：0 -> >0 触发 OnBlocked
            if (before == 0 && after > 0)
            {
                OnBlocked(s_FlagsOrder[i]);
            }
            // 跃迁：>0 -> 0 触发 OnUnblocked
            else if (before > 0 && after == 0)
            {
                OnUnblocked(s_FlagsOrder[i]);
            }
        }
    }
    // 可选：当前被阻塞的位构成的 mask（用于调试/HUD）
    public int GetBlockedMask()
    {
        int mask = 0;
        for (int i = 0; i < s_FlagsOrder.Length; i++)
        {
            if (m_BlockRefCounts[i] > 0)
            {
                mask |= (int)s_FlagsOrder[i];
            }
        }
        return mask;
    }

    //-----------------------------------
    // 便捷：当前阻塞计数（HUD/调试）
    //-----------------------------------
    public int GetBlockRefCount(AbilityAction action)
    {
        int idx = GetIndexForSingle(action);
        if (idx < 0) { return 0; }
        return m_BlockRefCounts[idx];
    }

    //-----------------------------------
    // 工具：把“单一标志”映射到数组下标
    //-----------------------------------
    private int GetIndexForSingle(AbilityAction action)
    {
        if (action == AbilityAction.None) { return -1; }
        int v = (int)action;
        if ((v & (v - 1)) != 0) { return -1; } // 不是单一位
        for (int i = 0; i < s_FlagsOrder.Length; i++)
        {
            if (s_FlagsOrder[i] == action) { return i; }
        }
        return -1;
    }
    //================ 回调（在这里派发你的事件） ================
    protected virtual void OnBlocked(AbilityAction action)
    {
        m_UnitCore.GetEventSystem().Dispatch(CustomEventData.EventType.ActionAbilityEvent, new ActionAbilityEventData() {m_Action = action, m_bBlock = true });
    }

    protected virtual void OnUnblocked(AbilityAction action)
    {
        m_UnitCore.GetEventSystem().Dispatch(CustomEventData.EventType.ActionAbilityEvent, new ActionAbilityEventData() { m_Action = action, m_bBlock = false });
    }
}
