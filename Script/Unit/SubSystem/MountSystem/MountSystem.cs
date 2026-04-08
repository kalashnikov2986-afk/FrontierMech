using UnityEngine;
public class MountSystem : UnitSystemBase
{
    // 当前挂点 Transform（缓存以便 Anchor）
    private Transform m_MountPointTransform = null;
    protected override void OnInitialize()
    {
        m_MountPointTransform = null;
    }

    protected override void OnUninitialize()
    {

    }
    public void Mount(Transform mountTransform)
    {
        m_MountPointTransform = mountTransform;
        m_UnitCore.transform.SetParent(mountTransform);
        m_UnitCore.GetAIMovementSystem()?.Mount(mountTransform);
        m_UnitCore.GetPlayerMoveSystem()?.Mount(mountTransform);
        if(mountTransform == null)
        {
            Vector3 defPos = m_UnitCore.GetPosition();
            //Vector3 defPos = LevelUnitManager.Instance.GetHoverTrain().GetPosition();
            PawnAISystem ai = m_UnitCore.GetPawnAISystem();
            if (ai != null && ai.GetTeam().m_Leader == ai)
            {
                TeamLongTermTaskBase.CreateTeamLongTermTaskParam task = TeamLongTermTaskBase.CreateTeamLongTermTaskParam.CreateDefendTask(
                        defPos, Vector3.forward, 50.0f);
                if (task != null)
                    ai.GetTeam().ImmeidiateAssignTeamTask(TeamLongTermTaskBase.CreateTeamLongTermTaskWithParams(task));
            }
        }
       
    }
    public bool IsMounted()
    {
        return m_MountPointTransform != null;
    }
}
