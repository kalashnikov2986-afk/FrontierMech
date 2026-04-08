using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// 保护型目标完成器：所有目标死亡才算失败
//-----------------------------------
public class ObjectiveFinisherProtect : ObjectiveFinisherBase
{
    //private WaveSpawnerBase m_WaveSpawner;
    private AITeam m_Team;
    private void Start()
    {
    }
    private void OnDestroy()
    {
    }
    public override void OnFinished(ObjectiveFinisherState state)
    {
        base.OnFinished(state);
    }
    public override ObjectiveFinisherType GetFinisherType()
    {
        return ObjectiveFinisherType.Protect;
    }
    public override ObjectiveFinisherState GetStatus()
    {
        if (m_Team != null && !m_Team.IsAllDead())
        {
            return ObjectiveFinisherState.WaitingSuccess;
        }
        return ObjectiveFinisherState.Running;
    }
    public override void ResetFinisher()
    {
        //LevelCombatLevelManager.Instance.RemoveSpawner(m_WaveSpawner);
        m_Team = null;
    }
    public override void SetObjectiveRuntime(ObjectiveRuntime objectiveRuntime, MapChunk chunkToCreate)
    {
        base.SetObjectiveRuntime(objectiveRuntime, chunkToCreate);
        /*
        m_TeamData = objectiveRuntime.GetObjectiveData().m_SpawnTeam;
        List<EntityBase> list = LevelEntityManager.Instance.GetEntitiesByTypeNearest(
            EntityBase.EntityType.TeamSpawner,
            objectiveRuntime.GetObjectiveData().m_SpawnerGroupID,
            transform.position,
            1,
            true
        );
        if (list.Count > 0)
        {
            m_NearestSpawner = (TeamSpawner)list[0];
        }
        */
    }
    public override void OnStarterTriggerEnter()
    {
        base.OnStarterTriggerEnter();
        /*
        if (m_NearestSpawner != null && m_TeamData != null)
        {
            m_Team = m_NearestSpawner.SpawnWithTeamData(m_TeamData, (aiTeam) =>
            {
                ITeamLongTermTaskParam iTask = null;
                TeamLongTermTaskBase.CreateTeamLongTermTaskParam iTaskCreator = TeamLongTermTaskBase.CreateTeamLongTermTaskParam.CreateDefendTask(m_NearestSpawner.transform.position, m_NearestSpawner.transform.forward, 100.0f);
                iTask = TeamLongTermTaskBase.CreateTeamLongTermTaskWithParams(iTaskCreator);
                aiTeam.ImmeidiateAssignTeamTask(iTask);
            }, false);

            if (m_Team != null)
            {
                foreach (var member in m_Team.m_Members)
                {
                    if (m_Targets == null)
                        m_Targets = new List<UnitCore>();
                    m_Targets.Add(member.GetUnitCore());
                }
            }
        }
        */
        ObjectiveData objData = m_ObjectiveRuntime.GetObjectiveData();
        //WaveSchedule schedule = GlobalStaticDataManager.Instance.GetWaveSchedule(objData.m_WaveScheduleIDForTarget);
        DataAssetTeamGroup teamDataGroup = GlobalStaticDataManager.Instance.m_GlobalTeamGroupDatabase.GetByGuid(objData.m_ObjectiveTargetWaveTeamGroupID);
        if(teamDataGroup != null)
        {
            if(teamDataGroup.m_Teams.Count > 0 && teamDataGroup.m_Teams[0] != null)
            {
                DataAssetTeam td = teamDataGroup.m_Teams[0];
                DynamicSpawner.SpawnTeamDrop(td, LevelCombatLevelManager.Instance.m_DropPodNoEffect, transform.position, transform.forward, (aiTeam) =>
                {
                    m_Team = aiTeam;
                    if (m_Team != null)
                    {
                        TeamLongTermTaskBase.CreateTeamLongTermTaskParam taskCreator = null;
                        Vector3 dir = LevelUnitManager.Instance.GetCurrentControl().transform.position - transform.position;
                        dir.Normalize();
                        //else if (schedule.m_BehaviourType == SpawnPeriods.BehaviourType.MoveDefendPos)
                        {
                            taskCreator = TeamLongTermTaskBase.CreateTeamLongTermTaskParam.CreateEngageTask(
                                transform.position,
                                //LevelUnitManager.Instance.GetPlayerOrVehicle().transform.position,
                                dir, GameConstants.m_PatrolDefendRadius);
                        }
                        aiTeam.ImmeidiateAssignTeamTask(TeamLongTermTaskBase.CreateTeamLongTermTaskWithParams(taskCreator));
                    }
                });
            }
        }
    
    }
}
