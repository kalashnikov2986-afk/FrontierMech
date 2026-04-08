using System;

//----------------------------------
//长期任务类型
//----------------------------------
[Serializable]
public enum TeamLongTermTaskType 
{
    LongTermNone,//无
    LongTermDefend,// 防守任务
    LongTermEngage,// 进攻任务
    LongTermPatrol,// 巡逻任务
    LongTermFollow,// 跟随任务
    LongTermIdle,// 空闲任务，没有特定任务
}

public interface ITeamLongTermTaskParam
{
    // 获取当前任务类型
    public TeamLongTermTaskType GetTeamLongTermTaskType();
    // 克隆当前任务参数，返回一个新的任务参数实例
    public ITeamLongTermTaskParam Clone();
    public string PrintInfo();
}
[Serializable]
public enum TeamShortTermTaskType
{
    ShortTermNone,// 无短期任务
    ShortTermDefend,// 防守任务
    ShortTermEngage,// 进攻任务
    ShortTermMoveTo,// 移动到指定位置任务
    ShortTermIdle,// 空闲任务
}

public interface ITeamShortTermTaskParam
{
    // 获取当前短期任务的类型
    public TeamShortTermTaskType GetTeamShortTermTaskType();

}

[Serializable]
public enum PawnTaskType
{
    None,// 没有任务
    Defend,// 防守任务
    Move,// 移动任务
    Engage,// 进攻任务
    Idle,// 空闲任务
}

public interface IPawnTask
{
    // 获取当前pawn（单位）的任务类型
    public PawnTaskType GetPawnTaskType();
}

public enum TeamMessageEnum
{
    TeamMemberJoined,// 团队成员加入
    TeamMemberLeft,// 团队成员离开
    TeamInsideFiringArea,// 团队进入射击区域
    TargetDefeat,// 目标被击败
    TargetOverwhelmed,// 目标被压制
    FirstTargetDetected,// 首次发现目标
    TeamWipeout, // 团队全灭
    NoTarget, // 无目标
    LookAtPos, //查看方向点
}
public class TeamMessage
{ 
    public TeamMessageEnum m_MessageType;// 消息类型
    public PawnAISystem m_Member;// 发送消息的AI成员
    public string m_Message;// 消息内容
    public UnitCore m_Target;// 目标单位
    public UnityEngine.Vector3 m_SpotterPos;// 侦察员位置
    public AITeam m_Team;// 发送消息的团队
    public UnityEngine.Vector3 m_FireDirection;// 开火方向
    public UnityEngine.Vector3 m_TargetPos; // 目标位置
}