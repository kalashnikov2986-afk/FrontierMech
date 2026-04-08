using System.Collections.Generic;
using UnityEngine;
//-------------------------------------
//长期任务空闲
//-------------------------------------
public class TeamLongTermTaskIdle : TeamLongTermTaskBase
{
    // 长期任务空闲的参数类
    public class TeamLongTermTaskIdleParam : ITeamLongTermTaskParam
    {
        // 克隆当前的空闲任务参数
        public ITeamLongTermTaskParam Clone()
        {
            TeamLongTermTaskIdleParam ret = new TeamLongTermTaskIdleParam();
            return ret;// 返回一个新的空闲任务参数实例
        }
        // 获取当前任务的类型，这里是“长期空闲”任务
        public TeamLongTermTaskType GetTeamLongTermTaskType()
        {
            return TeamLongTermTaskType.LongTermIdle;// 返回长期空闲任务类型
        }

        public string PrintInfo()
        {
            return "[LongTermIdle]";
        }
    }
    // 保存当前空闲任务的参数
    private TeamLongTermTaskIdleParam m_TaskIdleParams;
    // 构造函数，初始化团队和任务类型
    public TeamLongTermTaskIdle(AITeam team) : base(team)
    {
        // 在构造函数中没有执行任务逻辑，默认任务为空闲
    }
    // 获取任务类型，返回“长期空闲”任务类型
    public override TeamLongTermTaskType GetTeamLongTermTaskType()
    {
        return TeamLongTermTaskType.LongTermIdle;// 返回长期空闲任务类型
    }
    // 启动长期任务，传入任务参数并执行空闲任务
    public override void StartTeamLongTermTask(ITeamLongTermTaskParam param)
    {
        base.StartTeamLongTermTask(param);// 调用父类的启动任务方法
        m_TaskIdleParams = (TeamLongTermTaskIdleParam)param;// 设置当前任务参数为空闲任务参数
        // 创建一个子团队短期任务空闲的参数对象
        TeamShortTermTaskIdle.TeamShortTermTaskIdleParam subTeamIdleParam = new TeamShortTermTaskIdle.TeamShortTermTaskIdleParam();
        // 分配短期任务：将子团队设置为执行空闲任务
        m_Team.AssignTeamShortTermTask(subTeamIdleParam);
    }
}
