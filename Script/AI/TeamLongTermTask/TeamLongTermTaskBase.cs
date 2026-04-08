using System;
using System.Collections.Generic;
using UnityEngine;

public abstract class TeamLongTermTaskBase
{
    protected AITeam m_Team;
    protected ITeamLongTermTaskParam m_TaskParams;

    public abstract TeamLongTermTaskType GetTeamLongTermTaskType();
    public TeamLongTermTaskBase(AITeam team)
    {
        m_Team = team;
    }

    public virtual void StartTeamLongTermTask(ITeamLongTermTaskParam param)
    {
        m_Team.ClearTeamShortTermTask();
        m_TaskParams = param;
    }
    public virtual void OnUpdateTeamLongTermTask()
    {

    }
    public virtual void OnExitTeamLongTermTask()
    {

    }

    public virtual void OnTeamLongTermTaskMessage(TeamMessage message)
    {

    }
    [Serializable]
    public class CreateTeamLongTermTaskParam
    {
        [Header("LongTermTaskType")]
        public TeamLongTermTaskType m_TeamTaskType = TeamLongTermTaskType.LongTermIdle;
        //Defend parameters
        [Header("Defend")]
        [HideInInspector]
        public Vector3 m_DefendCenter;
        public float m_DefendRadius;
        [HideInInspector]
        public Vector3 m_DefendDir;

        [Header("Engage")]
        [HideInInspector]
        public Vector3 m_EngageDefendCenter;
        [HideInInspector]
        public Vector3 m_EngageDefendDir;

        [Header("Patrol")]
        public LightWeightPath m_PatrolPath;
        public float m_PatrolDefendRadius = 150.0f;
        public bool m_bDefendOnFire = true; // 是否在巡逻时防守
        
        //Follow
        [Header("Follow")]
        [HideInInspector]
        public AITeam m_FollowTarget;
        [HideInInspector]
        public Transform m_FollowTargetTransform;
        public Vector2 m_FollowOffset;

        public static CreateTeamLongTermTaskParam CreateDefendTask(Vector3 defendCenter, Vector3 defendDir, float defendRadius)
        {
            CreateTeamLongTermTaskParam ret = new CreateTeamLongTermTaskParam();
            ret.m_TeamTaskType = TeamLongTermTaskType.LongTermDefend;
            ret.m_DefendCenter = defendCenter;
            ret.m_DefendDir = defendDir;
            ret.m_DefendRadius = defendRadius;
            return ret;
            
        }
        public static CreateTeamLongTermTaskParam CreateEngageTask(Vector3 defendCenter, Vector3 defendDir, float defendRadius)
        {
            CreateTeamLongTermTaskParam ret = new CreateTeamLongTermTaskParam();
            ret.m_TeamTaskType = TeamLongTermTaskType.LongTermEngage;
            ret.m_EngageDefendCenter = defendCenter;
            ret.m_EngageDefendDir = defendDir;
            ret.m_DefendRadius = defendRadius;
            return ret;
        }
        public static CreateTeamLongTermTaskParam CreatePatrolTask(LightWeightPath patrolPath, float patrolDefendRadius = 150.0f, bool defendOnFire = true)
        {
            CreateTeamLongTermTaskParam ret = new CreateTeamLongTermTaskParam();
            ret.m_TeamTaskType = TeamLongTermTaskType.LongTermPatrol;
            ret.m_PatrolPath = patrolPath;
            ret.m_PatrolDefendRadius = patrolDefendRadius;
            ret.m_bDefendOnFire = defendOnFire;
            return ret;
        }
        public static CreateTeamLongTermTaskParam CreateFollowTask(AITeam followTarget, Vector2 followOffset)
        {
            CreateTeamLongTermTaskParam ret = new CreateTeamLongTermTaskParam();
            ret.m_TeamTaskType = TeamLongTermTaskType.LongTermFollow;
            ret.m_FollowTarget = followTarget;
            ret.m_FollowOffset = followOffset;
            return ret;
        }
        public static CreateTeamLongTermTaskParam CreateFollowTask(Transform followTarget, Vector2 followOffset)
        {
            CreateTeamLongTermTaskParam ret = new CreateTeamLongTermTaskParam();
            ret.m_TeamTaskType = TeamLongTermTaskType.LongTermFollow;
            ret.m_FollowTargetTransform = followTarget;
            ret.m_FollowOffset = followOffset;
            return ret;
        }
        public static CreateTeamLongTermTaskParam CreateIdleTask()
        {
            CreateTeamLongTermTaskParam ret = new CreateTeamLongTermTaskParam();
            ret.m_TeamTaskType = TeamLongTermTaskType.LongTermIdle;
            return ret;
        }
    }


    public static ITeamLongTermTaskParam CreateTeamLongTermTaskWithParams(CreateTeamLongTermTaskParam paramSt)
    {
        ITeamLongTermTaskParam ret = null;
        if (paramSt.m_TeamTaskType == TeamLongTermTaskType.LongTermDefend)
        {
            TeamLongTermTaskDefend.TeamLongTermTaskDefendParam param = new TeamLongTermTaskDefend.TeamLongTermTaskDefendParam();
            param.m_DefendCenter = paramSt.m_DefendCenter;
            param.m_DefendRadius = paramSt.m_DefendRadius;
            param.m_DefendDir = paramSt.m_DefendDir;

            //param.m_FixedDefendPts = paramSt.m_FixedDefendPts;
            //param.m_FixedDefendDirs = paramSt.m_FixedDefendDirs;
            ret = param;
        }
        else if (paramSt.m_TeamTaskType == TeamLongTermTaskType.LongTermEngage)
        {
            TeamLongTermTaskEngage.TeamLongTermTaskEngageParam param = new TeamLongTermTaskEngage.TeamLongTermTaskEngageParam();
            param.m_EngageDefendCenter = paramSt.m_EngageDefendCenter;
            param.m_EngageDefendDir = paramSt.m_EngageDefendDir;
            param.m_DefendRadius = paramSt.m_DefendRadius;
            //param.m_FixedEngageDefendPts = paramSt.m_FixedEngageDefendPts;
            //param.m_FixedEngageDefendDirs = paramSt.m_FixedEngageDefendDirs;
            ret = param;
        }
        else if (paramSt.m_TeamTaskType == TeamLongTermTaskType.LongTermPatrol)
        {
            TeamLongTermTaskPatrol.TeamLongTermTaskPatrolParam param = new TeamLongTermTaskPatrol.TeamLongTermTaskPatrolParam();
            param.m_PatrolPath = paramSt.m_PatrolPath;
            param.m_PatrolDefendRadius = paramSt.m_PatrolDefendRadius;
            param.m_bDefendOnFire = paramSt.m_bDefendOnFire;
            ret = param;
        }
        else if (paramSt.m_TeamTaskType == TeamLongTermTaskType.LongTermFollow)
        {
            TeamLongTermTaskFollow.TeamLongTermTaskFollowParam param = new TeamLongTermTaskFollow.TeamLongTermTaskFollowParam();
            param.m_FollowTarget = paramSt.m_FollowTarget;
            param.m_FollowOffset = paramSt.m_FollowOffset;
            param.m_FollowTargetTransform = paramSt.m_FollowTargetTransform;
            ret = param;
        }
        else if (paramSt.m_TeamTaskType == TeamLongTermTaskType.LongTermIdle)
        {
            TeamLongTermTaskIdle.TeamLongTermTaskIdleParam param = new TeamLongTermTaskIdle.TeamLongTermTaskIdleParam();
            ret = param;
        }
        return ret;
    }
}
