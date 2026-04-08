using System.Collections.Generic;
using UnityEngine;
//-----------------------------
// 团队短期任务：防守
//-----------------------------
public class TeamShortTermTaskDefend : TeamShortTermTaskBase
{
    // 定义防守任务的参数类
    public class TeamShortTermTaskDefendParam : ITeamShortTermTaskParam
    {
        public Vector3 m_DefendCenter;// 防守的中心位置
        public Vector3 m_DefendDir;// 防守的方向
        public float m_DefendRadius;// 防守的半径
        // 获取当前任务类型，返回防守任务类型
        public TeamShortTermTaskType GetTeamShortTermTaskType()
        {
            return TeamShortTermTaskType.ShortTermDefend;// 返回短期防守任务类型
        }
    }
    // 当前防守任务的参数
    protected TeamShortTermTaskDefendParam m_DefendParam;
    // 构造函数，初始化任务并设置团队
    public TeamShortTermTaskDefend(AITeam team) : base(team) { }

    // 获取任务类型，返回防守任务类型
    public override TeamShortTermTaskType GetTeamShortTermTaskType()
    {
        return TeamShortTermTaskType.ShortTermDefend;
    }
    // 启动防守任务
    public override void StartTeamShortTermTask(ITeamShortTermTaskParam param)
    {
        base.StartTeamShortTermTask(param);// 调用父类的启动任务方法
        m_DefendParam = (TeamShortTermTaskDefendParam)param;// 将传入的参数转换为防守任务参数
        Defend();// 执行防守任务
    }
    // 执行防守任务
    private void Defend()
    {
        // 遍历团队成员，为每个成员分配防守任务
        List<Vector3> outPoses;
        List<Vector3> outDirs;
        LevelTeamManager.GetMemberFormationForTeam(m_AITeam, m_DefendParam.m_DefendCenter, m_DefendParam.m_DefendDir, null, null, out outPoses, out outDirs, GameConstants.m_DefaultFormationDistance);
        for (int i = 0; i < m_AITeam.m_Members.Count; i++)
        {
            if (m_AITeam.m_Members[i].GetAIData().AllowDefend())
            {
                // 创建防守任务
                AIRoleDefend.PawnTaskDefend pawnTask = new AIRoleDefend.PawnTaskDefend();
                pawnTask.m_PawnPosition = m_AITeam.m_Members[i].GetUnitCore().transform.position;
                pawnTask.m_TeamDefendCenter = m_DefendParam.m_DefendCenter;// 设置防守中心
                pawnTask.m_TeamDefendDir = m_DefendParam.m_DefendDir;// 设置防守方向
                pawnTask.m_TeamDefendRadius = m_DefendParam.m_DefendRadius; // 设置防守半径
                pawnTask.m_PawnPosition = outPoses[i];
                // 将防守任务分配给成员
                m_AITeam.m_Members[i].SetNextRoleTask(pawnTask);
            }
            else if(m_AITeam.m_Members[i].GetAIData().AllowEngage())
            {
                if (m_AITeam.m_Members[i].GetCurPawnTask() == null || m_AITeam.m_Members[i].GetCurPawnTask().GetPawnTaskType() != PawnTaskType.Engage)
                {
                    AIRoleEngage.PawnTaskEngage pawnTask = new AIRoleEngage.PawnTaskEngage();
                    m_AITeam.m_Members[i].SetNextRoleTask(pawnTask);
                }
            }
        }
    }
    // 重新分配防守任务给某个成员
    public override void ReassignToMember(PawnAISystem member)
    {
        // 创建新的防守任务
        AIRoleDefend.PawnTaskDefend pawnTask = new AIRoleDefend.PawnTaskDefend();

        pawnTask.m_TeamDefendCenter = m_DefendParam.m_DefendCenter;// 设置防守中心
        pawnTask.m_TeamDefendDir = m_DefendParam.m_DefendDir;// 设置防守方向
        pawnTask.m_TeamDefendRadius = m_DefendParam.m_DefendRadius;// 设置防守半径
        pawnTask.m_PawnPosition = m_DefendParam.m_DefendCenter;
        // 将防守任务分配给指定成员
        member.SetNextRoleTask(pawnTask);
    }
}