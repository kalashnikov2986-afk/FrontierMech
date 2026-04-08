using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// LevelActionQueueManager
// - 管理战斗“攻击令牌（token）”的分配与归还，限制同侧可同时进攻的NPC数量
// - 改为 Dictionary<Side, SideQueue> 以适配 bitmask 风格的 Side
//-----------------------------------
public class LevelActionQueueManager : MonoBehaviour
{
    //-----------------------------------
    // 内部类：一个 Side 的所有队列与配置
    //-----------------------------------
    private class SideQueue
    {
        public int m_TokenLimit;
        public List<PawnAISystem> m_WaitQueue = new List<PawnAISystem>();
        public List<PawnAISystem> m_WithTokenQueue = new List<PawnAISystem>();

        public SideQueue(int tokenLimit)
        {
            m_TokenLimit = tokenLimit;
        }
    }

    private Dictionary<GameConstants.Side, SideQueue> m_SideQueues = new Dictionary<GameConstants.Side, SideQueue>();

    public static LevelActionQueueManager Instance { get; private set; }

    //-----------------------------------
    // Awake
    //-----------------------------------
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            Initialize();
        }
        else
        {
            Instance.Initialize();
        }
    }

    //-----------------------------------
    // Initialize
    // - 按实际存在的 Side 建立字典
    //-----------------------------------
    protected void Initialize()
    {
        m_SideQueues.Clear();

        //-----------------------------------
        // 注意：这里要和你的 GameConstants 一致
        // 如果项目里还没有 SideC / Neutral 的 Token 数，就先给个默认值
        //-----------------------------------
        AddSide(GameConstants.Side.SideA, GameConstants.SideATokenNum);
        AddSide(GameConstants.Side.SideB, GameConstants.SideBTokenNum);
        AddSide(GameConstants.Side.SideC, GameConstants.SideCTokenNum);
        AddSide(GameConstants.Side.Neutral, GameConstants.NeutralTokenNum);
    }

    //-----------------------------------
    // AddSide：统一的创建入口，防止重复
    //-----------------------------------
    private void AddSide(GameConstants.Side side, int tokenNum)
    {
        // 忽略 None
        if (side == GameConstants.Side.None)
        {
            return;
        }

        if (!m_SideQueues.ContainsKey(side))
        {
            SideQueue q = new SideQueue(tokenNum);
            m_SideQueues.Add(side, q);
        }
        else
        {
            m_SideQueues[side].m_TokenLimit = tokenNum;
        }
    }

    //-----------------------------------
    // IsSingleSide：bitmask 下只允许单一阵营进入队列
    //-----------------------------------
    private bool IsSingleSide(GameConstants.Side side)
    {
        int v = (int)side;
        return v != 0 && (v & (v - 1)) == 0;
    }

    //-----------------------------------
    // Register
    //-----------------------------------
    public void Register(PawnAISystem npc, GameConstants.Side side)
    {
        // 防止把 Side.All / SideA|SideB 之类的注册进来
        if (!IsSingleSide(side))
        {
            return;
        }

        if (!m_SideQueues.TryGetValue(side, out SideQueue group))
        {
            return;
        }

        if (!group.m_WaitQueue.Contains(npc) && !group.m_WithTokenQueue.Contains(npc))
        {
            group.m_WaitQueue.Add(npc);
            //AssignTokensToSide(group, side);
        }
    }

    //-----------------------------------
    // Unregister
    //-----------------------------------
    public void Unregister(PawnAISystem npc)
    {
        GameConstants.Side side = npc.GetUnitCore().GetBasicSystem().GetSide();

        if (!IsSingleSide(side))
        {
            return;
        }

        if (!m_SideQueues.TryGetValue(side, out SideQueue group))
        {
            return;
        }

        if (group.m_WaitQueue.Contains(npc))
        {
            group.m_WaitQueue.Remove(npc);
        }
        if (group.m_WithTokenQueue.Contains(npc))
        {
            group.m_WithTokenQueue.Remove(npc);
            //AssignTokensToSide(group, side);
        }
    }

    //-----------------------------------
    // AssignTokensToSide
    // - 填满该 Side 的令牌
    //-----------------------------------
    private bool AssignTokensToSide(SideQueue group, GameConstants.Side side)
    {
        bool assignedAny = false;

        while (group.m_WithTokenQueue.Count < group.m_TokenLimit && group.m_WaitQueue.Count > 0)
        {
            PawnAISystem npc = group.m_WaitQueue[0];
            group.m_WaitQueue.RemoveAt(0);

            if (npc == null)
            {
                continue;
            }

            if (group.m_WithTokenQueue.Contains(npc))
            {
                continue;
            }

            group.m_WithTokenQueue.Add(npc);
            npc.OnObtainToken();
            assignedAny = true;
        }

        return assignedAny;
    }

    //-----------------------------------
    // ReturnToken
    //-----------------------------------
    public void ReturnToken(PawnAISystem npc)
    {
        GameConstants.Side side = npc.GetUnitCore().GetBasicSystem().GetSide();

        if (!IsSingleSide(side))
        {
            return;
        }

        if (!m_SideQueues.TryGetValue(side, out SideQueue group))
        {
            return;
        }

        if (group.m_WithTokenQueue.Contains(npc))
        {
            group.m_WithTokenQueue.Remove(npc);

            if (!group.m_WaitQueue.Contains(npc))
            {
                group.m_WaitQueue.Add(npc);
            }

            //AssignTokensToSide(group, side);
        }
    }

    //-----------------------------------
    // TryObtainToken
    //-----------------------------------
    public bool TryObtainToken(PawnAISystem npc)
    {
        if (npc.HasAttackToken())
        {
            return true;
        }

        GameConstants.Side side = npc.GetUnitCore().GetBasicSystem().GetSide();

        if (!IsSingleSide(side))
        {
            return false;
        }

        if (!m_SideQueues.TryGetValue(side, out SideQueue group))
        {
            return false;
        }

        int tokenNum = group.m_TokenLimit;

        // 已满 → 回收一个非Guard的
        if (group.m_WithTokenQueue.Count >= tokenNum)
        {
            PawnAISystem toRecycle = null;
            for (int i = 0; i < group.m_WithTokenQueue.Count; ++i)
            {
                if (!group.m_WithTokenQueue[i].IsGuardToken())
                {
                    toRecycle = group.m_WithTokenQueue[i];
                    break;
                }
            }

            if (toRecycle != null)
            {
                // 注意：这里直接调本类的 ReturnToken，会作用在同一份 List 上（因为是 class）
                ReturnToken(toRecycle);
            }
        }

        // 回收后再看一次
        if (group.m_WithTokenQueue.Count < tokenNum)
        {
            if (group.m_WaitQueue.Contains(npc))
            {
                group.m_WaitQueue.Remove(npc);
            }

            if (!group.m_WithTokenQueue.Contains(npc))
            {
                group.m_WithTokenQueue.Add(npc);
                npc.OnObtainToken();
                return true;
            }

            return false;
        }

        return false;
    }
}
