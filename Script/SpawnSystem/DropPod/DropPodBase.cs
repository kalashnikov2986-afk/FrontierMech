using UnityEngine;
using System;
//-----------------------------------
// 降落舱基类
//-----------------------------------
public abstract class DropPodBase : MonoBehaviour
{
    public enum DropBatchType
    {
        OnePodForAll,
        EachPodForEachUnit,
    }
    [Header("降落数量")]
    public DropBatchType m_DropBatchType = DropBatchType.EachPodForEachUnit;
    [Header("降落延迟")]
    [SerializeField]
    protected float m_StartDelayMin = 0;
    [SerializeField]
    protected float m_StartDelayMax = 0.5f;

    [SerializeField]
    [Header("生成后销毁延迟")]
    protected float m_DestroyDelayAfterLand = 1f; // Delay before destroying the object after landing
    [SerializeField]
    protected FeedbackPlayer m_OnCreateFeedbackPlayer;
    [SerializeField]
    protected FeedbackPlayer m_OnLandFeedbackPlayer;
    [SerializeField]
    protected FeedbackPlayer m_OnDestroyFeedbackPlayer;

    protected Action m_OnLandCallback;
    abstract public void StartDrop(Vector3 targetPosition, Vector3 dropDir, Action onLand, out float duration);
}