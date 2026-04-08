using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public abstract class ObjectiveStarterBase : MonoBehaviour
{
    public enum ObjectiveStarterType
    {
        None = -1,
        AlwaysPass,            // 无阻挡器
        EventPass,              // 事件阻挡器
    }

    protected bool m_HasTriggered = false;
    protected ObjectiveRuntime m_ObjectiveRuntime;

    public List<InteractorTrigger> m_Interactors = new List<InteractorTrigger>();
    protected WaveScheduleRuntime m_WaveScheduleRuntime;
    public TextMeshPro m_Text;
    protected EntityIndicator m_Waypoint;
    virtual protected void OnTriggerEnter(Collider other)
    {
        InteractorTrigger interactor = other.GetComponent<InteractorTrigger>();
        if (interactor)
        {
            if (interactor.GetUnitCore() == LevelUnitManager.Instance.GetHoverTrain()) // 确保列车物体使用了 "Train" 标签
            {
                if(!m_Interactors.Contains(interactor))
                {
                    m_Interactors.Add(interactor);
                }
            }
        }
    }
    virtual protected void OnTriggerExit(Collider other)
    {
        InteractorTrigger interactor = other.GetComponent<InteractorTrigger>();
        if (interactor)
        {
            if (interactor.GetUnitCore() == LevelUnitManager.Instance.GetHoverTrain()) // 确保列车物体使用了 "Train" 标签
            {
                if (m_Interactors.Contains(interactor))
                {
                    m_Interactors.Remove(interactor);
                }
            }
        }
    }

    protected virtual void Update()
    {
        if (m_HasTriggered)
            return;

        for (int i = 0; i < m_Interactors.Count; i++)
        {
            if (m_Interactors[i] == null)
                continue;

            if (m_ObjectiveRuntime == null)
                continue;

            ChunkPointKind kind = m_ObjectiveRuntime.GetObjectiveKind();

            // Progress：已经在 chunk load 时 start 了
            // 这里进 starter 只负责 trigger 对话
            if (kind == ChunkPointKind.ProgressObjective)
            {
                if (!m_ObjectiveRuntime.HasTriggerEntered()
                    && m_ObjectiveRuntime.GetStatus() == ObjectiveRuntime.ObjectiveState.Running)
                {
                    Debug.Log($"[阻挡器] {GetObjectiveStarterType().ToString()} 触发 Progress Trigger");
                    LevelUnitManager.Instance.GetHoverTrain().GetHoverTrainSubSystem().SetCurrentBlocker(this);
                    LevelMissionManager.Instance.GetCurMissionRuntime().ProgressObjectiveStarterTriggerEnter(m_ObjectiveRuntime);
                    m_HasTriggered = true;
                }

                return;
            }

            // Side：仍然是进 starter 才真正 start
            if (kind == ChunkPointKind.SideObjective
                && m_ObjectiveRuntime.GetStatus() == ObjectiveRuntime.ObjectiveState.NotStarted)
            {
                Debug.Log($"[阻挡器] {GetObjectiveStarterType().ToString()} 触发列车停止");
                LevelUnitManager.Instance.GetHoverTrain().GetHoverTrainSubSystem().SetCurrentBlocker(this);
                LevelMissionManager.Instance.GetCurMissionRuntime().ProgSideObjectiveStarterTriggerEnter(m_ObjectiveRuntime);
                m_HasTriggered = true;
                return;
            }

            // Main：保持原逻辑
            if (kind == ChunkPointKind.MainObjective
                && m_ObjectiveRuntime.GetStatus() == ObjectiveRuntime.ObjectiveState.Running)
            {
                LevelUnitManager.Instance.GetHoverTrain().GetHoverTrainSubSystem().SetCurrentBlocker(this);
                LevelMissionManager.Instance.GetCurMissionRuntime().MainObjectiveStarterTriggerEnter(m_ObjectiveRuntime);
                m_HasTriggered = true;
                return;
            }
        }
    }

    public abstract bool IsPassable();
    public abstract ObjectiveStarterType GetObjectiveStarterType();

    public virtual void Complete()
    {
        if(m_WaveScheduleRuntime != null)
        {
            if(m_WaveScheduleRuntime.GetStatus() != WaveScheduleRuntime.SpawnState.Finish)
            {
                m_WaveScheduleRuntime.StopSpawn();
            }
        }
    }

    public virtual void ResetStarter()
    {
        m_HasTriggered = false;
    }

    public void SetObjectiveRuntime(ObjectiveRuntime objectiveRuntime, MapChunk chunkToCreate)
    {
        m_ObjectiveRuntime = objectiveRuntime;
    }

    public virtual void OnStarterTriggerEnter()
    {
        if (!GameConstants.Instance.m_bStarterToggle)
            return;
        DataAssetWaveSchedule scheduleData = GlobalStaticDataManager.Instance.m_GlobalWaveScheduleDatabase.GetByGuid(m_ObjectiveRuntime.GetObjectiveData().m_StarterTriggerWaveScheduleID);
        DataAssetTeamGroup teamDataGroup = GlobalStaticDataManager.Instance.m_GlobalTeamGroupDatabase.GetByGuid(m_ObjectiveRuntime.GetObjectiveData().m_StarterTriggerWaveTeamGroupID);
        if (teamDataGroup != null)
        {
            WaveScheduleRuntime spawn = new WaveScheduleRuntime();
            m_WaveScheduleRuntime = spawn;
            if (teamDataGroup.m_Teams.Count > 0 && teamDataGroup.m_Teams[0] != null)
            {
                ChunkPointMarker marker = m_ObjectiveRuntime.GetChunkPointMarker();
                if (marker.m_StarterTeamSpawners.Count > 0)
                {
                    spawn.StartSpawn(scheduleData, marker.m_StarterTeamSpawners);
                    LevelSpawnManager.Instance.AddWaveScheduleRuntime(spawn);
                }
            }
        }
    }

    public abstract void OnFinished(ObjectiveFinisherBase.ObjectiveFinisherState st);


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

}
