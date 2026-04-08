//-----------------------------------
// ShieldFlash (Image Color Only)
// - 阶段0：初始化到 Stage1Color，alpha=AlphaStage0
// - 阶段1：alpha → AlphaStage1（颜色保持 Stage1Color）
// - 阶段2：颜色渐变 Stage1Color → Stage2Color（alpha 固定为 AlphaStage2）
// - 阶段3：alpha → AlphaStage3（颜色保持 Stage2Color）
// - 多次触发会打断当前播放
//-----------------------------------
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

[RequireComponent(typeof(Image))]
[AddComponentMenu("UI/Effects/Shield Flash (Image Color)")]
public class ScreenDamageFlasher : MonoBehaviour
{
    //-----------------------------------
    // 目标
    //-----------------------------------
    [SerializeField] private Image m_Image;

    //-----------------------------------
    // 颜色配置
    //-----------------------------------
    [Header("Colors")]
    [SerializeField] private Color m_Stage1Color = Color.white;  // 阶段1使用的颜色
    [SerializeField] private Color m_Stage2Color = Color.white;  // 阶段2目标颜色

    //-----------------------------------
    // Alpha（每阶段独立可配）
    //-----------------------------------
    [Header("Alpha by Stage")]
    [SerializeField, Range(0f, 1f)] private float m_AlphaStage0 = 0f; // 初始（阶段0）
    [SerializeField, Range(0f, 1f)] private float m_AlphaStage1 = 1f; // 阶段1结束的Alpha
    [SerializeField, Range(0f, 1f)] private float m_AlphaStage2 = 1f; // 阶段2期间Alpha
    [SerializeField, Range(0f, 1f)] private float m_AlphaStage3 = 0f; // 阶段3结束的Alpha

    //-----------------------------------
    // 时长
    //-----------------------------------
    [Header("Durations")]
    [SerializeField] private float m_RiseDuration = 0.10f; // 阶段1：alpha 过渡时间
    [SerializeField] private float m_ColorLerpTime = 0.10f; // 阶段2：颜色渐变时间
    [SerializeField] private float m_FallDuration = 0.00f; // 阶段3：alpha 过渡时间（0=瞬时）

    [SerializeField] private bool m_UseUnscaled = true;   // 是否忽略 TimeScale

    //-----------------------------------
    // 运行态
    //-----------------------------------
    private Sequence m_Seq;

    private void Reset()
    {
        m_Image = GetComponent<Image>();
    }

    private void Awake()
    {
        if (m_Image == null) m_Image = GetComponent<Image>();
        // 初始为阶段0
        SetColorWithAlpha(m_Stage1Color, m_AlphaStage0);
    }

    private void OnDisable()
    {
        if (!Application.isPlaying)
            return;     // 退出 Play / 关场景时别再动 DOTween
        KillSeq();
        // 复位到阶段0的透明
        SetColorWithAlpha(m_Stage1Color, m_AlphaStage0);
    }

    //-----------------------------------
    // 触发：播放一次
    //-----------------------------------
    public void PlayFlash()
    {
        if (m_Image == null) return;

        KillSeq();

        // 阶段0：初始化（颜色=Stage1Color，alpha=AlphaStage0）
        SetColorWithAlpha(m_Stage1Color, m_AlphaStage0);

        m_Seq = DOTween.Sequence();

        // 阶段1：alpha 过渡到 AlphaStage1（颜色保持 Stage1Color）
        if (m_RiseDuration > 0f)
        {
            float curA = m_AlphaStage0;
            m_Seq.Append(DOTween.To(() => curA, a =>
            {
                curA = a;
                SetColorWithAlpha(m_Stage1Color, curA);
            }, m_AlphaStage1, m_RiseDuration));
        }
        else
        {
            SetColorWithAlpha(m_Stage1Color, m_AlphaStage1);
        }

        // 阶段2：先把 alpha 固定成 AlphaStage2，再把颜色在 m_ColorLerpTime 内从 Stage1 → Stage2 渐变
        m_Seq.AppendCallback(() =>
        {
            // 保持 alpha 为阶段2的目标
            Color c = m_Image.color;
            c.a = m_AlphaStage2;
            c.r = m_Stage1Color.r; c.g = m_Stage1Color.g; c.b = m_Stage1Color.b; // 确保从 Stage1Color 起步
            m_Image.color = c;
        });

        if (m_ColorLerpTime > 0f)
        {
            // 用 DOTween.To 对 Color 做插值（手动 Lerp，避免分配 DOFade/DOColor 带来的材质副本问题）
            Color from = new Color(m_Stage1Color.r, m_Stage1Color.g, m_Stage1Color.b, m_AlphaStage2);
            Color to = new Color(m_Stage2Color.r, m_Stage2Color.g, m_Stage2Color.b, m_AlphaStage2);

            float t = 0f;
            m_Seq.Append(DOTween.To(() => t, v =>
            {
                t = v;
                Color lerped = Color.LerpUnclamped(from, to, t);
                m_Image.color = lerped; // alpha 始终为 AlphaStage2
            }, 1f, m_ColorLerpTime));
        }
        else
        {
            SetColorWithAlpha(m_Stage2Color, m_AlphaStage2);
        }

        // 阶段3：alpha 过渡到 AlphaStage3（颜色保持 Stage2Color）
        if (m_FallDuration > 0f)
        {
            float curA = m_AlphaStage2;
            m_Seq.Append(DOTween.To(() => curA, a =>
            {
                curA = a;
                SetColorWithAlpha(m_Stage2Color, curA);
            }, m_AlphaStage3, m_FallDuration));
        }
        else
        {
            SetColorWithAlpha(m_Stage2Color, m_AlphaStage3);
        }

        m_Seq.SetUpdate(m_UseUnscaled).SetAutoKill(true).Play();
    }

    //-----------------------------------
    // 工具
    //-----------------------------------
    private void KillSeq()
    {
        if (m_Seq != null && m_Seq.IsActive())
        {
            m_Seq.Kill(true);
            m_Seq = null;
        }
    }

    private void SetColorWithAlpha(Color rgb, float a01)
    {
        Color c = rgb;
        c.a = Mathf.Clamp01(a01);
        m_Image.color = c;
    }

    //-----------------------------------
    // 链式配置（可选）
    //-----------------------------------
    public ScreenDamageFlasher SetStage1Color(Color c) { m_Stage1Color = c; return this; }
    public ScreenDamageFlasher SetStage2Color(Color c) { m_Stage2Color = c; return this; }

    public ScreenDamageFlasher SetAlphaStage0(float a) { m_AlphaStage0 = Mathf.Clamp01(a); return this; }
    public ScreenDamageFlasher SetAlphaStage1(float a) { m_AlphaStage1 = Mathf.Clamp01(a); return this; }
    public ScreenDamageFlasher SetAlphaStage2(float a) { m_AlphaStage2 = Mathf.Clamp01(a); return this; }
    public ScreenDamageFlasher SetAlphaStage3(float a) { m_AlphaStage3 = Mathf.Clamp01(a); return this; }

    public ScreenDamageFlasher SetRise(float t) { m_RiseDuration = Mathf.Max(0f, t); return this; }
    public ScreenDamageFlasher SetColorLerp(float t) { m_ColorLerpTime = Mathf.Max(0f, t); return this; }
    public ScreenDamageFlasher SetFall(float t) { m_FallDuration = Mathf.Max(0f, t); return this; }
    public ScreenDamageFlasher SetUnscaled(bool b) { m_UseUnscaled = b; return this; }
}
