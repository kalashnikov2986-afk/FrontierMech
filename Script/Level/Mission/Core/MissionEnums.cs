using System;

//-----------------------------------
//任务总体阶段（用于主任务流程与突变衔接）
//-----------------------------------
public enum MissionPhase
{
    NotStarted,
    Running,
    Mutating,
    Completed,
    Failed,
    Aborted
}
//-----------------------------------
//任务完成等级
//-----------------------------------
public enum MissionStarRank
{
    None = 0,   // 未完成 / 失败
    OneStar = 1,   //
    TwoStar = 2,   //
    ThreeStar = 3, //
    S = 4    // S 等级（超越三星）
}
[System.Flags]
public enum ObjectiveMainSide
{
    None = 0,               // 无
    Main = 1 << 0,          // 主目标
    Side = 1 << 1,          // 辅助目标
    Progress = 1 << 2,   // 进程目标
}
//-----------------------------------
// 目标类型枚举 (支持 Bitmask)
//-----------------------------------
[System.Flags]
public enum ObjectiveType
{
    None            = 0,        // 无
    Reach           = 1 << 0,
    Eliminate       = 1 << 1, 
    Activate        = 1 << 2,   
    Search          = 1 << 3,  
    Protect         = 1 << 4,  
    Collect         = 1 << 5,
    Survive         = 1 << 6,   //存活
    DestroyItem     = 1 << 7,   //摧毁
    ProtectItem     = 1 << 8,   //保护
    TrainArrival    = 1 << 9,   //列车到达
    ResumeTrain      = 1 << 10,  //暂停列车
}
/*
//-----------------------------------
//任务失败条件
//-----------------------------------
[Serializable]
public class FailCondition
{
    public bool m_FailOnTrainDestroyed;  // 列车被摧毁
    public bool m_FailOnEscortDestroyed; // 护送单位死亡
    public bool m_FailOnTimerExpired;    // 限时结束
    public int m_MaxTargetDeaths;       // 平民最大死亡数
}
*/