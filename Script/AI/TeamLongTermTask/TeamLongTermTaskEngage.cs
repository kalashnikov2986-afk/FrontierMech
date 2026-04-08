using System.Collections.Generic;
using System.Text;
using UnityEngine;
//----------------------------------
//团队长期任务：进攻任务
//----------------------------------
public class TeamLongTermTaskEngage : TeamLongTermTaskBase
{
    // 团队长期任务：进攻任务的参数类
    public class TeamLongTermTaskEngageParam : ITeamLongTermTaskParam
    {
        public Vector3 m_EngageDefendCenter;// 进攻防守中心位置
        public Vector3 m_EngageDefendDir;// 进攻防守方向
        public float m_DefendRadius; // 进攻后防守半径
        // 克隆当前进攻任务参数
        public ITeamLongTermTaskParam Clone()
        {
            TeamLongTermTaskEngageParam ret = new TeamLongTermTaskEngageParam();
            ret.m_EngageDefendCenter = m_EngageDefendCenter;// 克隆防守中心位置
            //ret.m_EngageDefendCenter = m_EngageDefendCenter;// 克隆防守方向
            ret.m_EngageDefendDir = m_EngageDefendDir;
            ret.m_DefendRadius = m_DefendRadius;
            return ret;
        }
        // 获取任务类型，这里是进攻任务
        public TeamLongTermTaskType GetTeamLongTermTaskType()
        {
            return TeamLongTermTaskType.LongTermEngage;// 返回进攻任务类型
        }

        public string PrintInfo()
        {
            Vector3 dir = m_EngageDefendDir;
            float mag = dir.magnitude;
            Vector3 dirN = (mag > 0.0001f) ? (dir / mag) : Vector3.zero;

            StringBuilder sb = new StringBuilder(128);
            sb.Append("[LongTermEngage] ");
            sb.Append("Center=").Append(m_EngageDefendCenter.ToString("F2")).Append(", ");
            sb.Append("Dir=").Append(dir.ToString("F2")).Append(" (N=").Append(dirN.ToString("F2")).Append("), ");
            sb.Append("DefendRadius=").Append(m_DefendRadius.ToString("F2"));
            return sb.ToString();
        }
    }
    // 存储子团队当前的目标路径索引
    private TeamLongTermTaskEngageParam m_TaskEngageParams;
    private bool m_bTargetOutOfRange = false;
    // 获取任务类型，返回“长期进攻”任务类型
    public override TeamLongTermTaskType GetTeamLongTermTaskType()
    {
        return TeamLongTermTaskType.LongTermEngage;
    }
    // 构造函数，初始化任务并设置团队
    public TeamLongTermTaskEngage(AITeam team) : base(team){}
    // 启动长期进攻任务
    public override void StartTeamLongTermTask(ITeamLongTermTaskParam param)
    {
        base.StartTeamLongTermTask(param);// 调用父类的启动任务方法
        m_TaskEngageParams = (TeamLongTermTaskEngageParam)param;// 设置当前任务参数为进攻任务参数
         // 如果团队已检测到目标，开始进攻
        if (m_Team.GetBlackboard().m_DetectedTargets.Count > 0)
        {
            Engage();// 开始进攻任务
        }
        else
        {
            Move();// 如果没有目标，开始移动
        }
    }
    // 启动团队移动任务
    public void Move()
    {
        // 获取当前短期任务
        TeamShortTermTaskBase currentTask = m_Team.GetCurTeamShortTermTask();
        if (currentTask == null || currentTask.GetTeamShortTermTaskType() != TeamShortTermTaskType.ShortTermMoveTo)
        {
            // 创建一个短期移动任务的参数
            TeamShortTermTaskMoveTo.TeamShortTermTaskMoveToParam teamShortTermMoveParam = new TeamShortTermTaskMoveTo.TeamShortTermTaskMoveToParam();

            teamShortTermMoveParam.m_MoveDest = m_TaskEngageParams.m_EngageDefendCenter;// 设置移动目标为防守中心
            teamShortTermMoveParam.m_MoveDir = m_TaskEngageParams.m_EngageDefendDir;
            teamShortTermMoveParam.m_bFire = true;// 设置为可以开火
            // 分配短期任务，执行移动任务
            m_Team.AssignTeamShortTermTask(teamShortTermMoveParam);
        }
    }
    // 启动团队进攻任务
    public void Engage()
    {
        TeamShortTermTaskBase currentTask = m_Team.GetCurTeamShortTermTask();
        if (currentTask == null || currentTask.GetTeamShortTermTaskType() != TeamShortTermTaskType.ShortTermEngage)
        {
            TeamShortTermTaskEngage.TeamShortTermTaskEngageParam subTeamEngageParam =
                new TeamShortTermTaskEngage.TeamShortTermTaskEngageParam();

            subTeamEngageParam.m_EngageDefendCenter = m_TaskEngageParams.m_EngageDefendCenter;
            subTeamEngageParam.m_EngageDefendDir = m_TaskEngageParams.m_EngageDefendDir;

            m_Team.AssignTeamShortTermTask(subTeamEngageParam);
        }
    }
    // 启动团队防守任务（为了进入防守位置）
    public void Defend()
    {
        // 获取当前短期任务
        TeamShortTermTaskBase currentTask = m_Team.GetCurTeamShortTermTask();
        // 如果当前任务不是防守任务，则分配防守任务
        if (currentTask == null || currentTask.GetTeamShortTermTaskType() != TeamShortTermTaskType.ShortTermDefend)
        {
            // 创建防守任务的参数
            TeamShortTermTaskDefend.TeamShortTermTaskDefendParam teamShortTermDefendParam = new TeamShortTermTaskDefend.TeamShortTermTaskDefendParam();
            teamShortTermDefendParam.m_DefendCenter = m_TaskEngageParams.m_EngageDefendCenter;// 设置防守中心
            teamShortTermDefendParam.m_DefendDir = m_TaskEngageParams.m_EngageDefendDir;// 设置防守方向
            teamShortTermDefendParam.m_DefendRadius = m_TaskEngageParams.m_DefendRadius;// 设置防守半径
            // 分配短期防守任务
            m_Team.AssignTeamShortTermTask(teamShortTermDefendParam);
        }
    }
    // 更新长期进攻任务
    public override void OnUpdateTeamLongTermTask()
    {
        base.OnUpdateTeamLongTermTask();// 调用父类的更新方法
        // 获取当前短期任务
        TeamShortTermTaskBase currentTask = m_Team.GetCurTeamShortTermTask();

        // 如果没有短期任务，直接返回
        if (currentTask == null) return;

        // 如果当前短期任务是“移动到目标”
        if (currentTask.GetTeamShortTermTaskType() == TeamShortTermTaskType.ShortTermMoveTo)
        {
            TeamShortTermTaskMoveTo moveToTask = (TeamShortTermTaskMoveTo)currentTask;

            // 如果团队已经到达目标位置，则开始防守(为了进入各自的防守位置)
            if (moveToTask.HasTeamArrived())
            {
                //Defend();// 进入防守任务
                Engage();
                m_bTargetOutOfRange = false;
            }
            else if(m_bTargetOutOfRange)
            {
                float dist = m_Team.GetClosetTargetDistance(m_Team.GetTeamAverageCenter());
                if(dist < m_Team.GetAveragePreferCombatDistance())
                {
                    m_bTargetOutOfRange = false;
                    Engage();
                    //Defend();
                }
            }
        }
        //else if(currentTask.GetTeamShortTermTaskType() != TeamShortTermTaskType.ShortTermMoveTo)
        else if (currentTask.GetTeamShortTermTaskType() == TeamShortTermTaskType.ShortTermEngage)
        {
            if (m_Team.GetBlackboard().m_DetectedTargets.Count != 0)
            {
                if (Time.time - m_Team.GetBlackboard().m_LastAttackTime > 7.5f)
                {
                    m_bTargetOutOfRange = true;
                    m_TaskEngageParams.m_EngageDefendCenter = m_Team.GetBlackboard().m_DetectedTargets[0].m_LastKnownPosition;
                    Move();
                }
                
            }
        }
    }
    // 处理团队消息
    public override void OnTeamLongTermTaskMessage(TeamMessage message)
    {
        base.OnTeamLongTermTaskMessage(message);// 调用父类的消息处理方法
        // 如果接收到“首次发现目标”消息，开始进攻
        if (message.m_MessageType == TeamMessageEnum.FirstTargetDetected)
        {
            Engage();
        }
        // 如果接收到“无目标”消息，开始移动
        else if (message.m_MessageType == TeamMessageEnum.NoTarget)
        {
            //Move();
            Defend();
        }
    }
}
