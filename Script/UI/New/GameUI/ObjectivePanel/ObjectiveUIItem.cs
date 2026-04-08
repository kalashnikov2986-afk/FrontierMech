//-----------------------------------
// ObjectiveUIItem（与 GenericItemUI 对齐版）
//-----------------------------------
using TMPro;
using UnityEngine;

public class ObjectiveUIItem : MonoBehaviour
{
    [Header("Outer Wrapper")]
    [SerializeField] private GenericItemUI m_ItemUI;      // 高亮 / Hover / Hint

    [Header("Progress")]
    [SerializeField] private GenericProgressUI m_Progress; // 进度条（任务用）

    public TextMeshProUGUI m_DescText;               // 描述文本（任务用）

    //-----------------------------------
    // 对外：交互封装
    //-----------------------------------
    public void SetSelected(bool selected)
    {
        if (m_ItemUI == null) return;
        m_ItemUI.SetHighlight(selected);
    }

    public void ShowHint(bool show)
    {
        if (m_ItemUI == null) return;
        m_ItemUI.SetHintVisible(show);
    }

    //-----------------------------------
    // 文案
    //-----------------------------------
    public void SetTitle(string titleKeyOrPlain)
    {
        if (m_ItemUI == null) return;
        m_ItemUI.SetNameLocale(titleKeyOrPlain);
    }

    public void SetProgressTitle(string titleKeyOrPlain)
    {
        if (m_Progress == null) return;
        m_Progress.SetTitleLocale(titleKeyOrPlain);
    }

    //-----------------------------------
    // 生命周期 / 状态（基于 Highlight / Hint）
    //-----------------------------------
    public void SetIdle()
    {
        if (m_ItemUI == null) return;

        m_ItemUI.SetHighlight(false);
        ShowHint(false);
    }

    public void StartObjective()
    {
        if (m_ItemUI == null) return;

        m_ItemUI.SetHighlight(true);
        ShowHint(false);
    }

    public void CompleteObjective()
    {
        if (m_ItemUI == null) return;

        m_ItemUI.SetHighlight(false);
        ShowHint(true);   // 可选：完成给一个提示光效
    }

    public void FailObjective()
    {
        if (m_ItemUI == null) return;

        m_ItemUI.SetHighlight(false);
        ShowHint(true);   // 可选：失败也给提示
    }

    //-----------------------------------
    // 进度
    //-----------------------------------
    public void ShowProgress(bool show)
    {
        if (m_Progress == null) return;
        m_Progress.gameObject.SetActive(show);
    }

    public void UpdateProgress(float cur, float max, bool flash = true, bool pulse = true)
    {
        if (m_Progress == null) return;
        m_Progress.SetValue(cur, max, playFlash: flash, playPulse: pulse);
    }
    public void SetDescription(string desc)
    {
        if (m_DescText == null) return;

        m_DescText.gameObject.SetActive(!string.IsNullOrEmpty(desc));
        m_DescText.text = desc;
    }
    //-----------------------------------
    // Snapshot 驱动（核心）
    //-----------------------------------
    public void ApplySnapshot(ObjectiveUISnapshot snap)
    {
        SetTitle(snap.title);
        SetDescription(snap.desc);

        if (snap.hasTimer)
        {
            ShowProgress(true);
            //SetProgressTitle("剩余时间"); // 或本地化 key
            m_Progress.SetValueTextMode(GenericProgressUI.ValueTextMode.TimeCurrent);
            UpdateProgress(snap.curTime, snap.maxTime);
        }
        else
        {
            ShowProgress(false);
        }

        ApplyState(snap.state);
    }

    private void ApplyState(ObjectiveRuntime.ObjectiveState state)
    {
        switch (state)
        {
            case ObjectiveRuntime.ObjectiveState.NotStarted:
                SetIdle();
                break;

            case ObjectiveRuntime.ObjectiveState.Running:
                StartObjective();
                break;

            case ObjectiveRuntime.ObjectiveState.Completed:
                CompleteObjective();
                break;

            case ObjectiveRuntime.ObjectiveState.Failed:
                FailObjective();
                break;
        }
    }
}
