using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// ScaleCurveFeedback
// - 仅用【起始缩放 + AnimationCurve】计算缩放：scale = m_InitScale * curve(t)
// - 支持起始延迟、强度系数（只影响播放过程）、结束是否保留终值
//-----------------------------------
public class ScaleCurveFeedback : FeedbackBase
{
    [Header("Targets")]
    [SerializeField] private List<Transform> m_Transforms = new List<Transform>();

    [Header("Scale Settings")]
    [SerializeField] private AnimationCurve m_ScaleCurve = AnimationCurve.Linear(0f, 1f, 1f, 1f); // y=1 表示保持原始大小
    [SerializeField] private Vector3 m_InitScale = Vector3.one;
    [SerializeField] private bool m_KeepEnd = false;     // 结束后是否保持曲线末帧值（不叠加强度）

    private bool m_IsScaling = false;

    //-----------------------------------
    // 类型标识
    //-----------------------------------
    public override FeedbackType GetFeedbackType()
    {
        return FeedbackType.ScaleCurveFeedback;
    }

    //-----------------------------------
    // 开始播放
    //-----------------------------------
    public override void StartFeedback()
    {
        if (m_bOnlyPlayerControlPlay && !m_FeedbackParams.m_bIsPlayerControl) return;
        if (m_bOnlyPlayerNotControlPlay && m_FeedbackParams.m_bIsPlayerControl) return;

        base.StartFeedback();

        // 目标为空则直接返回
        if (m_Transforms == null || m_Transforms.Count == 0)
        {
            return;
        }

        // 持续时间 <= 0 的兜底：根据 KeepEnd 直接落位
        if (m_Duration <= 0f)
        {
            if (m_KeepEnd)
            {
                float endVal = SafeEvaluate(1f);
                ApplyScale(m_InitScale * endVal);
            }
            else
            {
                ApplyScale(m_InitScale);
            }
            return;
        }

        m_IsScaling = true;
        m_TimeElapsed = -m_StartDelay; // 负计时以兼容起始延迟
        UpdateFeedback(0f);            // 初始化一帧
    }

    //-----------------------------------
    // 停止播放（强制恢复初始缩放）
    //-----------------------------------
    public override void StopFeedback()
    {
        m_IsScaling = false;
        ResetScale(); // 强制回到初始；与 KeepEnd 无关（Stop 表示打断）
    }

    //-----------------------------------
    // 帧更新（由外部驱动）
    //-----------------------------------
    public override void UpdateFeedback(float dt)
    {
        if (!m_IsScaling) return;

        m_TimeElapsed += dt;
        if (m_TimeElapsed < 0f) return; // 等待起始延迟

        // 归一化时间并夹取 [0,1]
        float normalizedTime = (m_Duration > 0f) ? (m_TimeElapsed / m_Duration) : 1f;
        if (normalizedTime < 0f) normalizedTime = 0f;
        if (normalizedTime > 1f) normalizedTime = 1f;

        // 计算：起始缩放 × 曲线系数（可叠加强度，仅在播放过程中叠加）
        float curveValue = SafeEvaluate(normalizedTime);
        Vector3 currentScale = m_InitScale * curveValue;

        if (m_bUseIntensity)
        {
            float strength = m_FeedbackParams.m_Intensity * m_IntensityScale;
            currentScale = currentScale * strength;
        }

        ApplyScale(currentScale);

        // 到时收尾
        if (m_TimeElapsed >= m_Duration)
        {
            m_IsScaling = false;

            // KeepEnd：落在曲线末帧，不叠加强度（避免永久放大/缩小）
            if (m_KeepEnd)
            {
                float endValue = SafeEvaluate(1f);
                ApplyScale(m_InitScale * endValue);
            }
            else
            {
                ApplyScale(m_InitScale);
            }
        }
    }

    //-----------------------------------
    // 应用缩放到所有目标
    //-----------------------------------
    private void ApplyScale(Vector3 scale)
    {
        if (m_Transforms == null) return;

        for (int i = 0; i < m_Transforms.Count; i++)
        {
            Transform t = m_Transforms[i];
            if (t != null)
            {
                t.localScale = scale;
            }
        }
    }

    //-----------------------------------
    // 重置为起始缩放
    //-----------------------------------
    private void ResetScale()
    {
        ApplyScale(m_InitScale);
    }

    //-----------------------------------
    // 安全 Evaluate（空曲线时返回 1）
    //-----------------------------------
    private float SafeEvaluate(float t01)
    {
        if (m_ScaleCurve == null) return 1f;
        return m_ScaleCurve.Evaluate(t01);
    }
}
