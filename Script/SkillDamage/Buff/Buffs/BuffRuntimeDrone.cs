using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class BuffRuntimeDrone : BuffRuntimeBase
{
    private BuffDroneEffectData m_EffectData;
    private List<UnitCore> m_Spawns = new List<UnitCore>();
    private AITeam m_SpawnedTeam = null;

    public BuffRuntimeDrone(UnitCore dealer, UnitCore target, DataAssetBuff buffData)
        : base(dealer, target, buffData)
    {
        m_EffectData = m_BuffData.m_Effect as BuffDroneEffectData;
    }
    public override void StartBuff()
    {
        base.StartBuff();
        Transform tr = m_Dealer.GetBasicSystem().GetProxyUnitCore().transform;

        //Transform tr = LevelUnitManager.Instance.GetHoverTrain().transform;
        Vector3 pt = tr.position;
        Vector3 dir = tr.forward;
        DynamicSpawner.SpawnTeamDrop(m_EffectData.m_TeamData, LevelCombatLevelManager.Instance.m_DropPodNoEffect, pt, dir, (aiTeam) =>
        {
            m_SpawnedTeam = aiTeam;
            List<PawnAISystem> pawns = aiTeam.GetAllMembers();
            for (int i = 0; i < pawns.Count; ++i)
            {
                m_Spawns.Add(pawns[i].GetUnitCore());
                pawns[i].GetUnitCore().GetBasicSystem().SetInmortal(false);
            }

            ITeamLongTermTaskParam iTask = null;
            UnitCore player = LevelUnitManager.Instance.GetCurrentControl();
            if (player != null)
            {
                TeamLongTermTaskBase.CreateTeamLongTermTaskParam iTaskCreator = TeamLongTermTaskBase.CreateTeamLongTermTaskParam.CreateFollowTask(player.transform, new Vector2(5.0f, 5.0f));
                iTask = TeamLongTermTaskBase.CreateTeamLongTermTaskWithParams(iTaskCreator);
            }
            aiTeam.ImmeidiateAssignTeamTask(iTask);
        });
    }
    public override void EndBuff()
    {
        base.EndBuff();
        if(m_SpawnedTeam != null)
        {
            m_SpawnedTeam.Dead(true);
        }
    }
}
