/*using UnityEngine;

public class ObjectiveStarterTacticalPass : ObjectiveStarterBase
{
    [Header("战术阶段参数")]
    public float m_WaitTime = 15f;               // 战术阶段持续时间
    //public Transform m_CamPt;                    // 镜头位置
    public Vector2 m_Boundary = new Vector2(60, 80); // 操作范围

    [Header("列车恢复反馈")]
    public FeedbackPlayer m_OnExitFeedback;

    private bool m_Triggered = false;

    private void StartTacticalPhase()
    {
        if (m_Triggered) return;
        m_Triggered = true;

        Debug.Log("[RepairStation] 列车进入维修停靠区，进入战术阶段");

        LevelCombatLevelManager.Instance.m_LevelCombatPhaseSwitcher.RequestTacticalPhase(
            m_WaitTime,
            //m_CamPt,
            m_Boundary,
            0.2f,
            0.2f
        );

        // 延迟一定时间后自动允许通行（比如等战术阶段结束）
        GameMain.Instance.StartDelayedTimeCall(m_WaitTime + 0.5f, () =>
        {
            //m_IsWaiting = false;
            m_OnExitFeedback?.PlayFeedback(new FeedbackParam());
            Debug.Log("[RepairStation] 战术阶段结束，列车恢复前进");
        });
    }
    public override void OnFinished(ObjectiveFinisherBase.ObjectiveFinisherState st)
    {

    }
    override protected void OnTriggerEnter(Collider other)
    {
        if (m_Triggered) return;

        InteractorTrigger interactor = other.GetComponent<InteractorTrigger>();
        if (interactor)
        {
            if (interactor.GetUnitCore() == LevelUnitManager.Instance.GetHoverTrain())
            {
                LevelUnitManager.Instance.GetHoverTrain().GetHoverTrainSubSystem().SetCurrentBlocker(this);
                StartTacticalPhase();
            }
        }
    }

    public override bool IsPassable()
    {
        return LevelCombatLevelManager.Instance.m_LevelCombatPhaseSwitcher.GetCurPhaseEnum() != CombatLevelPhase.Phase.TacticalPhase;
    }

    public override ObjectiveStarterType GetObjectiveStarterType()
    {
        return ObjectiveStarterType.TacticalPass;
    }

    public override void Complete()
    {
        base.Complete();
    }

    public override void OnStarterTriggerEnter()
    {
        base.OnStarterTriggerEnter();
    }
}
*/