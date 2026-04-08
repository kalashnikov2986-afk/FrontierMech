using UnityEngine;

//-----------------------------------
// LevelCombatRevive
//-----------------------------------
public class LevelCombatRevive
{
    private readonly LevelCombatLevelManager m_Manager;

    private bool m_Active = false;
    private UnitCore m_UnitCore = null;

    private float m_Remaining = 0f;
    private float m_Total = 0f;

    // 按住空格时的加速倍率
    private float m_AccelerateMultiplier = 5.0f;

    public LevelCombatRevive(LevelCombatLevelManager manager)
    {
        m_Manager = manager;
    }

    //-----------------------------------
    // 统一召回入口
    // - 主动召回：外部主动调用
    // - Down 召回：MechSystem.OnDown 调用
    //-----------------------------------
    public bool StartRecallCountdown(UnitCore unitCore, float recallTime)
    {
        if (unitCore == null)
            return false;

        float time = Mathf.Max(0.0001f, recallTime);

        if (m_Active)
        {
            // 只允许同一台机甲刷新自己的倒计时
            if (m_UnitCore != unitCore)
                return false;

            m_Total = time;
            m_Remaining = time;

            LevelUIManager.Instance.m_CommonUI.m_SelfInformationPanel.ShowCountdownLocale(
                "MechRecall",
                m_Total,
                GameConstants.SelfInfoRecallBg);

            return true;
        }

        m_Active = true;
        m_UnitCore = unitCore;
        m_Total = time;
        m_Remaining = time;

        LevelUIManager.Instance.m_CommonUI.m_SelfInformationPanel.ShowCountdownLocale(
            "MechRecall",
            m_Total,
            GameConstants.SelfInfoRecallBg);

        m_Manager.m_LevelCombatPlayerControl.SetMechControlLocked(true);
        return true;
    }

    private void CancelInternal()
    {
        if (!m_Active)
            return;

        LevelUIManager.Instance.m_CommonUI.m_SelfInformationPanel.HideCountdown();
        m_Manager.m_LevelCombatPlayerControl.SetMechControlLocked(false);

        m_Active = false;
        m_UnitCore = null;
        m_Remaining = 0f;
        m_Total = 0f;
    }

    public void Cancel()
    {
        CancelInternal();
    }

    //-----------------------------------
    // 由 LevelCombatLevelManager.Update 每帧调用
    //-----------------------------------
    public void Tick()
    {
        if (!m_Active)
            return;

        float dt = Time.unscaledDeltaTime;
        if (dt <= 0f)
            return;

        bool accelerating = GlobalInputManager.Instance.m_SpaceKeyValue;
        float speed = accelerating ? m_AccelerateMultiplier : 1.0f;

        m_Remaining -= dt * speed;
        if (m_Remaining < 0f)
            m_Remaining = 0f;

        LevelUIManager.Instance.m_CommonUI.m_SelfInformationPanel.UpdateCountdown(m_Remaining);

        if (m_Remaining <= 0f)
        {
            FinishCountdown();
        }
    }

    private void FinishCountdown()
    {
        UnitCore unitCore = m_UnitCore;

        LevelUIManager.Instance.m_CommonUI.m_SelfInformationPanel.HideCountdown();
        m_Manager.m_LevelCombatPlayerControl.SetMechControlLocked(false);

        m_Active = false;
        m_UnitCore = null;
        m_Remaining = 0f;
        m_Total = 0f;

        m_Manager.m_LevelCombatPlayerControl.MechMoveToTrain();

        if (unitCore != null)
        {
            MechSystem mechSystem = unitCore.GetMechSystem();
            if (mechSystem != null && unitCore.GetBasicSystem().IsDowned())
            {
                unitCore.GetBasicSystem().Revive();
            }
        }
    }

    public bool IsActive()
    {
        return m_Active;
    }

    public UnitCore GetUnitCore()
    {
        return m_UnitCore;
    }

    public float GetRemaining()
    {
        return m_Remaining;
    }

    public float GetTotal()
    {
        return m_Total;
    }
}