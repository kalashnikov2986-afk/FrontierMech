using System;
using System.Collections.Generic;
using UnityEngine;

public abstract class ObjectiveFinisherBase : MonoBehaviour, ITriggerListener
{
    public enum ObjectiveFinisherType
    {
        None = 0,        // нч
        Reach = 1 << 0,
        Eliminate = 1 << 1,
        Activate = 1 << 2,
        Search = 1 << 3,
        Protect = 1 << 4,
        Collect = 1 << 5,
        Survive = 1 << 6,
        Timered = 1 << 7,
        DestroyItem = 1 << 8,
        ProtectItem = 1 << 9,
        TrainArrival = 1 << 10,
        ResumeTrain = 1 << 11,
    }
    public enum ObjectiveFinisherState
    {
        Running,
        WaitingSuccess,
        Failed
    }

    public GameObject m_MechTriggerArea;
    private bool m_bAreaEnter = false;
    protected ObjectiveRuntime m_ObjectiveRuntime;
    protected MapChunk m_ChunkToCreate;
    protected WaveScheduleRuntime m_WaveScheduleRuntime;
    protected EntityIndicator m_Waypoint;
    public abstract ObjectiveFinisherType GetFinisherType();
    public abstract ObjectiveFinisherState GetStatus();
    public abstract void ResetFinisher();
    public virtual void OnFinished(ObjectiveFinisherState state)
    {
        if (m_WaveScheduleRuntime != null && !m_WaveScheduleRuntime.IsFinished())
        {
            m_WaveScheduleRuntime.StopSpawn();
        }
    }
    public virtual void SetObjectiveRuntime(ObjectiveRuntime objectiveRuntime, MapChunk chunkToCreate)
    {
        m_ObjectiveRuntime = objectiveRuntime;
        m_ChunkToCreate = chunkToCreate;
    }
    public virtual void OnStarterTriggerEnter() 
    {
        if(m_MechTriggerArea)
        {
            m_MechTriggerArea.SetActive(true);
        }
    }
    public virtual void OnMainStart()
    {

    }

    protected virtual void Awake()
    {
        if (m_MechTriggerArea)
        {
            m_MechTriggerArea.SetActive(false);
        }
    }

    public virtual void OnAreaEnter(Collider other, Collider selfTrigger)
    {
        if (m_bAreaEnter)
            return;
        InteractorTrigger interactor = other.GetComponent<InteractorTrigger>();
        if (interactor)
        {
            if (interactor.GetUnitCore() == LevelUnitManager.Instance.GetWanderMech())
            {
                OnMechEnterArea();
                m_bAreaEnter = true;
            }
        }
    }

    protected virtual void OnMechEnterArea()
    {
        SpawnMechTriggerEnemy();
    }

    public virtual void OnAreaExit(Collider other, Collider selfTrigger)
    {

    }

    protected void SpawnMechTriggerEnemy()
    {
        if (!GameConstants.Instance.m_bFinisherToggle)
            return;
        ObjectiveData objData = m_ObjectiveRuntime.GetObjectiveData();
        DataAssetWaveSchedule scheduleData = GlobalStaticDataManager.Instance.m_GlobalWaveScheduleDatabase.GetByGuid(objData.m_MechTriggerWaveScheduleID);
        DataAssetTeamGroup teamDataGroup = GlobalStaticDataManager.Instance.m_GlobalTeamGroupDatabase.GetByGuid(objData.m_MechTriggerWaveTeamGroupID);
        if (teamDataGroup != null)
        {
            WaveScheduleRuntime spawn = new WaveScheduleRuntime();
            m_WaveScheduleRuntime = spawn;
            if (teamDataGroup.m_Teams.Count > 0 && teamDataGroup.m_Teams[0] != null)
            {
                ChunkPointMarker marker = m_ObjectiveRuntime.GetChunkPointMarker();
                if (marker.m_FinisherTeamSpawners.Count > 0)
                {
                    spawn.StartSpawn(scheduleData, marker.m_FinisherTeamSpawners);
                    LevelSpawnManager.Instance.AddWaveScheduleRuntime(spawn);
                }
                /*
                TeamData td = teamDataGroup.m_Teams[0];
                ChunkPointMarker marker = m_ObjectiveRuntime.GetChunkPointMarker();
                if(marker.m_FinisherTeamSpawners.Count > 0)
                {
                    int sel = LevelMissionManager.Instance.m_Rng.Next(0, marker.m_FinisherTeamSpawners.Count);
                    TeamSpawner spawner = marker.m_FinisherTeamSpawners[sel];
                    spawner.Spawn(td, LevelCombatLevelManager.Instance.m_DropPodNoEffect, (aiTeam) =>
                    {
                        if (aiTeam != null)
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
                */
            }
        }
    }

    public void SetupWaypoint(EntityIndicator waypoint)
    {
        DestroyWaypoint();
        m_Waypoint = waypoint;
        if (m_Waypoint != null)
        {
            m_Waypoint.gameObject.SetActive(false);
        }
    }

    public void ShowWaypoint()
    {
        if (m_Waypoint != null)
        {
            m_Waypoint.gameObject.SetActive(true);
        }
    }

    public void HideWaypoint()
    {
        if (m_Waypoint != null)
        {
            m_Waypoint.gameObject.SetActive(false);
        }
    }

    public void DestroyWaypoint()
    {
        if (m_Waypoint != null)
        {
            GameObject.Destroy(m_Waypoint.gameObject);
            m_Waypoint = null;
        }
    }
    public virtual bool ShouldShowWaypoint()
    {
        return true;
    }
}
