using System.Collections.Generic;
using UnityEngine;
//-----------------------------
// 团队短期任务：空闲
//-----------------------------
public class TeamShortTermTaskIdle : TeamShortTermTaskBase
{
    public class TeamShortTermTaskIdleParam : ITeamShortTermTaskParam
    {
        public TeamShortTermTaskType GetTeamShortTermTaskType()
        {
            return TeamShortTermTaskType.ShortTermIdle;
        }
    }
    public TeamShortTermTaskIdle(AITeam team) : base(team) { }

    public override TeamShortTermTaskType GetTeamShortTermTaskType()
    {
        return TeamShortTermTaskType.ShortTermIdle;
    }
    public override void StartTeamShortTermTask(ITeamShortTermTaskParam param)
    {
        base.StartTeamShortTermTask(param);
        for (int i = 0; i < m_AITeam.m_Members.Count; i++)
        {
            AIRoleIdle.PawnTaskIdle pawnTask = new AIRoleIdle.PawnTaskIdle();
            m_AITeam.m_Members[i].SetNextRoleTask(pawnTask);
        }
    }
    public override void ReassignToMember(PawnAISystem member)
    {
        AIRoleIdle.PawnTaskIdle pawnTask = new AIRoleIdle.PawnTaskIdle();
        member.SetNextRoleTask(pawnTask);
    }

}