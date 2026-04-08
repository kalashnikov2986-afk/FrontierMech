using UnityEngine;
using System.Collections.Generic;
//----------------------------------
//团队短期任务：进攻任务
//----------------------------------
public class TeamShortTermTaskEngage : TeamShortTermTaskBase
{
    public class TeamShortTermTaskEngageParam : ITeamShortTermTaskParam
    {
        public Vector3 m_EngageDefendCenter;// 进攻防守中心位置
        public Vector3 m_EngageDefendDir;// 进攻防守方向

        public TeamShortTermTaskType GetTeamShortTermTaskType()
        {
            return TeamShortTermTaskType.ShortTermEngage;
        }
    }
    public List<PawnAISystem> m_Engagers = new List<PawnAISystem>();
    public List<PawnAISystem> m_Defenders = new List<PawnAISystem>();
    protected TeamShortTermTaskEngageParam m_EngageParam;
    private float m_UpdateDutiesIntervalMax = 1.0f;
    private float m_UpdateDutiesIntervalMin = 0.2f;
    private float m_UpdateDutiesInterval = 0;
    private float m_LastTimeUpdateDuties = float.NegativeInfinity;

    public TeamShortTermTaskEngage(AITeam team) : base(team) { }

    public override TeamShortTermTaskType GetTeamShortTermTaskType()
    {
        return TeamShortTermTaskType.ShortTermEngage;
    }

    public override void StartTeamShortTermTask(ITeamShortTermTaskParam param)
    {
        base.StartTeamShortTermTask(param);
        m_UpdateDutiesInterval = Random.Range(m_UpdateDutiesIntervalMin, m_UpdateDutiesIntervalMax);
        m_EngageParam = (TeamShortTermTaskEngageParam)param;
        UpdateDutyAssignment();
    }

    public override void OnUpdate()
    {
        base.OnUpdate();

        if (Time.time - m_UpdateDutiesInterval > m_LastTimeUpdateDuties)
        {
            UpdateDutyAssignment();
        }
    }

    private void UpdateDutyAssignment()
    {
        m_Engagers.Clear();
        m_Defenders.Clear();

        int necessaryDefenderNumber = Mathf.Min(m_AITeam.m_Members.Count, m_AITeam.GetTeamData().m_MinDefenderNum);
        int restRoleNumber = m_AITeam.m_Members.Count - necessaryDefenderNumber;
        int engagerNumber = Mathf.Min(restRoleNumber, m_AITeam.GetTeamData().m_MinEngagerNum);

        AssignEngagers(engagerNumber);
        AssignRest();

        m_UpdateDutiesInterval = Random.Range(m_UpdateDutiesIntervalMin, m_UpdateDutiesIntervalMax);
        m_LastTimeUpdateDuties = Time.time;
    }

    private void AssignEngagers(int engagerNumber)
    {
        Vector3 teamCenter = m_AITeam.GetTeamAverageCenter();
        List<PawnAISystem> members = m_AITeam.GetAllMembers();

        List<KeyValuePair<PawnAISystem, float>> memberThreats = new List<KeyValuePair<PawnAISystem, float>>();
        foreach (PawnAISystem member in members)
        {
            if(member.GetAIData().AllowEngage())
            {
                UnitCore target = member.GetCurTarget();
                if (target != null)
                {
                    float threat = member.GetBlackboard().GetCurTargetThreat();
                    memberThreats.Add(new KeyValuePair<PawnAISystem, float>(member, threat));
                }
                else
                {
                    memberThreats.Add(new KeyValuePair<PawnAISystem, float>(member, 0));
                }
            }
        }
        memberThreats.Sort((a, b) => b.Value.CompareTo(a.Value));

        for (int i = 0; i < engagerNumber && i < memberThreats.Count; i++)
        {
            PawnAISystem engager = memberThreats[i].Key;

            if (engager.GetCurPawnTask() == null || engager.GetCurPawnTask().GetPawnTaskType() != PawnTaskType.Engage)
            {
                AIRoleEngage.PawnTaskEngage pawnTask = new AIRoleEngage.PawnTaskEngage();
                engager.SetNextRoleTask(pawnTask);
            }
            m_Engagers.Add(engager);
        }
    }

    private void AssignRest()
    {
        List<PawnAISystem> unassignedMembers = m_AITeam.m_Members.FindAll(m => !m_Engagers.Contains(m));
        if (unassignedMembers.Count == 0)
            return;

        Vector3 defendCenter = m_EngageParam != null ? m_EngageParam.m_EngageDefendCenter : m_AITeam.GetTeamAverageCenter();
        Vector3 defendDir = m_EngageParam != null ? m_EngageParam.m_EngageDefendDir : m_AITeam.GetTeamAverageDir();

        List<Vector3> outPoses;
        List<Vector3> outDirs;
        LevelTeamManager.GetMemberFormationForTeam(
            m_AITeam,
            defendCenter,
            defendDir,
            null,
            null,
            out outPoses,
            out outDirs,
            GameConstants.m_DefaultFormationDistance);

        int count = Mathf.Min(unassignedMembers.Count, outPoses.Count);

        for (int i = 0; i < count; i++)
        {
            PawnAISystem member = unassignedMembers[i];

            if (member.GetAIData().AllowDefend())
            {
                AIRoleDefend.PawnTaskDefend pawnTask = new AIRoleDefend.PawnTaskDefend();

                pawnTask.m_TeamDefendCenter = defendCenter;
                pawnTask.m_TeamDefendDir = outDirs[i];                 // 或者 defendDir，二选一但要一致
                pawnTask.m_TeamDefendRadius = GameConstants.m_EngageDefendRadius;
                pawnTask.m_PawnPosition = outPoses[i];                 // ★关键：别再漏

                if (member.GetCurPawnTask() == null || member.GetCurPawnTask().GetPawnTaskType() != PawnTaskType.Defend)
                    member.SetNextRoleTask(pawnTask);
                else
                    member.GetAIRole().UpdateParameters(pawnTask);

                m_Defenders.Add(member);
            }
            else if (member.GetAIData().AllowEngage())
            {
                if (member.GetCurPawnTask() == null || member.GetCurPawnTask().GetPawnTaskType() != PawnTaskType.Engage)
                {
                    AIRoleEngage.PawnTaskEngage pawnTask = new AIRoleEngage.PawnTaskEngage();
                    member.SetNextRoleTask(pawnTask);
                }
                m_Engagers.Add(member);
            }
        }
    }

    public override void OnTeamShortTermMessage(TeamMessage message)
    {
        base.OnTeamShortTermMessage(message);

        if (message.m_MessageType == TeamMessageEnum.TeamMemberLeft)
        {
            UpdateDutyAssignment();
        }
    }

    public override void ReassignToMember(PawnAISystem member)
    {
        AIRoleDefend.PawnTaskDefend pawnTask = new AIRoleDefend.PawnTaskDefend();

        pawnTask.m_TeamDefendCenter = m_AITeam.GetTeamAverageCenter();
        pawnTask.m_TeamDefendDir = m_AITeam.GetTeamAverageDir();
        pawnTask.m_TeamDefendRadius = GameConstants.m_EngageDefendRadius;
        pawnTask.m_PawnPosition = m_AITeam.GetTeamAverageCenter();
        member.SetNextRoleTask(pawnTask);
        m_Defenders.Add(member);
    }
}
