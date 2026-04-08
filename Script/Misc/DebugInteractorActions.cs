using FluffyUnderware.Curvy;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DebugInteractorActions : MonoBehaviour
{
    public GameObject m_ObjectSlot;
    public string m_SupplyID;
    public GameObject m_SupplyPrefab;
    public GameObject m_SupplyDropPrefab;
    public DataAssetTeam m_TeamData;
    public GameObject m_DropPod;
    public CurvySpline m_Spline1;
    public CurvySpline m_Spline2;
    public string m_String;
    public EntityBase m_EntityBase;
    public TeamSpawner m_TeamSpawner;
    public bool m_bInmortal = false;
    /*
    public void OnEnterTacticPhase()
    {
        LevelCombatLevelManager.Instance.m_LevelCombatPhaseSwitcher.RequestTacticalPhase(0, new Vector2(50, 50), 0.2f, 0.2f);
    }
    */
    public void OnEnterWin()
    {
        LevelCombatLevelManager.Instance.m_LevelCombatPhaseSwitcher.RequestFinishPhase(true, 0.5f, 0.5f);
    }
    public void OnEnterFail()
    {
        LevelCombatLevelManager.Instance.m_LevelCombatPhaseSwitcher.RequestFinishPhase(false, 0.5f, 0.5f);
    }
    public void SendGlobalEvent()
    {
        BarrierEvent evt = new BarrierEvent();
        LevelEventManager.Instance.SendAll(CustomEventData.EventType.BarrierEvent, evt);
    }
    public void OnEnterTower()
    {
        TacticalSlot slot = m_ObjectSlot.GetComponent<TacticalSlot>();
        if(slot != null)
        {
            UnitCore uc = slot.GetUnitCore();
            if (uc)
            {
                VehicleSystem vehicle = uc.GetVehicleSystem();
                if (vehicle != null)
                {
                    UnitCore player = LevelUnitManager.Instance.GetCurrentControl();
                    PilotSystem pilot = player.GetPilotSystem();
                    if (pilot != null)
                    {
                        pilot.TryExit();
                        player.GetPilotSystem().TryEnter(uc);
                    }

                }
            }
        }
    }
    public void OnRechargeUltimate(UnitCore uc)
    {
        if (uc != null)
        {
            SkillSystem sys = uc.GetSkillSystem();
            if(sys != null)
            {
                sys.AddUltimateCooldown(9999.0f);
            }
        }
    }
    public void OnSupply()
    {
        Vector3 pt = m_ObjectSlot.transform.position;
        LevelCombatLevelManager.Instance.m_LevelCombatSpawn.SpawnSupplyDrop(m_SupplyID, m_SupplyDropPrefab, pt, (supply) => { });

    }
    public void OnMeleeTest()
    {
        TeamSpawner ts = m_ObjectSlot.GetComponent<TeamSpawner>();
        ts.Spawn(m_TeamData, m_DropPod, (aiTeam) =>
        {
            TeamLongTermTaskBase.CreateTeamLongTermTaskParam task = null;
            if (aiTeam != null)
            {
                task = TeamLongTermTaskBase.CreateTeamLongTermTaskParam.CreateIdleTask();
                if (task != null)
                    aiTeam.ImmeidiateAssignTeamTask(TeamLongTermTaskBase.CreateTeamLongTermTaskWithParams(task));
            }
            List<PawnAISystem> members = aiTeam.GetAllMembers();
            for(int i = 0; i < members.Count; ++i)
            {
                members[i].GetUnitCore().GetBasicSystem().SetInmortal(true);

            }
        });
    }
    public void OnSpawn(UnitCore uc)
    {
        TeamSpawner ts = m_ObjectSlot.GetComponent<TeamSpawner>();
        ts.Spawn(m_TeamData, m_DropPod, (aiTeam) =>
        {
            TeamLongTermTaskBase.CreateTeamLongTermTaskParam task = null;
            if (aiTeam != null)
            {
                UnitCore player = LevelUnitManager.Instance.GetCurrentControl();
                task = TeamLongTermTaskBase.CreateTeamLongTermTaskParam.CreateEngageTask(
                    player.transform.position, ts.transform.forward, 50.0f);
                if (task != null)
                    aiTeam.ImmeidiateAssignTeamTask(TeamLongTermTaskBase.CreateTeamLongTermTaskWithParams(task));
            }
        });
    }
    private IEnumerator HandleSplineSequence(SplineMovementSystem splineMove, CurvySpline firstSpline, CurvySpline secondSpline, float delaySeconds)
    {
        splineMove.StartSplineMovement(firstSpline, 0, splineMove.GetUnitCore().GetBasicSystem().GetMoveSpeed());
        yield return new WaitUntil(() => !splineMove.IsMoving);
        yield return new WaitForSeconds(delaySeconds);

        splineMove.StartSplineMovement(secondSpline, 0, splineMove.GetUnitCore().GetBasicSystem().GetMoveSpeed());
        yield return new WaitUntil(() => !splineMove.IsMoving);
    }
    public void SpawnTeamFollowMe()
    {
        UnitCore uc = m_EntityBase.GetInteractor();
        m_TeamSpawner.Spawn(m_TeamData, null, (aiTeam) =>
        {
            List<PawnAISystem> pawns = aiTeam.GetAllMembers();
            for (int i = 0; i < pawns.Count; ++i)
            {
                pawns[i].GetUnitCore().GetBasicSystem().SetInmortal(m_bInmortal);
            }

            ITeamLongTermTaskParam iTask = null;
            UnitCore player = LevelUnitManager.Instance.GetCurrentControl();
            if (player != null)
            {
                TeamLongTermTaskBase.CreateTeamLongTermTaskParam iTaskCreator = TeamLongTermTaskBase.CreateTeamLongTermTaskParam.CreateFollowTask(player.transform, new Vector2(3.0f, 3.0f));
                iTask = TeamLongTermTaskBase.CreateTeamLongTermTaskWithParams(iTaskCreator);
            }
            aiTeam.ImmeidiateAssignTeamTask(iTask);
        });
    }
    public void OnActiveObject()
    {
        if(m_ObjectSlot)
        {
            m_ObjectSlot.SetActive(true);
        }
    }
    public void OnDropship()
    {
        TeamSpawner ts = m_ObjectSlot.GetComponent<TeamSpawner>();
        ts.Spawn(m_TeamData, null, (aiTeam) =>
        {
            TeamLongTermTaskBase.CreateTeamLongTermTaskParam task = null;
            if (aiTeam != null)
            {
                task = TeamLongTermTaskBase.CreateTeamLongTermTaskParam.CreateDefendTask(
                        ts.transform.position, ts.transform.forward, 300.0f);
                if (task != null)
                    aiTeam.ImmeidiateAssignTeamTask(TeamLongTermTaskBase.CreateTeamLongTermTaskWithParams(task));

                aiTeam.GetAllMembers().ForEach(member =>
                {
                    UnitPawn unitPawn = member.GetUnitCore().GetComponent<UnitPawn>();
                    SplineMovementSystem splineMove = unitPawn.GetSplineMovementSystem();
                    StartCoroutine(HandleSplineSequence(splineMove, m_Spline1, m_Spline2, 5.0f));
                });
            }
        });
    }
    public void ExitVehicle()
    {
        LevelUnitManager.Instance.GetPlayerPilot().GetPilotSystem().TryExit();
    }

    public void OnLoadSubScene()
    {
        /*
        string sceneChunkKey = "Assets/Scenes/Dev/ChunkScenes/Chunk_Dev_I_01/Chunk_Dev_I_01.unity";
        Vector3 offset = new Vector3(0, 0, 0);
        GameMain.Instance.StartCoroutine(LevelChunkManager.Instance.CreateChunkByKey(sceneChunkKey, offset, (sceneChunk) =>
        {
            Vector3 pos = LevelUnitManager.Instance.GetCurrentControl().GetPosition();
            LevelUnitManager.Instance.GetCurrentControl().GetPlayerControlMovementSystem().SetPosition(pos + offset + new Vector3(0, 50.0f, 0));

            Debug.Log("Load SubScene Complete: " + sceneChunkKey);
        }));
        */
        /*
        offset = new Vector3(0, 0, 0);
        GameMain.Instance.StartCoroutine(LevelChunkSceneManager.Instance.CreateSceneChunkByKey(sceneChunkKey, offset, (sceneChunk) =>
        {
            //Vector3 pos = LevelUnitManager.Instance.GetCurrentControl().GetPosition();
            //LevelUnitManager.Instance.GetCurrentControl().GetPlayerControlMovementSystem().SetPosition(pos + offset + new Vector3(0, 50.0f, 0));
            Debug.Log("Load SubScene Complete: " + sceneChunkKey);
        }));
        */
    }

    public void StartMission()
    {
        Debug.Log("StartMission");
        LevelMissionManager.Instance.CompleteMainObjective();
    }
    public void MechDown()
    {
        Debug.Log("MechDown");
        LevelUnitManager.Instance.GetWanderMech().GetBasicSystem().Dead(true, false);
    }
    public void TrainDown()
    {
        Debug.Log("TrainDown");
        LevelUnitManager.Instance.GetHoverTrain().GetBasicSystem().Dead(true, false);
    }
    public void MissionFail()
    {
        Debug.Log("MissionFail");
        LevelMissionManager.Instance.FailMainObjective();
    }
}
