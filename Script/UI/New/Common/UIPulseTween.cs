using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class UIPulseTween : MonoBehaviour
{
    //-----------------------------------
    // 参数区
    //-----------------------------------
    [Tooltip("目标 RectTransform，用于缩放效果")]
    public RectTransform m_TargetRect;

    [Tooltip("是否启用缩放效果")]
    public bool m_EnableScale = true;

    [Tooltip("缩放起始尺寸")]
    public Vector3 m_ScaleFrom = Vector3.one;

    [Tooltip("缩放结束尺寸")]
    public Vector3 m_ScaleTo = Vector3.one * 1.2f;

    [Tooltip("是否启用透明度 (alpha) 变化")]
    public bool m_EnableAlpha = false;

    [Tooltip("CanvasGroup 用于控制 alpha")]
    public CanvasGroup m_CanvasGroup;

    [Tooltip("alpha 起始值 (0～1)")]
    [Range(0f, 1f)]
    public float m_AlphaFrom = 1f;

    [Tooltip("alpha 结束值 (0～1)")]
    [Range(0f, 1f)]
    public float m_AlphaTo = 0f;

    [Tooltip("一个完整「From → To」所用时间（秒）")]
    public float m_Duration = 1f;

    [Tooltip("是否使用 “往返” (Yoyo) 循环。如果 false，则 From→To→重置→From…")]
    public bool m_UseYoyo = true;

    //-----------------------------------
    // 内部成员
    //-----------------------------------
    private Sequence m_Sequence;

    //-----------------------------------
    // 初始化
    //-----------------------------------
    private void Start()
    {
        if (m_TargetRect == null)
        {
            Debug.LogWarning($"{nameof(UIPulseTween)}: m_TargetRect is null, disabling component.");
            enabled = false;
            return;
        }

        // 设置起始值
        if (m_EnableScale)
        {
            m_TargetRect.localScale = m_ScaleFrom;
        }
        if (m_EnableAlpha && m_CanvasGroup != null)
        {
            m_CanvasGroup.alpha = m_AlphaFrom;
        }

        // 创建 Sequence
        m_Sequence = DOTween.Sequence();
        // 确保这个 Sequence 忽略 timeScale
        m_Sequence.SetUpdate(true); // <--- 关键

        // 缩放
        if (m_EnableScale)
        {
            Tweener scaleTween = m_TargetRect.DOScale(m_ScaleTo, m_Duration)
                                             .SetEase(Ease.Linear)
                                             .SetUpdate(true); // <--- 关键
            m_Sequence.Append(scaleTween);
        }

        // 透明度
        if (m_EnableAlpha)
        {
            if (m_CanvasGroup == null)
            {
                Debug.LogWarning($"{nameof(UIPulseTween)}: m_EnableAlpha is true but m_CanvasGroup is null; disabling alpha part.");
            }
            else
            {
                Tweener alphaTween = m_CanvasGroup.DOFade(m_AlphaTo, m_Duration)
                                                  .SetEase(Ease.Linear)
                                                  .SetUpdate(true); // <--- 关键
                if (m_EnableScale)
                {
                    m_Sequence.Join(alphaTween);
                }
                else
                {
                    m_Sequence.Append(alphaTween);
                }
            }
        }

        // 循环设定
        if (m_UseYoyo)
        {
            m_Sequence.SetLoops(-1, LoopType.Yoyo);
        }
        else
        {
            m_Sequence.SetLoops(-1, LoopType.Restart);
        }

        // 播放 (Sequence 会自动播放)
        m_Sequence.Play();
    }

    //-----------------------------------
    // 销毁清理
    //-----------------------------------
    private void OnDestroy()
    {
        if (m_Sequence != null && m_Sequence.IsActive())
        {
            m_Sequence.Kill();
        }
    }
}
