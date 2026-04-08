using UnityEngine;
using TMPro;

//-----------------------------------
// InteractionCommonPanel
// - 通用交互面板：Prompt / Progress 两态
// - 只负责 UI 状态，不依赖 Entity / Player
//-----------------------------------
public class InteractionCommonPanel : GenericPanelBase
{
    [Header("Prompt Parts")]
    [SerializeField] private GameObject m_PromptRoot;
    [SerializeField] private TextMeshProUGUI m_PromptText;

    [Header("Progress Parts")]
    [SerializeField] private GameObject m_ProgressRoot;
    [SerializeField] private GenericProgressUI m_ProgressUI;

    // 是否正在显示进度区
    private bool m_ProgressShown = false;

    // 用于 StopProgress(returnToPrompt=true) 的恢复
    private string m_PromptCache = string.Empty;

    protected override void Awake()
    {
        base.Awake();
        ShowPromptRoot(false);
        ShowProgressRoot(false);
    }

    //-----------------------------------
    // 显示提示：弹出提示文字+底板
    //-----------------------------------
    public void ShowPrompt(string prompt)
    {
        if (string.IsNullOrEmpty(prompt))
        {
            HidePrompt();
            return;
        }

        m_PromptCache = prompt;

        if (m_PromptText != null && m_PromptText.text != prompt)
        {
            m_PromptText.text = prompt;
        }

        // 两态互斥：显示 Prompt 就关掉 Progress
        ShowProgressRoot(false);
        m_ProgressShown = false;

        ShowPromptRoot(true);
        EnsurePanelShown();
    }

    //-----------------------------------
    // 隐藏提示：只隐藏提示区；若没有进度则收面板
    //-----------------------------------
    public void HidePrompt()
    {
        m_PromptCache = string.Empty;

        if (m_PromptText != null)
        {
            m_PromptText.text = string.Empty;
        }

        ShowPromptRoot(false);
        EnsurePanelHiddenIfNothingShown();
    }

    //-----------------------------------
    // 开始读条：按下交互时调用
    //-----------------------------------
    public void StartProgress(string title, float maxValue)
    {
        // 切到 Progress 态：隐藏提示区
        ShowPromptRoot(false);

        if (m_ProgressUI != null)
        {
            if (!string.IsNullOrEmpty(title))
            {
                m_ProgressUI.SetTitleLocale(title);
            }

            float safeMax = Mathf.Max(0.0001f, maxValue);
            m_ProgressUI.ApplyInstant(0f, safeMax);
            m_ProgressUI.SetValueTextMode(GenericProgressUI.ValueTextMode.Percent, true);
        }

        ShowProgressRoot(true);
        m_ProgressShown = true;

        EnsurePanelShown();
    }

    //-----------------------------------
    // 读条更新：按住期间每帧调用
    //-----------------------------------
    public void UpdateProgress(float current, float max)
    {
        if (m_ProgressUI == null) return;

        float safeMax = Mathf.Max(0.0001f, max);
        m_ProgressUI.SetValue(current, safeMax, false, false);
    }

    //-----------------------------------
    // 结束读条
    // - returnToPrompt=true：回到提示（常用于松开取消）
    // - returnToPrompt=false：不回提示（常用于完成/超时后直接收）
    //-----------------------------------
    public void StopProgress(bool returnToPrompt)
    {
        ShowProgressRoot(false);
        m_ProgressShown = false;

        if (returnToPrompt && !string.IsNullOrEmpty(m_PromptCache))
        {
            // 回到 Prompt
            if (m_PromptText != null && m_PromptText.text != m_PromptCache)
            {
                m_PromptText.text = m_PromptCache;
            }

            ShowPromptRoot(true);
            EnsurePanelShown();
        }
        else
        {
            // 不回 Prompt：如果此时也没 Prompt，就收面板
            EnsurePanelHiddenIfNothingShown();
        }
    }

    //-----------------------------------
    // 强制清空（完成/切阶段/取消会话）
    //-----------------------------------
    public void ClearAll()
    {
        m_PromptCache = string.Empty;

        if (m_PromptText != null)
        {
            m_PromptText.text = string.Empty;
        }

        ShowPromptRoot(false);
        ShowProgressRoot(false);
        m_ProgressShown = false;

        if (IsShown())
        {
            HideFade();
        }
    }

    //-----------------------------------
    // 工具：确保面板显示
    //-----------------------------------
    private void EnsurePanelShown()
    {
        if (!IsShown())
        {
            ShowFade();
        }
    }

    //-----------------------------------
    // 工具：如果啥都不显示就收面板
    //-----------------------------------
    private void EnsurePanelHiddenIfNothingShown()
    {
        bool promptVisible = (m_PromptRoot != null && m_PromptRoot.activeSelf);
        bool progressVisible = m_ProgressShown; // 或者用 m_ProgressRoot.activeSelf 也行

        if (!promptVisible && !progressVisible && IsShown())
        {
            HideFade();
        }
    }

    private void ShowPromptRoot(bool show)
    {
        if (show)
            ShowFade(0.2f);
        else
            HideFade(0.2f);
    }

    private void ShowProgressRoot(bool show)
    {
        if (m_ProgressRoot != null)
        {
            m_ProgressRoot.SetActive(show);
        }
    }

    public GenericProgressUI GetProgressUI()
    {
        return m_ProgressUI;
    }
}
