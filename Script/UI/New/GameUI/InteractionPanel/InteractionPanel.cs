//-----------------------------------
// InteractionPanel
// - 使用新控件体系：GenericProgressUI + GenericPanelBase
// - 负责：显示交互提示、开始/更新/结束交互进度
// - 提示区和进度区互斥
// - 显示/隐藏动画全部走基类的 ShowFade/HideFade
//-----------------------------------
using UnityEngine;
using TMPro;

public class InteractionPanel : GenericPanelBase
{
    [Header("Prompt Parts")]
    [SerializeField] private GameObject m_PromptRoot;
    [SerializeField] private TextMeshProUGUI m_PromptText;

    [Header("Progress Parts")]
    [SerializeField] private GameObject m_ProgressRoot;
    [SerializeField] private GenericProgressUI m_ProgressUI;

    //private bool m_bPromptShown = false;
    private bool m_bProgressShown = false;
    private string m_LastPromptText = string.Empty;

    //-----------------------------------
    // Awake：只初始化显示，不做淡入
    //-----------------------------------
    protected override void Awake()
    {
        base.Awake();

        ShowPromptRoot(false);
        ShowProgressRoot(false);
    }

    //-----------------------------------
    // ShowPrompt(Interactable...)：兼容旧调用
    //-----------------------------------
    public void ShowPrompt(EntityBase inter, PlayerInteractionSystem pis)
    {
        if (inter == null)
        {
            return;
        }

        string text = inter.InteractionPrompt(pis);
        ShowPrompt(text);
    }
    //-----------------------------------
    // ShowPrompt(string)：显示提示并淡入面板
    //-----------------------------------
    public void ShowPrompt(string prompt)
    {
        if (string.IsNullOrEmpty(prompt))
        {
            HidePrompt();
            return;
        }

        m_LastPromptText = prompt;

        if (m_PromptText != null)
        {
            m_PromptText.text = prompt;
        }

        //ShowProgressRoot(false);
        ShowPromptRoot(true);

        //m_bPromptShown = true;
        m_bProgressShown = false;

        if (!IsShown())
        {
            ShowFade();
        }
    }

    //-----------------------------------
    // HidePrompt：仅隐藏提示，不强制关面板
    //-----------------------------------
    public void HidePrompt()
    {
        m_LastPromptText = string.Empty;

        if (m_PromptText != null)
        {
            m_PromptText.text = string.Empty;
        }

        ShowPromptRoot(false);
        //m_bPromptShown = false;

        // 如果进度也没显示，就把面板收起来
        if (!m_bProgressShown && IsShown())
        {
            HideFade();
        }
    }

    //-----------------------------------
    // StartProgress：开始长按/读条
    //-----------------------------------
    public void StartProgress(string title, float maxValue)
    {
        // 隐藏提示
        ShowPromptRoot(false);
        //m_bPromptShown = false;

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
        m_bProgressShown = true;

        if (!IsShown())
        {
            ShowFade();
        }
    }

    //-----------------------------------
    // UpdateProgress：读条中
    //-----------------------------------
    public void UpdateProgress(float current, float max)
    {
        if (m_ProgressUI == null)
        {
            return;
        }

        float safeMax = Mathf.Max(0.0001f, max);
        m_ProgressUI.SetValue(current, safeMax, false, false);
    }

    //-----------------------------------
    // StopProgress：结束读条
    //-----------------------------------
    public void StopProgress(bool success = true)
    {
        ShowProgressRoot(false);
        m_bProgressShown = false;

        // 有旧提示就回旧提示
        if (!string.IsNullOrEmpty(m_LastPromptText))
        {
            if (m_PromptText != null)
            {
                m_PromptText.text = m_LastPromptText;
            }

            ShowPromptRoot(true);
            //m_bPromptShown = true;

            if (!IsShown())
            {
                ShowFade();
            }
        }
        else
        {
            // 没提示就收面板
            if (IsShown())
            {
                HideFade();
            }
        }
    }

    //-----------------------------------
    // 内部：显隐提示区
    //-----------------------------------
    private void ShowPromptRoot(bool show)
    {
        if (show)
            ShowFade(0.2f);
        else
            HideFade(0.2f);
    }

    //-----------------------------------
    // 内部：显隐进度区
    //-----------------------------------
    private void ShowProgressRoot(bool show)
    {
        if (m_ProgressRoot != null)
        {
            m_ProgressRoot.SetActive(show);
        }
    }

    //-----------------------------------
    // 兼容旧代码：获取进度条引用
    //-----------------------------------
    public GenericProgressUI GetInteractionUI()
    {
        return m_ProgressUI;
    }
}
