//-----------------------------------
// TaskInfoWidget
//-----------------------------------
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TaskInfoWidget : MonoBehaviour
{
    [Header("Header")]
    [SerializeField]
    private TextMeshProUGUI m_TitleText;

    [SerializeField]
    private TextMeshProUGUI m_DescText;

    [Header("Preview")]
    [SerializeField]
    private GameObject m_PreviewRoot;

    [SerializeField]
    private Image m_PreviewImage;

    [Header("Objectives")]
    [SerializeField]
    private List<TaskObjectiveRowWidget> m_ObjectiveRows = new List<TaskObjectiveRowWidget>();

    [Header("Cost")]
    [SerializeField]
    private CostWidget m_CostWidget;

    [Header("Rewards")]
    [SerializeField]
    private TaskRewardPreviewWidget m_RewardPreviewWidget;

    public void Bind(DataAssetTask task)
    {
        if (task == null)
        {
            Clear();
            return;
        }

        if (m_TitleText != null)
            m_TitleText.text = task.m_TitleText;

        if (m_DescText != null)
            m_DescText.text = task.m_DescText;

        if (m_PreviewRoot != null)
            m_PreviewRoot.SetActive(false);

        BindObjectives(task);

        if (m_RewardPreviewWidget != null)
            m_RewardPreviewWidget.Bind(task);

        if (m_CostWidget != null)
            m_CostWidget.SetByTransferBundle(task.m_AcquireCost);
    }

    public void Clear()
    {
        if (m_TitleText != null)
            m_TitleText.text = string.Empty;

        if (m_DescText != null)
            m_DescText.text = string.Empty;

        if (m_PreviewRoot != null)
            m_PreviewRoot.SetActive(false);

        for (int i = 0; i < m_ObjectiveRows.Count; i++)
        {
            TaskObjectiveRowWidget row = m_ObjectiveRows[i];
            if (row != null)
                row.Hide();
        }

        if (m_RewardPreviewWidget != null)
            m_RewardPreviewWidget.Clear();
        if(m_CostWidget != null)
            m_CostWidget.SetByTransferBundle(new TransferBundle());
    }

    private void BindObjectives(DataAssetTask task)
    {
        List<string> lines = BuildObjectiveTexts(task);

        for (int i = 0; i < m_ObjectiveRows.Count; i++)
        {
            TaskObjectiveRowWidget row = m_ObjectiveRows[i];
            if (row == null)
                continue;

            if (i < lines.Count)
                row.Bind(lines[i]);
            else
                row.Hide();
        }
    }

    private List<string> BuildObjectiveTexts(DataAssetTask task)
    {
        List<string> result = new List<string>();

        result.Add("首要目标：" + GetPrimaryObjectiveLabel(task.m_PrimaryObjectiveType));

        if (task.m_MainObjectives != null && task.m_MainObjectives.Count > 0)
        {
            for (int i = 0; i < task.m_MainObjectives.Count; i++)
            {
                object boxed = task.m_MainObjectives[i];
                string line = boxed != null ? boxed.ToString() : string.Empty;

                if (string.IsNullOrEmpty(line))
                    line = "目标 " + (i + 1);

                result.Add(line);
            }
        }

        return result;
    }

    private string GetPrimaryObjectiveLabel(TaskPrimaryObjectiveType type)
    {
        if (type == TaskPrimaryObjectiveType.KillUnit) return "击杀";
        if (type == TaskPrimaryObjectiveType.CollectItem) return "收集";
        if (type == TaskPrimaryObjectiveType.ReachArea) return "到达区域";
        if (type == TaskPrimaryObjectiveType.CompleteMission) return "完成任务";
        if (type == TaskPrimaryObjectiveType.Extract) return "撤离";
        if (type == TaskPrimaryObjectiveType.Interact) return "交互";
        return type.ToString();
    }
}