using System;
using System.Collections.Generic;
using UnityEngine;

public class ObjectiveFinisherEliminate : ObjectiveFinisherBase
{
    //private WaveSpawnerBase m_WaveSpawner;
    private AITeam m_Team;
    private void Start()
    {
    }
    private void OnDestroy()
    {
    }
    public override ObjectiveFinisherType GetFinisherType()
    {
        return ObjectiveFinisherType.Eliminate;
    }
    public override void OnFinished(ObjectiveFinisherState state)
    {
        base.OnFinished(state);
    }
    public override ObjectiveFinisherState GetStatus()
    {
        if (m_Team != null && m_Team.IsAllDead())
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
        if(list.Count > 0)
        {
            m_NearestSpawner = (TeamSpawner)list[0];
        }
        */

    }
    public override void OnStarterTriggerEnter()
    {
        ObjectiveData objData = m_ObjectiveRuntime.GetObjectiveData();
        DataAssetTeamGroup teamDataGroup = GlobalStaticDataManager.Instance.m_GlobalTeamGroupDatabase.GetByGuid(objData.m_ObjectiveTargetWaveTeamGroupID);
        if (teamDataGroup != null)
        {
            if (teamDataGroup.m_Teams.Count > 0 && teamDataGroup.m_Teams[0] != null)
            {
                ChunkPointMarker marker = m_ObjectiveRuntime.GetChunkPointMarker();
                if (marker.m_TargetTeamSpawners.Count > 0)
                {
                    DataAssetTeam td = teamDataGroup.m_Teams[0];
                    int sel = LevelMissionManager.Instance.m_Rng.Next(0, marker.m_FinisherTeamSpawners.Count);
                    TeamSpawner spawner = marker.m_FinisherTeamSpawners[sel];
                    spawner.Spawn(td, LevelCombatLevelManager.Instance.m_DropPodNoEffect, (aiTeam) =>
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
                                    dir, GameConstants.m_PatrolDefendRadius);
                            }
                            aiTeam.ImmeidiateAssignTeamTask(TeamLongTermTaskBase.CreateTeamLongTermTaskWithParams(taskCreator));
                        }
                    });
                }
                else
                {
                    DataAssetTeam td = teamDataGroup.m_Teams[0];
                    DynamicSpawner.SpawnTeamDrop(td, LevelCombatLevelManager.Instance.m_WormNestOneForAll, transform.position, transform.forward, (aiTeam) =>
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
                                    dir, GameConstants.m_PatrolDefendRadius);
                            }
                            aiTeam.ImmeidiateAssignTeamTask(TeamLongTermTaskBase.CreateTeamLongTermTaskWithParams(taskCreator));
                        }
                    });
                }
            }
        }
    
    }
}
