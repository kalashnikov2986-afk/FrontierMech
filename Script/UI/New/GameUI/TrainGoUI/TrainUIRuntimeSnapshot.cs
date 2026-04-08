using System;

//-----------------------------------
// TrainUIRuntimeSnapshot
//-----------------------------------
[Serializable]
public class TrainUIRuntimeSnapshot
{
    //-----------------------------------
    // Command / Actual Runtime
    //-----------------------------------
    public bool m_CommandRunning;
    public bool m_BlockerRunning;
    public bool m_IsMoving;
    public bool m_IsWaitingForNextSpline;

    //-----------------------------------
    // Escort / Mount
    //-----------------------------------
    public bool m_EscortMechMounted;
    public bool m_EscortMechNear;
    public HoverTrainSubSystem.EscortSpeedState m_EscortSpeedState;

    //-----------------------------------
    // Reason
    //-----------------------------------
    public HoverTrainSubSystem.TrainStopReason m_StopReason;
    //-----------------------------------
    // Runtime Alert
    //-----------------------------------
    public bool m_IsUnderAttack;
    //-----------------------------------
    // Helper
    //-----------------------------------
    public bool IsSameState(TrainUIRuntimeSnapshot other)
    {
        if (other == null)
        {
            return false;
        }

        return
            m_CommandRunning == other.m_CommandRunning &&
            m_BlockerRunning == other.m_BlockerRunning &&
            m_IsMoving == other.m_IsMoving &&
            m_IsWaitingForNextSpline == other.m_IsWaitingForNextSpline &&
            m_EscortMechMounted == other.m_EscortMechMounted &&
            m_EscortMechNear == other.m_EscortMechNear &&
            m_EscortSpeedState == other.m_EscortSpeedState &&
            m_StopReason == other.m_StopReason &&
            m_IsUnderAttack == other.m_IsUnderAttack;
    }

    public TrainUIRuntimeSnapshot Clone()
    {
        TrainUIRuntimeSnapshot c = new TrainUIRuntimeSnapshot();
        c.m_CommandRunning = m_CommandRunning;
        c.m_BlockerRunning = m_BlockerRunning;
        c.m_IsMoving = m_IsMoving;
        c.m_IsWaitingForNextSpline = m_IsWaitingForNextSpline;
        c.m_EscortMechMounted = m_EscortMechMounted;
        c.m_EscortMechNear = m_EscortMechNear;
        c.m_EscortSpeedState = m_EscortSpeedState;
        c.m_StopReason = m_StopReason;
        c.m_IsUnderAttack = m_IsUnderAttack;
        return c;
    }
}