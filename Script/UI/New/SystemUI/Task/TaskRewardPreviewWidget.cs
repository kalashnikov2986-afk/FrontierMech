//-----------------------------------
// TaskRewardPreviewWidget
//-----------------------------------
using System.Collections.Generic;
using UnityEngine;

public class TaskRewardPreviewWidget : MonoBehaviour
{
    [SerializeField]
    private TaskRewardCardWidget m_BonusCard;

    [SerializeField]
    private TaskRewardCardWidget m_BaseCard;

    public void Bind(DataAssetTask task)
    {
        if (task == null)
        {
            Clear();
            return;
        }
        m_BonusCard.Bind(task.m_BonusRewardPreviewID);
        m_BaseCard.Bind(task.m_BaseRewardID);
    }

    public void Clear()
    {
        m_BonusCard.Clear();
        m_BaseCard.Clear();
    }
}