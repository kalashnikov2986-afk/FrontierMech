using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// ActionChooseNearestSpawner
// 找最近的若干 Spawner 并按 TeamData 生成 AI 小队
// 生成后把小队加入列表并周期性派发长任务
//-----------------------------------
public class ActionChooseNearestSpawner : ActionBase
{
    public int m_NumberSpawner;
    public List<DataAssetTeam> m_TeamDatas;

    private List<AITeam> m_SpawndTeams = new List<AITeam>();

    public int m_SpawnerGroupID;
    public float m_EngageDefendRadius = 150.0f;

    private float m_LastUpdateTime = float.NegativeInfinity;
    private float m_UpdateInterval = 10.0f;

    // 周期性给已生成小队派发长期任务
    public void Update()
    {
        if (m_LastUpdateTime + m_UpdateInterval < Time.time)
        {
            m_LastUpdateTime = Time.time;

            TeamLongTermTaskBase.CreateTeamLongTermTaskParam iTaskCreator =
                TeamLongTermTaskBase.CreateTeamLongTermTaskParam.CreateEngageTask(
                    LevelUnitManager.Instance.GetCurrentControl().transform.position,
                    Vector3.forward,
                    m_EngageDefendRadius
                );
            ITeamLongTermTaskParam iTask =
                TeamLongTermTaskBase.CreateTeamLongTermTaskWithParams(iTaskCreator);

            for (int i = m_SpawndTeams.Count - 1; i >= 0; i--)
            {
                if (m_SpawndTeams[i] == null || m_SpawndTeams[i].IsAllDead())
                {
                    m_SpawndTeams.RemoveAt(i);
                }
                else
                {
                    m_SpawndTeams[i].RequestAssignTeamTask(iTask);
                }
            }
        }
    }

    // 执行：查找最近 Spawner 并用随机 TeamData 生成队伍
    public override void StartExecute(ConditionBase condition)
    {
        Transform trans = null;
        UnitCore player = LevelUnitManager.Instance.GetCurrentControl();

        if (player != null)
        {
            trans = player.transform;
        }
        else
        {
            Debug.LogWarning("Player not found.");
            return;
        }

        List<EntityBase> list = LevelEntityManager.Instance.GetEntitiesByUsageIDNearest(
            (int)GameConstants.EntityGameUsage.TeamSpawner,
            m_SpawnerGroupID,
            trans.position,
            m_NumberSpawner + 2,
            true
        );

        if (trans == null || list == null || list.Count == 0)
        {
            Debug.LogWarning("PlayerTransform or PotentialSpawners is not set or empty.");
            return;
        }

        if (m_TeamDatas == null || m_TeamDatas.Count == 0)
        {
            Debug.LogWarning("TeamDatas is not set or empty.");
            return;
        }

        for (int i = m_NumberSpawner + 1; i > 1; --i)
        {
            TeamSpawner chosenSpawner = (TeamSpawner)list[i];

            if (chosenSpawner != null)
            {
                DataAssetTeam currentTeamData = m_TeamDatas[Random.Range(0, m_TeamDatas.Count)];
                if (currentTeamData != null)
                {
                    chosenSpawner.Spawn(
                        currentTeamData, 
                        null,
                        (aiTeam) =>
                        {
                            m_SpawndTeams.Add(aiTeam);
                            TeamLongTermTaskBase.CreateTeamLongTermTaskParam iTaskCreator =
                                TeamLongTermTaskBase.CreateTeamLongTermTaskParam.CreateEngageTask(
                                    LevelUnitManager.Instance.GetCurrentControl().transform.position,
                                    chosenSpawner.transform.forward,
                                    GameConstants.m_PatrolDefendRadius
                                );
                            ITeamLongTermTaskParam iTask =
                                TeamLongTermTaskBase.CreateTeamLongTermTaskWithParams(iTaskCreator);
                            aiTeam.RequestAssignTeamTask(iTask);
                        }
                    );
                }
            }
        }
    }

    public override bool IsComplete() { return true; }
    public override void UpdateExecute() { }
    public override void EndExecute() { }
}
