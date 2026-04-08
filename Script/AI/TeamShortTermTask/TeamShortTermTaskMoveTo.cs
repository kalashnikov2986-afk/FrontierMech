using System.Collections.Generic;
using UnityEngine;
//---------------------------------
// 团队短期任务：移动
//---------------------------------
public class TeamShortTermTaskMoveTo : TeamShortTermTaskBase
{
    // 定义短期任务的参数类
    public class TeamShortTermTaskMoveToParam : ITeamShortTermTaskParam
    {
        public bool m_bFire;// 是否开火
        public Vector3 m_MoveDest;// 移动目标位置
        public Vector3 m_MoveDir;// 移动方向
        // 获取任务类型
        public TeamShortTermTaskType GetTeamShortTermTaskType()
        {
            return TeamShortTermTaskType.ShortTermMoveTo;// 返回移动任务类型
        }
    }
    // 保存当前的移动任务参数
    protected TeamShortTermTaskMoveToParam m_MoveToFireParams;
    // 构造函数，初始化任务并设置团队
    public TeamShortTermTaskMoveTo(AITeam team) : base(team) { }
    // 获取任务类型
    public override TeamShortTermTaskType GetTeamShortTermTaskType()
    {
        return TeamShortTermTaskType.ShortTermMoveTo;
    }
    // 启动短期任务
    public override void StartTeamShortTermTask(ITeamShortTermTaskParam param)
    {
        base.StartTeamShortTermTask(param);// 调用父类的开始任务方法
        m_MoveToFireParams = (TeamShortTermTaskMoveToParam)param;// 设置任务参数
        // 获取团队成员的队形位置和方向
        List<Vector3> outPoses;
        List<Vector3> outDirs;
        LevelTeamManager.GetMemberFormationForTeam(m_AITeam
            , m_MoveToFireParams.m_MoveDest
            , m_MoveToFireParams.m_MoveDir
            , null
            , null
            , out outPoses
            , out outDirs
            , GameConstants.m_DefaultFormationDistance);
        // 遍历所有团队成员，分配移动任务
        for (int i = 0; i < m_AITeam.m_Members.Count; i++)
        {
            if (!m_AITeam.m_Members[i].GetUnitCore().GetBasicSystem().CanMove())
            {
                // 创建防守任务
                AIRoleDefend.PawnTaskDefend pawnTask = new AIRoleDefend.PawnTaskDefend();
                pawnTask.m_PawnPosition = m_AITeam.m_Members[i].GetUnitCore().transform.position;
                pawnTask.m_PawnPosition = outPoses[i];
                m_AITeam.m_Members[i].SetNextRoleTask(pawnTask); // 分配任务给团队成员
            }
            else
            {
                AIRoleMoveTo.PawnTaskMove pawnTask = new AIRoleMoveTo.PawnTaskMove();
                pawnTask.m_MoveDest = outPoses[i];// 设置成员的目标位置
                pawnTask.m_MoveDir = outDirs[i];// 设置成员的移动方向
                pawnTask.m_bFire = m_MoveToFireParams.m_bFire;// 设置是否开火
                m_AITeam.m_Members[i].SetNextRoleTask(pawnTask); // 分配任务给团队成员
            }
        }
    }
    // 重新分配短期任务给某个成员
    public override void ReassignToMember(PawnAISystem member)
    {
        // 为成员创建移动任务
        AIRoleMoveTo.PawnTaskMove pawnTask = new AIRoleMoveTo.PawnTaskMove();
        pawnTask.m_MoveDest = m_MoveToFireParams.m_MoveDest;// 设置目标位置
        pawnTask.m_MoveDir = m_MoveToFireParams.m_MoveDir;// 设置移动方向
        pawnTask.m_bFire = m_MoveToFireParams.m_bFire;// 设置是否开火
        member.SetNextRoleTask(pawnTask); // 分配任务给成员

    }

    public bool HasTeamArrived()
    {
        Debug.Assert(m_AITeam.m_Leader != null);
        if (m_AITeam.m_Leader == null || m_AITeam.m_Leader.GetUnitCore().GetBasicSystem().IsDead())
        {
            return false; // 如果有成员不健康，返回false
        }
        AIRoleBase role = m_AITeam.m_Leader.GetAIRole();
        if (role == null || role.GetPawnTaskType() != PawnTaskType.Move)
        {
            return false; // 如果没有任务或任务不是移动类型，返回false
        }

        // 如果任务是"移动"类型，检查成员是否已经到达目标
        AIRoleMoveTo moveTo = (AIRoleMoveTo)role; // 将任务转换为移动任务
        if (!moveTo.IsArrived()) // 如果成员未到达目标，返回false
        {
            return false; // 如果移动任务没有完成，返回false
        }
        return true; // 所有成员都到达了目标，返回true
    }
}
