using System;
using UnityEngine;

//-----------------------------------
// LevelCombatInteract
// - 关卡公共交互层：不依赖当前操控对象
// - 负责：维护一个“长按交互会话”（时间窗 + 长按时长 + 回调）
//-----------------------------------
public class LevelCombatInteract
{
    private LevelCombatLevelManager m_Manager;

    // 会话状态
    private bool m_SessionActive = false;
    private float m_SessionEndTime = -1f;

    private float m_HoldNeedTime = 0.6f;
    private float m_HoldCurTime = 0f;
    private bool m_ProgressActive = false;
    // UI 文案
    private string m_PromptText = string.Empty;     // 提示文案（先显示）
    private string m_ProgressTitle = string.Empty;  // 进度标题（按下后显示）
    // 回调
    private Action m_OnConfirm;
    private Action m_OnTimeout;

    public LevelCombatInteract(LevelCombatLevelManager manager)
    {
        m_Manager = manager;
    }

    //-----------------------------------
    // 外部：启动一个“长按确认”会话
    //-----------------------------------
    public void BeginHoldSession(
        float windowSeconds,
        float holdSeconds,
        string promptText,
        Action onConfirm,
        Action onTimeout)
    {
        float w = Mathf.Max(0.05f, windowSeconds);
        float h = Mathf.Max(0.05f, holdSeconds);

        m_SessionActive = true;
        m_SessionEndTime = Time.time + w;

        m_HoldNeedTime = h;
        m_HoldCurTime = 0f;
        m_ProgressActive = false;
        m_PromptText = promptText != null ? promptText : string.Empty;

        m_OnConfirm = onConfirm;
        m_OnTimeout = onTimeout;

        // 会话开始：先显示提示
        InteractionCommonPanel panel = GetInteractionPanel();
        if (panel != null)
        {
            panel.ShowPrompt(m_PromptText);
        }
    }

    //-----------------------------------
    // 外部：强制结束会话（比如离开关卡/被打断）
    //-----------------------------------
    public void CancelSession()
    {
        if (!m_SessionActive) return;
        EndSessionInternal(false);
    }

    //-----------------------------------
    // Tick：每帧更新（由 LevelCombatLevelManager.Update 调用）
    //-----------------------------------
    public void Tick()
    {
        if (!m_SessionActive) return;

        if (m_Manager == null || m_Manager.m_LevelCombatPhaseSwitcher == null)
        {
            EndSessionInternal(false);
            return;
        }

        if (m_Manager.m_LevelCombatPhaseSwitcher.GetCurPhaseEnum() != CombatLevelPhase.Phase.GamePlayPhase)
        {
            // 非战斗阶段不跑会话（你也可以选择冻结倒计时）
            EndSessionInternal(false);
            return;
        }

        if (GameMain.Instance != null && !GameMain.Instance.IsInputEnable())
        {
            // 输入被全局禁用时：冻结/取消，二选一
            // 这里选择取消（更安全）
            EndSessionInternal(false);
            return;
        }

        //-----------------------------------
        // 超时：默认走 timeout（例如默认停靠）
        //-----------------------------------
        if (Time.time >= m_SessionEndTime)
        {
            if (m_OnTimeout != null)
            {
                m_OnTimeout();
            }
            EndSessionInternal(false);
            return;
        }

        //-----------------------------------
        // 读输入（独立于当前操控对象）
        //-----------------------------------
        bool down = ReadInteractKeyDown();
        bool held = ReadInteractKeyHeld();
        bool up = ReadInteractKeyUp();
        InteractionCommonPanel panel = GetInteractionPanel();
        // 按下：重置本次长按
        if (down)
        {
            m_HoldCurTime = 0f;

            if (!m_ProgressActive && panel != null)
            {
                panel.StartProgress(m_ProgressTitle, m_HoldNeedTime);
                panel.UpdateProgress(0f, m_HoldNeedTime);
                m_ProgressActive = true;
            }
        }

        // 按住：累计进度
        if (held)
        {
            m_HoldCurTime += Time.deltaTime;

            float rate = Mathf.Clamp01(m_HoldCurTime / Mathf.Max(0.0001f, m_HoldNeedTime));

            if (panel != null && m_ProgressActive)
            {
                panel.UpdateProgress(m_HoldCurTime, m_HoldNeedTime);
            }

            if (rate >= 1.0f)
            {
                if (m_OnConfirm != null)
                {
                    m_OnConfirm();
                }
                EndSessionInternal(true);
                return;
            }
        }

        // 抬起：清进度（会话仍然继续，直到时间窗结束）
        if (up)
        {
            m_HoldCurTime = 0f;

            if (panel != null && m_ProgressActive)
            {
                panel.StopProgress(false); // 会自动回到 LastPromptText（也就是 ShowPrompt 的内容）
                m_ProgressActive = false;
            }
        }
    }

    public void EndSession()
    {
        EndSessionInternal(false);
    }

    //-----------------------------------
    // 内部：结束会话
    //-----------------------------------
    private void EndSessionInternal(bool confirmed)
    {
        InteractionCommonPanel panel = GetInteractionPanel();
        if (panel != null)
        {
            if (m_ProgressActive)
            {
                panel.StopProgress(confirmed);
                m_ProgressActive = false;
            }

            // 结束会话：收起提示
            panel.HidePrompt();
        }

        m_SessionActive = false;
        m_SessionEndTime = -1f;

        m_HoldCurTime = 0f;

        m_PromptText = string.Empty;
        m_ProgressTitle = string.Empty;

        m_OnConfirm = null;
        m_OnTimeout = null;
    }
    //-----------------------------------
    // UI 获取
    //-----------------------------------
    private InteractionCommonPanel GetInteractionPanel()
    {
        if (LevelUIManager.Instance == null) return null;
        if (LevelUIManager.Instance.m_CombatUI == null) return null;
        return LevelUIManager.Instance.m_CombatUI.m_InteractionCommonPanel;
    }
    //-----------------------------------
    // 输入读取（先写死 F，后续再替换成你的输入系统）
    //-----------------------------------
    private bool ReadInteractKeyDown()
    {
        return GlobalInputManager.Instance.m_FKeyDown;
    }
    private bool ReadInteractKeyHeld()
    {
        return GlobalInputManager.Instance.m_FKeyValue;
    }
    private bool ReadInteractKeyUp()
    {
        return GlobalInputManager.Instance.m_FKeyUp;
    }
}
