using UnityEngine;
using TMPro;

public class ItemUsingPanel : GenericPanelBase
{
    [SerializeField] private TextMeshProUGUI m_PromptText;
    [SerializeField] private GenericProgressUI m_ProgressUI;
    protected override void Awake()
    {
        base.Awake();
        HideInstant();
    }
    public void StartProgress(string title, float maxValue)
    {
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
        HideFade();
    }
}
