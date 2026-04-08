//-----------------------------------
// ScreenEffectPanel
//-----------------------------------
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// ScreenEffectPanel
// - 管理屏幕叠加效果：一次性 / 循环 / RefCount / 淡入淡出
// - 使用 Time.unscaledDeltaTime（不受HitStop/TimeScale影响）
// - 颜色/透明度以乘法方式应用：final = base * feedback
//-----------------------------------
public class ScreenEffectPanel : GenericPanelBase
{
    //-----------------------------------
    // 常量
    //-----------------------------------
    private const float k_Epsilon = 0.0001f;

    //-----------------------------------
    // Items
    //-----------------------------------
    [Header("Items")]
    [SerializeField] private ScreenEffectItem m_SkillEffectItem;
    [SerializeField] private ScreenEffectItem m_UltimateEffectItem;
    [SerializeField] private ScreenEffectItem m_PossitiveBuffItem;
    [SerializeField] private ScreenEffectItem m_NegativeBuffItem;
    [SerializeField] private ScreenEffectItem m_BadEffect;
    //-----------------------------------
    // 运行时
    //-----------------------------------
    private class EffectRuntime
    {
        public ScreenEffectItem m_Item;

        // Once
        public bool m_bOncePlaying = false;
        public float m_OnceTimer = 0f;
        public float m_OnceDuration = 0f; // <=0 表示无限（只淡入不淡出，直到 ForceStop）
        public float m_FadeIn = 0.06f;
        public float m_FadeOut = 0.12f;
        public float m_TargetAlpha = 0.25f;
        public Color m_Color = Color.white;

        // Loop (RefCount)
        public bool m_bLoopActive = false;
        public int m_LoopRefCount = 0;

        // Alpha Factor (0~1, as multiplier)
        public float m_Alpha = 0f;

        public void ResetOnce(float duration, float fadeIn, float fadeOut, float targetAlpha, Color color)
        {
            m_bOncePlaying = true;
            m_OnceTimer = 0f;

            m_OnceDuration = duration;
            m_FadeIn = Mathf.Max(0f, fadeIn);
            m_FadeOut = Mathf.Max(0f, fadeOut);
            m_TargetAlpha = Mathf.Clamp01(targetAlpha);
            m_Color = color;
        }
    }

    private Dictionary<ScreenEffectType, EffectRuntime> m_RuntimeMap;

    //-----------------------------------
    //
    //-----------------------------------
    protected override void Awake()
    {
        base.Awake();
        BuildRuntimes();
        ForceHideAll();
    }

    private void BuildRuntimes()
    {
        if (m_RuntimeMap == null)
            m_RuntimeMap = new Dictionary<ScreenEffectType, EffectRuntime>();
        else
            m_RuntimeMap.Clear();

        AddRuntime(ScreenEffectType.Skill, m_SkillEffectItem);
        AddRuntime(ScreenEffectType.Ultimate, m_UltimateEffectItem);
        AddRuntime(ScreenEffectType.PositiveBuff, m_PossitiveBuffItem);
        AddRuntime(ScreenEffectType.NegativeBuff, m_NegativeBuffItem);
        AddRuntime(ScreenEffectType.Bad, m_BadEffect);
    }

    private void AddRuntime(ScreenEffectType type, ScreenEffectItem item)
    {
        EffectRuntime rt = new EffectRuntime();
        rt.m_Item = item;
        rt.m_Alpha = 0f;
        rt.m_bOncePlaying = false;
        rt.m_bLoopActive = false;
        rt.m_LoopRefCount = 0;

        if (rt.m_Item != null)
            rt.m_Item.ForceHide();

        m_RuntimeMap.Add(type, rt);
    }

    private EffectRuntime GetRT(ScreenEffectType type)
    {
        if (m_RuntimeMap == null)
            return null;

        EffectRuntime rt;
        if (m_RuntimeMap.TryGetValue(type, out rt))
            return rt;

        return null;
    }

    //-----------------------------------
    // API: One Shot
    //-----------------------------------
    public void PlayOnce(ScreenEffectType type, float duration, float fadeIn, float fadeOut, float targetAlpha, Color color)
    {
        EffectRuntime rt = GetRT(type);
        if (rt == null || rt.m_Item == null)
            return;

        // 如果 loop 正在驱动同一层，按你的原逻辑：loop优先，忽略once
        if (rt.m_bLoopActive && rt.m_LoopRefCount > 0)
            return;

        rt.m_Color = color;
        rt.m_Alpha = 0f; // 从0开始淡入
        rt.ResetOnce(duration, fadeIn, fadeOut, targetAlpha, color);

        // 立即应用一次，避免“下一帧才出现”
        rt.m_Item.ApplyMul(rt.m_Color, rt.m_Alpha);
    }

    //-----------------------------------
    // API: Loop (RefCount)
    //-----------------------------------
    public void StartLoop(ScreenEffectType type, float fadeIn, float targetAlpha, Color color)
    {
        EffectRuntime rt = GetRT(type);
        if (rt == null || rt.m_Item == null)
            return;

        rt.m_LoopRefCount += 1;
        rt.m_LoopRefCount = Mathf.Max(0, rt.m_LoopRefCount);

        rt.m_Color = color;
        rt.m_FadeIn = Mathf.Max(0f, fadeIn);
        rt.m_TargetAlpha = Mathf.Clamp01(targetAlpha);

        // loop 打开时，once 让位（避免两套驱动抢同一张图）
        rt.m_bOncePlaying = false;
        rt.m_OnceTimer = 0f;

        rt.m_bLoopActive = true;

        // 若已经有残留alpha，就接着淡到目标；否则从0淡入
        if (rt.m_Alpha < k_Epsilon)
            rt.m_Alpha = 0f;

        rt.m_Item.ApplyMul(rt.m_Color, rt.m_Alpha);
    }

    public void StopLoop(ScreenEffectType type, float fadeOut)
    {
        EffectRuntime rt = GetRT(type);
        if (rt == null || rt.m_Item == null)
            return;

        rt.m_LoopRefCount -= 1;
        rt.m_LoopRefCount = Mathf.Max(0, rt.m_LoopRefCount);

        rt.m_FadeOut = Mathf.Max(0f, fadeOut);

        // RefCount 归零后，Update 中会淡出到 0，并关闭 loop
    }

    //-----------------------------------
    // API: Force Stop
    //-----------------------------------
    public void ForceStop(ScreenEffectType type)
    {
        EffectRuntime rt = GetRT(type);
        if (rt == null || rt.m_Item == null)
            return;

        rt.m_bOncePlaying = false;
        rt.m_bLoopActive = false;
        rt.m_LoopRefCount = 0;

        rt.m_Alpha = 0f;
        rt.m_Item.ForceHide();
    }

    public void ForceHideAll()
    {
        ForceStop(ScreenEffectType.Skill);
        ForceStop(ScreenEffectType.Ultimate);
        ForceStop(ScreenEffectType.PositiveBuff);
        ForceStop(ScreenEffectType.NegativeBuff);
    }

    //-----------------------------------
    //
    //-----------------------------------
    private void Update()
    {
        float dt = Time.unscaledDeltaTime;

        UpdateType(ScreenEffectType.Skill, dt);
        UpdateType(ScreenEffectType.Ultimate, dt);
        UpdateType(ScreenEffectType.PositiveBuff, dt);
        UpdateType(ScreenEffectType.NegativeBuff, dt);
    }

    private void UpdateType(ScreenEffectType type, float dt)
    {
        EffectRuntime rt = GetRT(type);
        if (rt == null || rt.m_Item == null)
            return;

        // Loop：RefCount > 0 => 淡到 target；RefCount==0 且 loopActive => 淡到0
        if (rt.m_bLoopActive)
        {
            float targetAlpha = 0f;
            float fadeTime = 0f;
            bool bShouldFadeOut = false;

            if (rt.m_LoopRefCount > 0)
            {
                targetAlpha = rt.m_TargetAlpha;
                fadeTime = rt.m_FadeIn;
            }
            else
            {
                targetAlpha = 0f;
                fadeTime = rt.m_FadeOut;
                bShouldFadeOut = true;
            }

            rt.m_Alpha = MoveAlpha(rt.m_Alpha, targetAlpha, fadeTime, dt);
            rt.m_Item.ApplyMul(rt.m_Color, rt.m_Alpha);

            if (bShouldFadeOut && rt.m_Alpha <= k_Epsilon)
            {
                rt.m_bLoopActive = false;
                rt.m_Item.ForceHide();
            }

            return;
        }

        // Once
        if (rt.m_bOncePlaying)
        {
            rt.m_OnceTimer += dt;

            // 淡入阶段：从0 -> targetAlpha，在 fadeIn 时间内完成
            if (rt.m_FadeIn > k_Epsilon && rt.m_OnceTimer <= rt.m_FadeIn)
            {
                rt.m_Alpha = MoveAlpha(rt.m_Alpha, rt.m_TargetAlpha, rt.m_FadeIn, dt);
                rt.m_Item.ApplyMul(rt.m_Color, rt.m_Alpha);
                return;
            }

            // 持续显示（duration<=0 表示无限：保持在targetAlpha）
            if (rt.m_OnceDuration <= 0f)
            {
                rt.m_Alpha = rt.m_TargetAlpha;
                rt.m_Item.ApplyMul(rt.m_Color, rt.m_Alpha);
                return;
            }

            if (rt.m_OnceTimer < rt.m_OnceDuration)
            {
                rt.m_Alpha = rt.m_TargetAlpha;
                rt.m_Item.ApplyMul(rt.m_Color, rt.m_Alpha);
                return;
            }

            // 淡出阶段：从当前 -> 0，在 fadeOut 时间内完成
            rt.m_Alpha = MoveAlpha(rt.m_Alpha, 0f, rt.m_FadeOut, dt);
            rt.m_Item.ApplyMul(rt.m_Color, rt.m_Alpha);

            if (rt.m_Alpha <= k_Epsilon)
            {
                rt.m_bOncePlaying = false;
                rt.m_Item.ForceHide();
            }

            return;
        }

        // Idle：确保隐藏
        if (rt.m_Alpha > k_Epsilon)
        {
            rt.m_Alpha = MoveAlpha(rt.m_Alpha, 0f, 0.08f, dt);
            rt.m_Item.ApplyMul(rt.m_Color, rt.m_Alpha);

            if (rt.m_Alpha <= k_Epsilon)
                rt.m_Item.ForceHide();
        }
    }

    private float MoveAlpha(float current, float target, float fadeTime, float dt)
    {
        if (fadeTime <= k_Epsilon)
            return target;

        float delta = Mathf.Abs(target - current);
        if (delta <= k_Epsilon)
            return target;

        // 确保 current -> target 在 fadeTime 内完成
        float maxDelta = (delta / fadeTime) * dt;
        float next = Mathf.MoveTowards(current, target, maxDelta);
        return next;
    }
}
