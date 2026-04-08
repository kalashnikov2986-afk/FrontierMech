using System.Collections.Generic;
using UnityEngine;

public class BuffRuntimeSpawnTeam : BuffRuntimeBase
{
    private BuffSpawnTeamEffectData m_EffectData;
    private AITeam m_Team;

    public BuffRuntimeSpawnTeam(UnitCore dealer, UnitCore target, DataAssetBuff buffData)
        : base(dealer, target, buffData)
    {
        m_EffectData = m_BuffData.m_Effect as BuffSpawnTeamEffectData;
    }

    public override void StartBuff()
    {
        base.StartBuff();
        DataAssetTeamGroup teamDataGroup = GlobalStaticDataManager.Instance.m_GlobalTeamGroupDatabase.GetByGuid(m_EffectData.m_TeamGroupID);
        if (teamDataGroup != null)
        {
            if (teamDataGroup.m_Teams.Count > 0 && teamDataGroup.m_Teams[0] != null)
            {
                DataAssetTeam td = teamDataGroup.m_Teams[0];
                DynamicSpawner.SpawnTeamDrop(td, LevelCombatLevelManager.Instance.m_DropPodNoEffect, m_Target.GetPosition(), m_Target.GetPlaneForward(), (aiTeam) =>
                {
                    m_Team = aiTeam;
                    if (aiTeam != null)
                    {
                        TeamLongTermTaskBase.CreateTeamLongTermTaskParam taskCreator = null;
                        Vector3 dir = LevelUnitManager.Instance.GetCurrentControl().transform.position - m_Target.GetPosition();
                        dir.Normalize();
                        taskCreator = TeamLongTermTaskBase.CreateTeamLongTermTaskParam.CreateEngageTask(
                                m_Target.GetPosition(),
                                dir, GameConstants.m_PatrolDefendRadius);
                        aiTeam.ImmeidiateAssignTeamTask(TeamLongTermTaskBase.CreateTeamLongTermTaskWithParams(taskCreator));
                    }
                });
            }
        }
    }
}
