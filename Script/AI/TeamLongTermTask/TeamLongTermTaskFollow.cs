using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class TeamLongTermTaskFollow : TeamLongTermTaskBase
{
    public class TeamLongTermTaskFollowParam : ITeamLongTermTaskParam
    {
        public AITeam m_FollowTarget;
        public Transform m_FollowTargetTransform;
        public Vector2 m_FollowOffset;
        public ITeamLongTermTaskParam Clone()
        {
            TeamLongTermTaskFollowParam ret = new TeamLongTermTaskFollowParam();
            ret.m_FollowTarget = m_FollowTarget;
            ret.m_FollowOffset = m_FollowOffset;
            ret.m_FollowTargetTransform = m_FollowTargetTransform;
            return ret;
        }
        public TeamLongTermTaskType GetTeamLongTermTaskType()
        {
            return TeamLongTermTaskType.LongTermFollow;
        }

        public string PrintInfo()
        {
            string teamStr = (m_FollowTarget != null) ? m_FollowTarget.ToString() : "null";
            string tfName = (m_FollowTargetTransform != null) ? m_FollowTargetTransform.name : "null";
            string tfPos = (m_FollowTargetTransform != null) ? m_FollowTargetTransform.position.ToString("F2") : "null";

            StringBuilder sb = new StringBuilder(160);
            sb.Append("[LongTermFollow] ");
            sb.Append("FollowTeam=").Append(teamStr).Append(", ");
            sb.Append("FollowTransform=").Append(tfName).Append(", ");
            sb.Append("TargetPos=").Append(tfPos).Append(", ");
            sb.Append("Offset=").Append(m_FollowOffset.ToString("F2"));
            return sb.ToString();
        }
    }
    private TeamLongTermTaskFollowParam m_TaskFollowParams;
    //private List<Vector3> m_SubTeamMoveDestOffset;
    private Vector3 m_FollowTargetLastKnownPosition;
    private Vector3 m_FollowTargetDirection;
    private float m_LastCheckTime = Mathf.NegativeInfinity;
    //private float m_StayTime = 0;
    //private bool m_bFormationCleared = true;
    private Vector3 m_CurMovePt;

    private float m_LastUpdateTime = Mathf.NegativeInfinity;
    public TeamLongTermTaskFollow(AITeam team) : base(team)
    {
       
    }

    public override TeamLongTermTaskType GetTeamLongTermTaskType()
    {
        return TeamLongTermTaskType.LongTermFollow;
    }

    public override void StartTeamLongTermTask(ITeamLongTermTaskParam param)
    {
        base.StartTeamLongTermTask(param);
        m_TaskFollowParams = (TeamLongTermTaskFollowParam)param;

        Vector3 FollowPos = Vector3.zero;
        if (m_TaskFollowParams.m_FollowTarget != null)
            FollowPos = m_TaskFollowParams.m_FollowTarget.GetTeamAverageCenter();
        else if (m_TaskFollowParams.m_FollowTargetTransform != null)
            FollowPos = m_TaskFollowParams.m_FollowTargetTransform.position;

        m_FollowTargetLastKnownPosition = FollowPos;
        m_FollowTargetDirection = m_TaskFollowParams.m_FollowTargetTransform.forward;
        m_LastCheckTime = Mathf.NegativeInfinity;
        MoveToFollow();
    }
    public override void OnUpdateTeamLongTermTask()
    {
        base.OnUpdateTeamLongTermTask();

        if (m_LastCheckTime + GameConstants.FollowCheckInterval <= Time.time)
        {
            m_LastCheckTime = Time.time;

            Vector3 FollowPos = Vector3.zero;
            if (m_TaskFollowParams.m_FollowTarget != null)
                FollowPos = m_TaskFollowParams.m_FollowTarget.GetTeamAverageCenter();
            else if (m_TaskFollowParams.m_FollowTargetTransform != null)
            {
                FollowPos = m_TaskFollowParams.m_FollowTargetTransform.position;
                Vector3 dir = m_TaskFollowParams.m_FollowTargetTransform.forward;
                dir.y = 0;
                if (dir.sqrMagnitude > 0.0001f)
                    m_FollowTargetDirection = dir.normalized;
            }
                
            float distance = Utility.PlaneDistance (FollowPos, m_FollowTargetLastKnownPosition);

            if (distance > GameConstants.FollowUpdateMinDistance)
            {

                m_FollowTargetDirection = Utility.PlaneDirectionAtoB3D(m_FollowTargetLastKnownPosition, FollowPos);
                m_FollowTargetLastKnownPosition = FollowPos;
                MoveToFollow();
                //m_StayTime = 0;
            }
            /*
            else
            {
                float lastStayTime = m_StayTime;
                m_StayTime += (Time.time - m_LastUpdateTime);
                if (lastStayTime < GameConstants.FollowToDefendTime && m_StayTime >= GameConstants.FollowToDefendTime)
                {
                    Defend();
                }
            }
            */
            m_LastUpdateTime = Time.time;

        }
        // 获取当前短期任务
        TeamShortTermTaskBase currentTask = m_Team.GetCurTeamShortTermTask();

        // 如果没有短期任务，直接返回
        if (currentTask == null) return;

        // 如果当前短期任务是“移动到目标”
        if (currentTask.GetTeamShortTermTaskType() == TeamShortTermTaskType.ShortTermMoveTo)
        {
            TeamShortTermTaskMoveTo moveToTask = (TeamShortTermTaskMoveTo)currentTask;

            // 如果团队已经到达目标位置，则开始防守
            if (moveToTask.HasTeamArrived())
            {
                Defend();
            }
        }
    }
    public void MoveToFollow()
    {
        // 创建一个短期移动任务的参数
        TeamShortTermTaskMoveTo.TeamShortTermTaskMoveToParam teamShortTermMoveParam = new TeamShortTermTaskMoveTo.TeamShortTermTaskMoveToParam();
        
        // 1) 取跟随目标位置
        Vector3 followPos = m_FollowTargetLastKnownPosition;

        // 2) 取“目标朝向”的 forward/right（都压到水平面）
        Vector3 forward = m_FollowTargetDirection;
        forward.y = 0;
        if (forward.sqrMagnitude < 0.0001f)
        {
            forward = Vector3.forward;
        }
        forward.Normalize();

        Vector3 right = Vector3.Cross(Vector3.up, forward);
        right.Normalize();

        // 3) 把 Vector2 offset（x=右偏, y=前偏）转换为世界偏移
        Vector3 offsetWorld =
            right * m_TaskFollowParams.m_FollowOffset.x +
            forward * m_TaskFollowParams.m_FollowOffset.y;

        // 4) 目标点 = 跟随点 + 朝向偏移
        teamShortTermMoveParam.m_MoveDest = followPos + offsetWorld;

        // 朝向仍然用目标方向
        teamShortTermMoveParam.m_MoveDir = forward;

        // 是否允许移动中开火（你原本是 true）
        teamShortTermMoveParam.m_bFire = true;

        m_CurMovePt = teamShortTermMoveParam.m_MoveDest;

        // 分配短期任务，执行移动任务
        m_Team.AssignTeamShortTermTask(teamShortTermMoveParam);
    }

    private void Defend()
    {
        // 创建一个短期防守任务的参数
        TeamShortTermTaskDefend.TeamShortTermTaskDefendParam teamShortTermDefendParam = new TeamShortTermTaskDefend.TeamShortTermTaskDefendParam();

        teamShortTermDefendParam.m_DefendCenter = m_CurMovePt;// 设置防守中心
        teamShortTermDefendParam.m_DefendDir = m_FollowTargetDirection;// 设置防守方向
        teamShortTermDefendParam.m_DefendRadius = GameConstants.FollowDefendRadius; // 设置防守半径
        // 分配短期防守任务
        m_Team.AssignTeamShortTermTask(teamShortTermDefendParam);
    }
}
