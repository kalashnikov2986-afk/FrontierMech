using UnityEngine;
public enum TeamShortTermTaskExitReason
{
    Complete,
    AssignNewAbort,
    ClearAbort,
}
public enum SubTeamTaskState
{
    Sleep,
    Running,
    Abort,
}
public abstract class TeamShortTermTaskBase
{
    protected AITeam m_AITeam;
    protected ITeamShortTermTaskParam m_Params;

    public TeamShortTermTaskBase(AITeam team)
    {
        m_AITeam = team;
    }
    public virtual void StartTeamShortTermTask(ITeamShortTermTaskParam prarm)
    {
        m_Params = prarm;
    }

    public virtual void OnUpdate() { }

    public virtual void OnExit(TeamShortTermTaskExitReason reason) 
    {

    }

    public abstract TeamShortTermTaskType GetTeamShortTermTaskType();
    public virtual void OnTeamShortTermMessage(TeamMessage message)
    {
        for(int i = 0; i < m_AITeam.m_Members.Count; i++)
        {
            AIRoleBase aiRole = m_AITeam.m_Members[i].GetAIRole();
            if(aiRole != null)
            {
                aiRole.OnAIRoleTeamMessage(message);
            }
        }
    }

    public abstract void ReassignToMember(PawnAISystem member);
}