using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class DemoUnitGenerater : MonoBehaviour
{
    [SerializeField]
    protected EntityInteractable m_PreviousInteractable;
    [SerializeField]
    protected EntityInteractable m_NextInteractable;
    [SerializeField]
    protected EntityInteractable m_ActiveInteractable;
    [SerializeField]
    protected EntityInteractable m_DistanceInteractable;
    [SerializeField]
    protected EntityInteractable m_DestroyInteractable;
    [SerializeField]
    protected EntityInteractable m_TaskInteractable;
    [SerializeField]
    protected TextMeshPro m_Text;

    [SerializeField]
    protected List<DataAssetTeam> m_TeamDatas;
    [SerializeField]
    protected List<TeamSpawner> m_TeamSpanwers;

    [SerializeField]
    protected List<AITeam> m_SpawnedTeams;

    [SerializeField]
    protected TeamLongTermTaskBase.CreateTeamLongTermTaskParam m_TeamLongTermTaskParam;

    [SerializeField]
    protected Transform m_MoveTo;
    [SerializeField]
    protected bool m_bImmortal = false;
    public enum TaskText
    {
        DefendInPlace,
        EngageInPlace,
        DefendMoveTo,
        EngageMoveTo,
        Patrol,
        Idle,
        AttackTrain,
        AttackPlayer,
        Max,
    }

    protected TaskText m_CurTask;
    protected int m_CurTeamData;
    protected int m_CurTeamSpawner;
    [SerializeField]
    protected TaskText m_DefaultTask = TaskText.DefendInPlace;

    protected void Start()
    {
        m_CurTask = m_DefaultTask;
        if (m_PreviousInteractable)
            m_PreviousInteractable.m_InteractCB += OnPrevious;
        if (m_NextInteractable)
            m_NextInteractable.m_InteractCB += OnNext;
        if (m_ActiveInteractable)
            m_ActiveInteractable.m_InteractCB += OnActive;
        if (m_DistanceInteractable)
            m_DistanceInteractable.m_InteractCB += OnDistance;
        if (m_TaskInteractable)
            m_TaskInteractable.m_InteractCB += OnTask;
        if (m_DestroyInteractable)
            m_DestroyInteractable.m_InteractCB += OnDestroyTeam;

        UpdateText();
    }

    protected void OnDestroy()
    {
        if (m_PreviousInteractable)
            m_PreviousInteractable.m_InteractCB -= OnPrevious;
        if (m_NextInteractable)
            m_NextInteractable.m_InteractCB -= OnNext;
        if (m_ActiveInteractable)
            m_ActiveInteractable.m_InteractCB -= OnActive;
        if (m_DistanceInteractable)
            m_DistanceInteractable.m_InteractCB -= OnDistance;
        if (m_TaskInteractable)
            m_TaskInteractable.m_InteractCB -= OnTask;
        if (m_DestroyInteractable)
            m_DestroyInteractable.m_InteractCB -= OnDestroyTeam;
    }

    protected virtual void OnPrevious(UnitCore uc)
    {
        m_CurTeamData = (m_CurTeamData + m_TeamDatas.Count - 1) % m_TeamDatas.Count;
        UpdateText();
    }
    protected virtual void OnNext(UnitCore uc)
    {
        m_CurTeamData = (m_CurTeamData + 1) % m_TeamDatas.Count;
        UpdateText();
    }

    public void Active(UnitCore uc)
    {
        
        m_CurTeamData = Random.Range(0, m_TeamDatas.Count);
        //m_CurTeamSpawner = Random.Range(0, m_TeamSpanwers.Count);
        OnActive(uc);
        //OnNext();
        OnDistance(uc);
    }
    protected virtual void OnActive(UnitCore uc)
    {
        m_TeamSpanwers[m_CurTeamSpawner].Spawn(m_TeamDatas[m_CurTeamData], null, (aiTeam) =>
        {
            m_SpawnedTeams.Add(aiTeam);
            List<PawnAISystem> pawns = aiTeam.GetAllMembers();
            for (int i = 0; i < pawns.Count; ++i)
            {
                pawns[i].GetUnitCore().GetBasicSystem().SetInmortal(m_bImmortal);
            }

            ITeamLongTermTaskParam iTask = null;
            if (m_CurTask == TaskText.DefendInPlace)
            {
                TeamLongTermTaskBase.CreateTeamLongTermTaskParam iTaskCreator = TeamLongTermTaskBase.CreateTeamLongTermTaskParam.CreateDefendTask(m_TeamSpanwers[m_CurTeamSpawner].transform.position, m_TeamSpanwers[m_CurTeamSpawner].transform.forward, m_TeamLongTermTaskParam.m_DefendRadius);
                iTask = TeamLongTermTaskBase.CreateTeamLongTermTaskWithParams(iTaskCreator);
            }
            if (m_CurTask == TaskText.EngageInPlace)
            {
                TeamLongTermTaskBase.CreateTeamLongTermTaskParam iTaskCreator = TeamLongTermTaskBase.CreateTeamLongTermTaskParam.CreateEngageTask(m_TeamSpanwers[m_CurTeamSpawner].transform.position, m_TeamSpanwers[m_CurTeamSpawner].transform.forward, m_TeamLongTermTaskParam.m_DefendRadius);
                iTask = TeamLongTermTaskBase.CreateTeamLongTermTaskWithParams(iTaskCreator);
            }
            if (m_CurTask == TaskText.DefendMoveTo)
            {
                TeamLongTermTaskBase.CreateTeamLongTermTaskParam iTaskCreator = TeamLongTermTaskBase.CreateTeamLongTermTaskParam.CreateDefendTask(m_MoveTo.position, m_MoveTo.forward, m_TeamLongTermTaskParam.m_DefendRadius);
                iTask = TeamLongTermTaskBase.CreateTeamLongTermTaskWithParams(iTaskCreator);
            }
            if (m_CurTask == TaskText.EngageMoveTo)
            {
                TeamLongTermTaskBase.CreateTeamLongTermTaskParam iTaskCreator = TeamLongTermTaskBase.CreateTeamLongTermTaskParam.CreateEngageTask(m_MoveTo.position, m_MoveTo.forward, m_TeamLongTermTaskParam.m_DefendRadius);
                iTask = TeamLongTermTaskBase.CreateTeamLongTermTaskWithParams(iTaskCreator);
            }
            if (m_CurTask == TaskText.Patrol)
            {
                TeamLongTermTaskBase.CreateTeamLongTermTaskParam iTaskCreator = TeamLongTermTaskBase.CreateTeamLongTermTaskParam.CreatePatrolTask(m_TeamLongTermTaskParam.m_PatrolPath, m_TeamLongTermTaskParam.m_PatrolDefendRadius, m_TeamLongTermTaskParam.m_bDefendOnFire);
                iTask = TeamLongTermTaskBase.CreateTeamLongTermTaskWithParams(iTaskCreator);
            }
            if (m_CurTask == TaskText.Idle)
            {
                TeamLongTermTaskBase.CreateTeamLongTermTaskParam iTaskCreator = TeamLongTermTaskBase.CreateTeamLongTermTaskParam.CreateIdleTask();
                iTask = TeamLongTermTaskBase.CreateTeamLongTermTaskWithParams(iTaskCreator);
            }
            if (m_CurTask == TaskText.AttackTrain)
            {
                UnitCore train = LevelUnitManager.Instance.GetHoverTrain();
                if(train != null)
                {
                    TeamLongTermTaskBase.CreateTeamLongTermTaskParam iTaskCreator = TeamLongTermTaskBase.CreateTeamLongTermTaskParam.CreateEngageTask(train.transform.position, train.transform.forward, m_TeamLongTermTaskParam.m_DefendRadius);
                    iTask = TeamLongTermTaskBase.CreateTeamLongTermTaskWithParams(iTaskCreator);

                }
            }
            if (m_CurTask == TaskText.AttackPlayer)
            {
                UnitCore player = LevelUnitManager.Instance.GetCurrentControl();
                if (player != null)
                {
                    TeamLongTermTaskBase.CreateTeamLongTermTaskParam iTaskCreator = TeamLongTermTaskBase.CreateTeamLongTermTaskParam.CreateEngageTask(player.transform.position, player.transform.forward, m_TeamLongTermTaskParam.m_DefendRadius);
                    iTask = TeamLongTermTaskBase.CreateTeamLongTermTaskWithParams(iTaskCreator);
                }
            }
            aiTeam.ImmeidiateAssignTeamTask(iTask);
        });
    }
    protected virtual void OnDistance(UnitCore uc)
    {
        m_CurTeamSpawner = (m_CurTeamSpawner + 1) % m_TeamSpanwers.Count;
        UpdateText();
    }
    protected virtual void OnTask(UnitCore uc)
    {
        int value = (int)m_CurTask;
        m_CurTask = (TaskText)((value + 1) % (int)TaskText.Max);
        UpdateText();
    }
    protected virtual void OnDestroyTeam(UnitCore uc)
    {
        for(int i = 0; i < m_SpawnedTeams.Count; i++)
        {
            m_SpawnedTeams[i].Dead();
            LevelTeamManager.Instance.RemoveTeam(m_SpawnedTeams[i]);
        }
        m_SpawnedTeams.Clear();
    }

    private void UpdateText()
    {
        m_Text.text = m_TeamDatas[m_CurTeamData].name + " " + m_TeamSpanwers[m_CurTeamSpawner].name + " " + m_CurTask.ToString();
    }
}
