using TMPro;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

//-----------------------------------
// SelfInformationPanel
// - 外部驱动倒计时模式（仅此一种工作模式）
// - 支持：
//   1. 直接传文本显示
//   2. 传本地化 key 显示
//   3. 显示时设置背景 Image 颜色
//-----------------------------------
public class SelfInformationPanel : GenericPanelBase
{
    [SerializeField] private TextMeshProUGUI m_Text;
    [SerializeField] private LocalizeStringEvent m_TextLocale;
    [SerializeField] private GenericProgressUI m_Progress;
    [SerializeField] private Image m_BackgroundImage;

    private bool m_CountdownActive = false;
    private float m_Total = 0f;

    /*
    //-----------------------------------
    // 直接文本：显示倒计时
    //-----------------------------------
    public void ShowCountdown(string text, float total, Color backgroundColor)
    {
        m_CountdownActive = true;
        m_Total = Mathf.Max(0.0001f, total);

        ApplyBackgroundColor(backgroundColor);
        ApplyRawText(text);

        ShowFade(0.2f);

        if (m_Progress != null)
        {
            m_Progress.gameObject.SetActive(true);
            m_Progress.ApplyInstant(m_Total, m_Total);
        }
    }
    */
    //-----------------------------------
    // 本地化文本：显示倒计时
    //-----------------------------------
    public void ShowCountdownLocale(string tableEntryKey, float total, Color backgroundColor)
    {
        m_CountdownActive = true;
        m_Total = Mathf.Max(0.0001f, total);

        ApplyBackgroundColor(backgroundColor);
        ApplyLocaleText(tableEntryKey);

        ShowFade(0.2f);

        if (m_Progress != null)
        {
            m_Progress.gameObject.SetActive(true);
            m_Progress.ApplyInstant(m_Total, m_Total);
        }
    }
    /*
    //-----------------------------------
    // 兼容旧接口：默认白色背景
    //-----------------------------------
    public void ShowCountdown(string text, float total)
    {
        ShowCountdown(text, total, Color.white);
    }
    */
    //-----------------------------------
    // 更新：外部每帧传入 remaining（0~total）
    //-----------------------------------
    public void UpdateCountdown(float remaining)
    {
        if (!m_CountdownActive)
            return;

        if (m_Progress == null)
            return;

        float r = Mathf.Clamp(remaining, 0f, m_Total);
        m_Progress.ApplyInstant(r, m_Total);
    }

    //-----------------------------------
    // 隐藏：结束倒计时展示
    //-----------------------------------
    public void HideCountdown()
    {
        m_CountdownActive = false;
        m_Total = 0f;

        if (m_Progress != null)
        {
            m_Progress.gameObject.SetActive(false);
        }

        HideFade();
    }

    //-----------------------------------
    // 设置背景色
    //-----------------------------------
    private void ApplyBackgroundColor(Color color)
    {
        if (m_BackgroundImage != null)
        {
            m_BackgroundImage.color = color;
        }
    }
    /*
    //-----------------------------------
    // 设置直接文本
    //-----------------------------------
    private void ApplyRawText(string text)
    {
        if (m_Text != null)
        {
            m_Text.text = text;
        }
    }
    */
    //-----------------------------------
    // 设置本地化文本
    //-----------------------------------
    private void ApplyLocaleText(string tableEntryKey)
    {
        if (m_TextLocale != null)
        {
            m_TextLocale.StringReference.TableEntryReference = tableEntryKey;
            m_TextLocale.RefreshString();
        }
        else if (m_Text != null)
        {
            m_Text.text = tableEntryKey;
        }
    }

    protected override void OnDisable()
    {
        if (Application.isPlaying)
        {
            m_CountdownActive = false;
            m_Total = 0f;

            if (m_Progress != null)
            {
                m_Progress.gameObject.SetActive(false);
            }
        }

        base.OnDisable();
    }
}