//-----------------------------------
// FootStepAnimEvent
// - 用于在动画事件驱动下播放脚步反馈（声/震动/FX）
// - 根据行走距离节流，支持双足/四足联动播放
//-----------------------------------
using UnityEngine;

public class FootStepAnimEvent : MonoBehaviour
{
    [SerializeField] private float m_PlayInterval = 0.3f;      // 触发间隔限制（秒）
    private float m_LastTimePlay = float.NegativeInfinity;
    [SerializeField] private bool m_QuadPed = false;           // 是否四足机体（决定是否联动后脚）

    [SerializeField] private FeedbackPlayer m_LeftFootStepFeedback;
    [SerializeField] private FeedbackPlayer m_RightFootStepFeedback;
    [SerializeField] private FeedbackPlayer m_RearLeftFootStepFeedback;
    [SerializeField] private FeedbackPlayer m_RearRightFootStepFeedback;

    public UnitCore m_UnitCore;                          // 判定是否为玩家控制（影响反馈参数）

    [SerializeField] private float m_FootstepInterval = 2f;    // 触发步长阈值（基于距离，而非动画时间）

    private float m_DistanceTraveled = 0f;                     // 累积移动距离
    private Vector3 m_LastPosition;                            // 上一帧位置

    //-----------------------------------
    // Awake：初始化上帧位置
    //-----------------------------------
    private void Awake()
    {
        m_LastPosition = transform.position;
    }

    //-----------------------------------
    // FootStepLeft：动画事件调用 → 左脚踩踏反馈（四足模式联动右后脚）
    //-----------------------------------
    void FootStepLeft()
    {
        if (!m_LeftFootStepFeedback) return;

        if (m_DistanceTraveled >= m_FootstepInterval && m_LastTimePlay + m_PlayInterval < Time.time)
        {
            m_LeftFootStepFeedback.PlayFeedback(new FeedbackParam { m_bIsPlayerControl = m_UnitCore.GetBasicSystem().IsControlledByPlayer() });

            if (m_QuadPed)
                m_RearRightFootStepFeedback?.PlayFeedback(new FeedbackParam { m_bIsPlayerControl = m_UnitCore.GetBasicSystem().IsControlledByPlayer() });

            m_LastTimePlay = Time.time;
            m_DistanceTraveled = 0f;
        }
    }

    //-----------------------------------
    // FootStepRight：动画事件调用 → 右脚踩踏反馈（四足模式联动左后脚）
    //-----------------------------------
    void FootStepRight()
    {
        if (!m_RightFootStepFeedback) return;

        if (m_DistanceTraveled >= m_FootstepInterval && m_LastTimePlay + m_PlayInterval < Time.time)
        {
            m_RightFootStepFeedback.PlayFeedback(new FeedbackParam { m_bIsPlayerControl = m_UnitCore.GetBasicSystem().IsControlledByPlayer() });

            if (m_QuadPed)
                m_RearLeftFootStepFeedback?.PlayFeedback(new FeedbackParam { m_bIsPlayerControl = m_UnitCore.GetBasicSystem().IsControlledByPlayer() });

            m_LastTimePlay = Time.time;
            m_DistanceTraveled = 0f;
        }
    }

    //-----------------------------------
    // Update：累计位移，用于基于距离的节流控制
    //-----------------------------------
    private void Update()
    {
        float distance = Vector3.Distance(transform.position, m_LastPosition);
        
        m_DistanceTraveled += distance;
        m_LastPosition = transform.position;
        MountSystem mountSys = m_UnitCore.GetMountSystem();
        if (mountSys != null && mountSys.IsMounted())
        {
            m_DistanceTraveled = 0;
        }
    }
}
