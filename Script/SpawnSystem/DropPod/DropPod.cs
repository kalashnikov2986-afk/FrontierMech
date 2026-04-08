using UnityEngine;
using System;
using DG.Tweening;

public class DropPod : DropPodBase
{
    [Header("降落高度")]
    [SerializeField]
    protected float m_MinHeight = 10f;
    [SerializeField]
    protected float m_MaxHeight = 15f;

    [Header("降落时间")]
    [SerializeField]
    protected float m_MinFallDuration = 1.5f;
    [SerializeField]
    protected float m_MaxFallDuration = 2.5f;

    [Header("降落对象")]
    [SerializeField]
    private GameObject m_DropObject;

    private PerRendererConformHeightOffset m_PerRendererConformHeightOffset;

    private PerRendererConformHeightOffset GetConformHeightOffset()
    {
        if (m_PerRendererConformHeightOffset == null)
        {
            m_PerRendererConformHeightOffset = GetComponentInChildren<PerRendererConformHeightOffset>(true);
        }

        return m_PerRendererConformHeightOffset;
    }

    public override void StartDrop(Vector3 targetPosition, Vector3 dropDir, Action onLand, out float duration)
    {
        float delayStart = UnityEngine.Random.Range(m_StartDelayMin, m_StartDelayMax);
        duration = UnityEngine.Random.Range(m_MinFallDuration, m_MaxFallDuration);

        float iDuration = duration;
        duration = delayStart + duration;

        if (m_StartDelayMin == 0 && m_StartDelayMax == 0)
        {
            StartDropImmidiately(targetPosition, dropDir, onLand, iDuration);
        }
        else
        {
            GameMain.Instance.StartDelayedTimeCall(delayStart, () =>
            {
                StartDropImmidiately(targetPosition, dropDir, onLand, iDuration);
            });
        }
    }

    public void StartDropImmidiately(Vector3 targetPosition, Vector3 dropDir, Action onLand, float duration)
    {
        float durationT = 0.0f;
        if (m_MaxFallDuration > m_MinFallDuration)
        {
            durationT = Mathf.InverseLerp(m_MinFallDuration, m_MaxFallDuration, duration);
        }

        float height = Mathf.Lerp(m_MinHeight, m_MaxHeight, durationT);

        PerRendererConformHeightOffset conformHeightOffset = GetConformHeightOffset();
        if (conformHeightOffset != null)
        {
            conformHeightOffset.SetConformHeightOffsetValue(height);
        }

        m_OnLandCallback = onLand;

        Vector3 startPosition = targetPosition - dropDir.normalized * height;

        if (m_DropObject)
        {
            m_DropObject.transform.position = startPosition;
            m_DropObject.transform.rotation = Quaternion.LookRotation(-dropDir);
            m_DropObject.transform.DOMove(targetPosition, duration)
                .SetEase(Ease.InQuad)
                .OnComplete(() =>
                {
                    m_OnLandCallback?.Invoke();
                    m_OnLandFeedbackPlayer?.PlayFeedback(new FeedbackParam());

                    if (m_OnDestroyFeedbackPlayer != null)
                    {
                        if (m_DestroyDelayAfterLand > 0)
                        {
                            GameMain.Instance.StartDelayedTimeCall(m_DestroyDelayAfterLand, () =>
                            {
                                m_OnDestroyFeedbackPlayer?.PlayFeedback(new FeedbackParam(), () =>
                                {
                                    Destroy(gameObject, 0.1f);
                                });
                            });
                        }
                        else
                        {
                            m_OnDestroyFeedbackPlayer?.PlayFeedback(new FeedbackParam(), () =>
                            {
                                Destroy(gameObject, 0.1f);
                            });
                        }
                    }
                    else
                    {
                        Destroy(gameObject, m_DestroyDelayAfterLand);
                    }
                });

            m_OnCreateFeedbackPlayer?.PlayFeedback(new FeedbackParam());
        }
        else
        {
            m_OnCreateFeedbackPlayer?.PlayFeedback(new FeedbackParam());

            DOVirtual.DelayedCall(duration, () =>
            {
                m_OnLandCallback?.Invoke();
                m_OnLandFeedbackPlayer?.PlayFeedback(new FeedbackParam());

                if (m_OnDestroyFeedbackPlayer != null)
                {
                    if (m_DestroyDelayAfterLand > 0)
                    {
                        GameMain.Instance.StartDelayedTimeCall(m_DestroyDelayAfterLand, () =>
                        {
                            m_OnDestroyFeedbackPlayer?.PlayFeedback(new FeedbackParam(), () =>
                            {
                                Destroy(gameObject, 0.1f);
                            });
                        });
                    }
                    else
                    {
                        m_OnDestroyFeedbackPlayer?.PlayFeedback(new FeedbackParam(), () =>
                        {
                            Destroy(gameObject, 0.1f);
                        });
                    }
                }
                else
                {
                    Destroy(gameObject, m_DestroyDelayAfterLand);
                }
            });
        }
    }
}