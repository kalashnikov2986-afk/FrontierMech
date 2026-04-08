using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class StealthFeedback : FeedbackBase
{
    //-----------------------------------
    // 配置
    //-----------------------------------
    [Header("Stealth Dissolve Settings")]
    [SerializeField]
    private float m_DurationIn = 1.0f;           // 进入隐身（溶解增强）时间

    [SerializeField]
    private float m_DurationOut = 1.0f;          // 退出隐身（溶解减弱）时间

    [SerializeField]
    private float m_MaxDissolveAmount = 1.0f;    // 最大溶解值

    [SerializeField]
    private string m_DissolvePropertyName = "_DissolveAmount";

    //-----------------------------------
    // 运行时状态
    //-----------------------------------
    private List<Renderer> m_Renderers = new List<Renderer>();
    private List<MaterialPropertyBlock> m_PropBlocks = new List<MaterialPropertyBlock>();
    private int m_DissolvePropertyID;

    private bool m_bDissolveIn = false;
    private bool m_bHold = false;
    private bool m_bDissolveOut = false;

    private float m_TotalDuration = 0.0f;
    private float m_HoldDuration = 0.0f;

    private UnitCore m_UnitCore;

    public override FeedbackType GetFeedbackType()
    {
        return FeedbackType.StealthFeedback;
    }

    //-----------------------------------
    // Start / Stop
    //-----------------------------------
    public override void StartFeedback()
    {
        if (m_bOnlyPlayerControlPlay && !m_FeedbackParams.m_bIsPlayerControl)
        {
            return;
        }
        if (m_bOnlyPlayerNotControlPlay && m_FeedbackParams.m_bIsPlayerControl)
        {
            return;
        }

        base.StartFeedback();

        InitPropertyID();
        EnsureUnitCore();
        EnsureRenderersFromDissolveOrUnit();

        // 计算总时间：优先使用 param 中的 Duration
        if (m_FeedbackParams != null && m_FeedbackParams.m_bDuration)
        {
            m_TotalDuration = m_FeedbackParams.m_Duration;
        }
        else
        {
            m_TotalDuration = m_Duration;
        }

        // 下限保护
        float minDuration = m_DurationIn + m_DurationOut;
        if (m_TotalDuration < minDuration)
        {
            m_TotalDuration = minDuration;
        }

        // Hold 阶段 = 总时长 - In - Out
        m_HoldDuration = Mathf.Max(0.0f, m_TotalDuration - m_DurationIn - m_DurationOut);

        // 状态机初始化
        m_bDissolveIn = true;
        m_bHold = false;
        m_bDissolveOut = false;

        // 从负值开始计时以处理 StartDelay
        m_TimeElapsed = -m_StartDelay;

        // 初始溶解为 0
        ApplyDissolve(0.0f);

        // 立刻跑一次，避免初帧错位
        UpdateFeedback(0.0f);
    }

    public override void StopFeedback()
    {
        base.StopFeedback();
        // 结束时强制显形
        if (m_UnitCore != null)
        {
            BasicSystem basicSystem = m_UnitCore.GetBasicSystem();
            if (basicSystem != null)
            {
                m_UnitCore.GetUnitVisualSystem().SetHighlight(GameConstants.HighlightState.InnerGlow, 0);
            }
        }

        // 重置溶解
        ApplyDissolve(0.0f);

        m_bDissolveIn = false;
        m_bHold = false;
        m_bDissolveOut = false;
    }

    //-----------------------------------
    // Update
    //-----------------------------------
    public override void UpdateFeedback(float dt)
    {
        m_TimeElapsed += dt;

        // 处理 StartDelay
        if (m_TimeElapsed < 0.0f)
        {
            return;
        }

        if (m_Renderers == null || m_Renderers.Count == 0)
        {
            return;
        }

        float t = m_TimeElapsed;

        // 阶段 1：溶解增强（进入隐身）
        if (m_bDissolveIn)
        {
            float dissolve = 0.0f;
            if (m_DurationIn > 0.0001f)
            {
                dissolve = Mathf.Clamp01(t / m_DurationIn) * m_MaxDissolveAmount;
            }
            ApplyDissolve(dissolve);

            if (t >= m_DurationIn)
            {
                m_bDissolveIn = false;
                if (m_HoldDuration > 0.0f)
                {
                    m_bHold = true;
                }
                else
                {
                    m_bDissolveOut = true;
                }
            }
        }
        // 阶段 2：保持隐身 + 高亮内发光抖动
        else if (m_bHold)
        {
            ApplyDissolve(m_MaxDissolveAmount);

            float holdTime = t - m_DurationIn;

            if (m_UnitCore != null)
            {
                BasicSystem basicSystem = m_UnitCore.GetBasicSystem();
                if (basicSystem != null)
                {
                    float glow = Mathf.Sin(holdTime * 5.0f) * 0.05f + 0.05f;
                    m_UnitCore.GetUnitVisualSystem().SetHighlight(GameConstants.HighlightState.InnerGlow, glow);
                }
            }

            if (holdTime >= m_HoldDuration)
            {
                m_bHold = false;
                m_bDissolveOut = true;
            }
        }
        // 阶段 3：溶解减弱（退出隐身）
        else if (m_bDissolveOut)
        {
            float outTime = t - m_DurationIn - m_HoldDuration;
            float dissolve = 0.0f;

            if (m_DurationOut > 0.0001f)
            {
                float ratio = Mathf.Clamp01(1.0f - outTime / m_DurationOut);
                dissolve = ratio * m_MaxDissolveAmount;
            }
            ApplyDissolve(dissolve);

            if (outTime >= m_DurationOut)
            {
                m_bDissolveOut = false;
                ApplyDissolve(0.0f);
                m_UnitCore.GetUnitVisualSystem().SetHighlight(GameConstants.HighlightState.InnerGlow, 0.0f);
            }
        }
    }

    //-----------------------------------
    // Helper
    //-----------------------------------
    private void InitPropertyID()
    {
        if (m_DissolvePropertyID == 0)
        {
            m_DissolvePropertyID = Shader.PropertyToID(m_DissolvePropertyName);
        }
    }

    private void EnsureUnitCore()
    {
        if (m_UnitCore == null)
        {
            m_UnitCore = Utility.FindComponentInParents<UnitCore>(transform, 15);
        }
    }

    /// <summary>
    /// 优先从同一单位的 DissolveFeedback 拿 Renderer 列表，
    /// 如果没有，就从 UnitCore 节点下所有 Renderer 收集。
    /// </summary>
    private void EnsureRenderersFromDissolveOrUnit()
    {
        m_Renderers.Clear();
        m_PropBlocks.Clear();

        // 先尝试从 UnitAttachment 的 DeadFeedback 中找到 DissolveFeedback
        if (m_UnitCore != null &&
            m_UnitCore.GetAttachment() != null &&
            m_UnitCore.GetAttachment().m_DeadFeedback != null)
        {
            FeedbackPlayer deadFeedback = m_UnitCore.GetAttachment().m_DeadFeedback;
            for (int i = 0; i < deadFeedback.m_Feedbacks.Count; i++)
            {
                FeedbackBase fb = deadFeedback.m_Feedbacks[i];
                if (fb == null)
                {
                    continue;
                }

                if (fb.GetFeedbackType() == FeedbackType.DissolveFeedback)
                {
                    DissolveFeedback dissolveFeedback = fb as DissolveFeedback;
                    if (dissolveFeedback != null)
                    {
                        List<Renderer> dissolveRenderers = dissolveFeedback.GetRenderers();
                        if (dissolveRenderers != null && dissolveRenderers.Count > 0)
                        {
                            for (int r = 0; r < dissolveRenderers.Count; r++)
                            {
                                Renderer renderer = dissolveRenderers[r];
                                if (renderer == null)
                                {
                                    continue;
                                }

                                m_Renderers.Add(renderer);

                                MaterialPropertyBlock block = new MaterialPropertyBlock();
                                renderer.GetPropertyBlock(block);
                                block.SetFloat(m_DissolvePropertyID, 0.0f);
                                renderer.SetPropertyBlock(block);
                                m_PropBlocks.Add(block);
                            }
                            // 用到就够了，跳出
                            if (m_Renderers.Count > 0)
                            {
                                return;
                            }
                        }
                    }
                }
            }
        }

        // 如果没有找到 DissolveFeedback 或没有 renderer，就直接从 UnitCore 下搜集
        if (m_UnitCore != null)
        {
            Renderer[] renderersInChildren = m_UnitCore.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderersInChildren.Length; i++)
            {
                Renderer renderer = renderersInChildren[i];
                if (renderer == null)
                {
                    continue;
                }

                m_Renderers.Add(renderer);

                MaterialPropertyBlock block = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(block);
                block.SetFloat(m_DissolvePropertyID, 0.0f);
                renderer.SetPropertyBlock(block);
                m_PropBlocks.Add(block);
            }
        }
        else
        {
            // 兜底：从当前物体下所有 Renderer
            Renderer[] renderersInChildren = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderersInChildren.Length; i++)
            {
                Renderer renderer = renderersInChildren[i];
                if (renderer == null)
                {
                    continue;
                }

                m_Renderers.Add(renderer);

                MaterialPropertyBlock block = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(block);
                block.SetFloat(m_DissolvePropertyID, 0.0f);
                renderer.SetPropertyBlock(block);
                m_PropBlocks.Add(block);
            }
        }
    }

    private void ApplyDissolve(float dissolveAmount)
    {
        if (m_Renderers == null || m_PropBlocks == null)
        {
            return;
        }

        int count = m_Renderers.Count;
        for (int i = 0; i < count; i++)
        {
            Renderer renderer = m_Renderers[i];
            if (renderer == null)
            {
                continue;
            }

            MaterialPropertyBlock block = m_PropBlocks[i];
            block.SetFloat(m_DissolvePropertyID, dissolveAmount);
            renderer.SetPropertyBlock(block);
        }
    }
}
