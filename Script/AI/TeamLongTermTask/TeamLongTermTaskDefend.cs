using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
//---------------------------------
// 团队长期任务：防守任务
//---------------------------------
public class TeamLongTermTaskDefend : TeamLongTermTaskBase
{
    // 长期防守任务参数
    public class TeamLongTermTaskDefendParam : ITeamLongTermTaskParam
    {
        public Vector3 m_DefendCenter;// 防守的中心位置
        public Vector3 m_DefendDir;// 防守方向
        public float m_DefendRadius; // 防守半径

        // 克隆当前的防守任务参数
        public ITeamLongTermTaskParam Clone()
        {
            TeamLongTermTaskDefendParam ret = new TeamLongTermTaskDefendParam();
            ret.m_DefendCenter = m_DefendCenter;// 复制防守中心位置
            ret.m_DefendDir = m_DefendDir;// 复制防守方向
            ret.m_DefendRadius = m_DefendRadius;// 复制防守半径
            return ret;
        }

        public string PrintInfo()
        {
            Vector3 dir = m_DefendDir;
            float mag = dir.magnitude;
            Vector3 dirN = (mag > 0.0001f) ? (dir / mag) : Vector3.zero;

            StringBuilder sb = new StringBuilder(128);
            sb.Append("[LongTermDefend] ");
            sb.Append("Center=").Append(m_DefendCenter.ToString("F2")).Append(", ");
            sb.Append("Dir=").Append(dir.ToString("F2")).Append(" (N=").Append(dirN.ToString("F2")).Append("), ");
            sb.Append("DefendRadius=").Append(m_DefendRadius.ToString("F2"));
            return sb.ToString();
        }

        // 获取任务类型，防守任务
        public TeamLongTermTaskType GetTeamLongTermTaskType()
        {
            return TeamLongTermTaskType.LongTermDefend;// 返回长期防守任务类型
        }
    }
    //-----------------------------------
    // TeamLongTermTaskDefend - Leash(牵引绳) 控制
    //-----------------------------------
    private bool m_bReturningToDefend = false;
    private float m_OutOfLeashTimer = 0.0f;
    private float m_InLeashTimer = 0.0f;
    private float m_ReturnStartTime = float.NegativeInfinity;
    private float m_LastUpdateTime = float.NegativeInfinity;

    // 可调参数（建议先用这个）
    // break > resume 才有滞回，避免抖动
    private const float k_LeashBreakRatio = 1.35f;     // 触发回防
    private const float k_LeashResumeRatio = 1.05f;    // 回到此范围内才允许恢复交火
    private const float k_OutHoldTime = 2.0f;          // 连续超出多久才触发回防
    private const float k_InHoldTime = 0.8f;           // 连续回到范围多久才退出回防
    private const float k_MinReturnLockTime = 2.5f;    // 回防最短锁定，避免刚回头又追出去
    // 当前任务的防守参数
    private TeamLongTermTaskDefendParam m_TaskDefendParams;
    // 获取团队长期任务的类型，这里是防守任务
    public override TeamLongTermTaskType GetTeamLongTermTaskType()
    {
        return TeamLongTermTaskType.LongTermDefend;
    }
    // 构造函数，初始化团队任务
    public TeamLongTermTaskDefend(AITeam team) : base(team) { }
    // 启动长期任务
    public override void StartTeamLongTermTask(ITeamLongTermTaskParam param)
    {
        base.StartTeamLongTermTask(param);// 调用父类方法
        m_TaskDefendParams = (TeamLongTermTaskDefendParam)param;// 将传入的参数转换为防守任务参数
        //Move();// 开始移动
        Defend();
    }
    // 更新长期任务
    public override void OnUpdateTeamLongTermTask()
    {
        base.OnUpdateTeamLongTermTask();

        float dt = GetUpdateDeltaTime();

        // ★Leash: 先处理回防状态
        if (UpdateLeashAndMaybeReturn(dt))
        {
            return; // 正在回防，短期任务由这里接管
        }

        // ---------你原来的逻辑---------
        TeamShortTermTaskBase currentTask = m_Team.GetCurTeamShortTermTask();
        if (currentTask == null) return;

        if (currentTask.GetTeamShortTermTaskType() == TeamShortTermTaskType.ShortTermMoveTo)
        {
            TeamShortTermTaskMoveTo moveToTask = (TeamShortTermTaskMoveTo)currentTask;
            if (moveToTask.HasTeamArrived())
            {
                Defend();
            }
        }
    }
    // 执行防守前的移动任务
    private void Move()
    {
        // 创建一个短期移动任务的参数
        TeamShortTermTaskMoveTo.TeamShortTermTaskMoveToParam teamShortTermMoveParam = new TeamShortTermTaskMoveTo.TeamShortTermTaskMoveToParam();
        
        teamShortTermMoveParam.m_MoveDest = m_TaskDefendParams.m_DefendCenter;// 设置移动目标为防守中心
        teamShortTermMoveParam.m_MoveDir = m_TaskDefendParams.m_DefendDir;
        teamShortTermMoveParam.m_bFire = true;// 设置为可以开火
        // 分配短期任务，执行移动任务
        m_Team.AssignTeamShortTermTask(teamShortTermMoveParam);
    }
    // 执行防守任务
    private void Defend()
    {
        // 创建一个短期防守任务的参数
        TeamShortTermTaskDefend.TeamShortTermTaskDefendParam teamShortTermDefendParam = new TeamShortTermTaskDefend.TeamShortTermTaskDefendParam();

        teamShortTermDefendParam.m_DefendCenter = m_TaskDefendParams.m_DefendCenter;// 设置防守中心
        teamShortTermDefendParam.m_DefendDir = m_TaskDefendParams.m_DefendDir;// 设置防守方向
        teamShortTermDefendParam.m_DefendRadius = m_TaskDefendParams.m_DefendRadius; // 设置防守半径
        // 分配短期防守任务
        m_Team.AssignTeamShortTermTask(teamShortTermDefendParam);
    }

    // 处理团队消息
    public override void OnTeamLongTermTaskMessage(TeamMessage message)
    {
        base.OnTeamLongTermTaskMessage(message);// 调用父类的消息处理方法
        if (message.m_MessageType == TeamMessageEnum.LookAtPos)
        {
            m_Team.LookAt(message.m_TargetPos);
        }
    }

    private float GetUpdateDeltaTime()
    {
        if (m_LastUpdateTime <= 0.0f || float.IsNegativeInfinity(m_LastUpdateTime))
        {
            m_LastUpdateTime = Time.time;
            return 0.0f;
        }
        float dt = Time.time - m_LastUpdateTime;
        m_LastUpdateTime = Time.time;
        return dt;
    }

    private bool UpdateLeashAndMaybeReturn(float dt)
    {
        Vector3 defendCenter = m_TaskDefendParams.m_DefendCenter;
        float defendRadius = m_TaskDefendParams.m_DefendRadius;

        float leashBreakDist = defendRadius * k_LeashBreakRatio;
        float leashResumeDist = defendRadius * k_LeashResumeRatio;

        float distTargetToDefend = GetClosestTargetDistToDefendCenter(defendCenter);
        float distTeamToDefend = Utility.PlaneDistance(m_Team.GetTeamAverageCenter(), defendCenter);

        // 用“目标距离防守点”作为主判定，更符合“被拉走”
        // 同时用“队伍距离防守点”兜底
        float leashMetric = Mathf.Max(distTargetToDefend, distTeamToDefend);

        bool bNeedReturn = leashMetric > leashBreakDist;

        if (!m_bReturningToDefend)
        {
            if (bNeedReturn)
            {
                m_OutOfLeashTimer += dt;
                if (m_OutOfLeashTimer >= k_OutHoldTime)
                {
                    BeginReturnToDefend();
                }
            }
            else
            {
                m_OutOfLeashTimer = 0.0f;
            }

            return false;
        }
        else
        {
            // 回防锁定期：不允许立刻退出
            bool bLocking = (Time.time - m_ReturnStartTime) < k_MinReturnLockTime;

            // 回防时：强制 MoveTo 防守中心（不开火，避免边退边打导致犹豫/抖动）
            ForceMoveToDefendCenter(defendCenter, m_TaskDefendParams.m_DefendDir, false);

            // 判断是否“回到范围内并稳定”
            if (distTeamToDefend <= leashResumeDist)
            {
                m_InLeashTimer += dt;
            }
            else
            {
                m_InLeashTimer = 0.0f;
            }

            // 必须：到达（leader arrived）+ 在范围内稳定 + 非锁定期
            if (!bLocking && m_Team.HasTeamArrived() && m_InLeashTimer >= k_InHoldTime)
            {
                EndReturnToDefend();
                Defend(); // 回到防守站位
            }

            return true;
        }
    }

    private float GetClosestTargetDistToDefendCenter(Vector3 defendCenter)
    {
        if (m_Team.GetBlackboard() == null || m_Team.GetBlackboard().m_DetectedTargets == null)
            return 0.0f;
        if (m_Team.GetBlackboard().m_DetectedTargets.Count == 0)
            return 0.0f;

        // 你已有方法：返回从指定 pos 到最近目标 lastKnown 的距离
        return m_Team.GetClosetTargetDistance(defendCenter);
    }

    private void BeginReturnToDefend()
    {
        m_bReturningToDefend = true;
        m_ReturnStartTime = Time.time;
        m_OutOfLeashTimer = 0.0f;
        m_InLeashTimer = 0.0f;
    }

    private void EndReturnToDefend()
    {
        m_bReturningToDefend = false;
        m_OutOfLeashTimer = 0.0f;
        m_InLeashTimer = 0.0f;
    }

    private void ForceMoveToDefendCenter(Vector3 center, Vector3 dir, bool bFire)
    {
        TeamShortTermTaskBase currentTask = m_Team.GetCurTeamShortTermTask();
        if (currentTask != null && currentTask.GetTeamShortTermTaskType() == TeamShortTermTaskType.ShortTermMoveTo)
        {
            // 已经在 MoveTo，就不要反复 Assign（避免 abort 抖动）
            return;
        }

        TeamShortTermTaskMoveTo.TeamShortTermTaskMoveToParam teamShortTermMoveParam =
            new TeamShortTermTaskMoveTo.TeamShortTermTaskMoveToParam();

        teamShortTermMoveParam.m_MoveDest = center;
        teamShortTermMoveParam.m_MoveDir = dir;
        teamShortTermMoveParam.m_bFire = bFire;

        m_Team.AssignTeamShortTermTask(teamShortTermMoveParam);
    }

}
