using System.Collections;
using UnityEngine;

public class TrackTimeWaitExecuteTrigger : MonoBehaviour
{
    private bool m_Triggered = false;
    [SerializeField]
    private float m_TimeWait = 2.0f;
    [SerializeField]
    private FeedbackPlayer[] m_TriggerFeedbacks;
    private void OnTriggerEnter(Collider other)
    {
        if (m_Triggered) return;

        InteractorTrigger interactor = other.GetComponent<InteractorTrigger>();
        if (interactor == null) return;

        UnitCore hoverTrain = LevelUnitManager.Instance != null ? LevelUnitManager.Instance.GetHoverTrain() : null;
        if (hoverTrain == null) return;

        if (interactor.GetUnitCore() == hoverTrain)
        {
            HoverTrainSubSystem sys = hoverTrain.GetHoverTrainSubSystem();
            if (sys == null) return;
           
            // ·ñÔòÍ£³µ
            m_Triggered = true;
            LevelUnitManager.Instance.GetHoverTrain().GetHoverTrainSubSystem().SetTrainCommandRunning(false);
            //LevelCombatLevelManager.Instance.m_LevelCombatTrainGo.RequestTrainStop();// false);
            foreach (FeedbackPlayer fb in m_TriggerFeedbacks)
            {
                fb.PlayFeedback(new FeedbackParam());
            }
            GameMain.Instance.StartDelayedTimeCall(m_TimeWait, () =>
            {
                LevelUnitManager.Instance.GetHoverTrain().GetHoverTrainSubSystem().SetTrainCommandRunning(true);
                //LevelCombatLevelManager.Instance.m_LevelCombatTrainGo.RequestTrainGo();// false);
            });
        }
    }
}
