using System.Collections.Generic;
using System.Text;
using UnityEngine;
public class TeamLongTermTaskPatrol : TeamLongTermTaskBase
{
    public class TeamLongTermTaskPatrolParam : ITeamLongTermTaskParam
    {
        public LightWeightPath m_PatrolPath;
        public float m_PatrolDefendRadius = 150.0f;
        public bool m_bDefendOnFire = true;
       
        public ITeamLongTermTaskParam Clone()
        {
            TeamLongTermTaskPatrolParam ret = new TeamLongTermTaskPatrolParam();
            ret.m_PatrolPath = m_PatrolPath;
            ret.m_PatrolDefendRadius = m_PatrolDefendRadius;
            ret.m_bDefendOnFire = m_bDefendOnFire;
            return ret;
        }

        public TeamLongTermTaskType GetTeamLongTermTaskType()
        {
            return TeamLongTermTaskType.LongTermPatrol;
        }

        public string PrintInfo()
        {
            string pathStr = (m_PatrolPath != null) ? m_PatrolPath.ToString() : "null";

            StringBuilder sb = new StringBuilder(160);
            sb.Append("[LongTermPatrol] ");
            sb.Append("Path=").Append(pathStr).Append(", ");
            sb.Append("DefendRadius=").Append(m_PatrolDefendRadius.ToString("F2")).Append(", ");
            sb.Append("DefendOnFire=").Append(m_bDefendOnFire ? "true" : "false");
            return sb.ToString();
        }
    }
    public int m_TeamCurGoalPathIndex;
    private TeamLongTermTaskPatrolParam m_TeamTaskPatrolParam;

    public TeamLongTermTaskPatrol(AITeam team) : base(team) { }
    public override TeamLongTermTaskType GetTeamLongTermTaskType()
    {
        return TeamLongTermTaskType.LongTermPatrol;
    }
    public override void StartTeamLongTermTask(ITeamLongTermTaskParam param)
    {
        base.StartTeamLongTermTask(param);
        m_TeamTaskPatrolParam = (TeamLongTermTaskPatrolParam)param;
        //Debug.Assert(m_TeamTaskPatrolParam.m_PatrolPoints.Count > 1);
        m_TeamCurGoalPathIndex = 0;
        BackToPatrol();
    }

    public override void OnUpdateTeamLongTermTask()
    {
        base.OnUpdateTeamLongTermTask();
        TeamShortTermTaskBase currentTask = m_Team.GetCurTeamShortTermTask();

        // 如果当前短期任务是“移动到目标”
        if (currentTask == null || currentTask.GetTeamShortTermTaskType() == TeamShortTermTaskType.ShortTermMoveTo)
        {
            TeamShortTermTaskMoveTo moveToTask = (TeamShortTermTaskMoveTo)currentTask;
            // 如果团队已经到达目标位置，移动到下一目标
            if (moveToTask.HasTeamArrived())
            {
                if (m_TeamCurGoalPathIndex + 1 < m_TeamTaskPatrolParam.m_PatrolPath.m_Nodes.Count)
                {
                    m_TeamCurGoalPathIndex++;
                    TeamShortTermTaskMoveTo.TeamShortTermTaskMoveToParam subTeamMoveParam = new TeamShortTermTaskMoveTo.TeamShortTermTaskMoveToParam();
                    subTeamMoveParam.m_MoveDest = m_TeamTaskPatrolParam.m_PatrolPath.GetPos(m_TeamCurGoalPathIndex);
                    subTeamMoveParam.m_MoveDir = Vector3.forward;
                    subTeamMoveParam.m_bFire = true;

                    m_Team.AssignTeamShortTermTask(subTeamMoveParam);
                }
                else if(m_TeamTaskPatrolParam.m_PatrolPath.m_IsLoop)
                {
                    m_TeamCurGoalPathIndex = 0;
                    TeamShortTermTaskMoveTo.TeamShortTermTaskMoveToParam subTeamMoveParam = new TeamShortTermTaskMoveTo.TeamShortTermTaskMoveToParam();
                    subTeamMoveParam.m_MoveDest = m_TeamTaskPatrolParam.m_PatrolPath.GetPos(m_TeamCurGoalPathIndex);
                    subTeamMoveParam.m_MoveDir = Vector3.forward;
                    subTeamMoveParam.m_bFire = true;

                    m_Team.AssignTeamShortTermTask(subTeamMoveParam);
                }
                else
                {
                    Defend();
                }
                
            }
        }
    }
    private void Defend()
    {
        // 创建一个短期防守任务的参数
        TeamShortTermTaskDefend.TeamShortTermTaskDefendParam teamShortTermDefendParam = new TeamShortTermTaskDefend.TeamShortTermTaskDefendParam();
        Vector3 pos = m_TeamTaskPatrolParam.m_PatrolPath.GetPos(m_TeamTaskPatrolParam.m_PatrolPath.m_Nodes.Count - 1);
        Quaternion rot = m_TeamTaskPatrolParam.m_PatrolPath.GetRot(m_TeamTaskPatrolParam.m_PatrolPath.m_Nodes.Count - 1);
        teamShortTermDefendParam.m_DefendCenter = pos;// 设置防守中心
        teamShortTermDefendParam.m_DefendDir = rot * Vector3.forward;// 设置防守方向
        teamShortTermDefendParam.m_DefendRadius = m_TeamTaskPatrolParam.m_PatrolDefendRadius; // 设置防守半径
        // 分配短期防守任务
        m_Team.AssignTeamShortTermTask(teamShortTermDefendParam);
    }
    public override void OnTeamLongTermTaskMessage(TeamMessage message)
    {
        base.OnTeamLongTermTaskMessage(message);

        if(m_TeamTaskPatrolParam.m_bDefendOnFire)
        {
            if (message.m_MessageType == TeamMessageEnum.FirstTargetDetected)
            {
                PatrolDefend(message.m_SpotterPos, message.m_FireDirection, message.m_TargetPos);
            }
            else if (message.m_MessageType == TeamMessageEnum.NoTarget)
            {
                BackToPatrol();
            }
        }
    }

    private void PatrolDefend(Vector3 spotterPos, Vector3 fireDirection, Vector3 attackerPos)
    {
        TeamShortTermTaskBase currentTask = m_Team.GetCurTeamShortTermTask();
        // 如果当前短期任务是“移动到目标”
        if (currentTask == null || currentTask.GetTeamShortTermTaskType() == TeamShortTermTaskType.ShortTermMoveTo)
        {
            TeamShortTermTaskMoveTo moveToTask = (TeamShortTermTaskMoveTo)currentTask;

            TeamShortTermTaskDefend.TeamShortTermTaskDefendParam subTeamDefendParam = new TeamShortTermTaskDefend.TeamShortTermTaskDefendParam();
            subTeamDefendParam.m_DefendCenter = (m_Team.GetTeamAverageCenter() + spotterPos) * 0.5f;
            subTeamDefendParam.m_DefendDir = fireDirection;
            subTeamDefendParam.m_DefendRadius = GameConstants.m_PatrolDefendRadius;
            m_Team.AssignTeamShortTermTask(subTeamDefendParam);
        }
    }

    private void BackToPatrol()
    {
        Vector3 pt = m_Team.GetTeamAverageCenter();
        float minDist = float.PositiveInfinity;
        int minIndex = m_TeamCurGoalPathIndex;
        for (int k = 0; k < m_TeamTaskPatrolParam.m_PatrolPath.m_Nodes.Count; ++k)
        {
            float dist = Utility.PlaneDistance(pt, m_TeamTaskPatrolParam.m_PatrolPath.GetPos(k));
            if (dist < minDist)
            {
                minDist = dist;
                minIndex = k;
            }
        }
        m_TeamCurGoalPathIndex = minIndex;

        TeamShortTermTaskMoveTo.TeamShortTermTaskMoveToParam subTeamMoveParam = new TeamShortTermTaskMoveTo.TeamShortTermTaskMoveToParam();
        subTeamMoveParam.m_MoveDest = m_TeamTaskPatrolParam.m_PatrolPath.GetPos(m_TeamCurGoalPathIndex);
        subTeamMoveParam.m_MoveDir = Vector3.forward;
        subTeamMoveParam.m_bFire = true;
        m_Team.AssignTeamShortTermTask(subTeamMoveParam);
    }
}
