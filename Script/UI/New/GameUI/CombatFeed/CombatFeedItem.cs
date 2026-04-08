using System;
using TMPro;
using UnityEngine;

//-----------------------------------
// CombatFeedEntryUI
//-----------------------------------
public class CombatFeedItem : MonoBehaviour
{
    [SerializeField] private RectTransform root;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private TMP_Text messageText;

    public RectTransform RectTransform
    {
        get { return root; }
    }

    public CanvasGroup CanvasGroup
    {
        get { return canvasGroup; }
    }

    public UnitCore TargetId { get; private set; }
    public CombatFeedType Type { get; private set; }
    public int TotalAmount { get; private set; }
    public string Prefix { get; private set; }
    public Sprite Icon { get; private set; }
    public bool PlayBurstIcon { get; private set; }
    public bool IsCurrent { get; set; }
    public bool NoAmount { get; private set; }

    private enum MotionAnimType
    {
        None,
        Spawn,
        Shift,
    }

    private enum LifetimeState
    {
        None,
        Hold,
        Fade,
    }

    private MotionAnimType m_MotionAnimType = MotionAnimType.None;
    private bool m_MotionIgnoreTimeScale = true;
    private float m_MotionElapsed = 0.0f;
    private float m_MotionDuration = 0.0f;
    private Vector2 m_MotionStartPos;
    private Vector2 m_MotionTargetPos;
    private Vector3 m_MotionStartScale = Vector3.one;
    private Vector3 m_MotionTargetScale = Vector3.one;
    private float m_MotionStartAlpha = 1.0f;
    private float m_MotionTargetAlpha = 1.0f;
    private float m_MotionAlphaDuration = 0.0f;

    private LifetimeState m_LifetimeState = LifetimeState.None;
    private bool m_LifetimeIgnoreTimeScale = true;
    private float m_LifetimeTimer = 0.0f;
    private float m_LifetimeFadeDuration = 0.0f;
    private float m_LifetimeFadeStartAlpha = 1.0f;
    private Action<CombatFeedItem> m_LifetimeCompleteCallback;

    private bool m_IsTextPunchAnimating = false;
    private float m_TextPunchElapsed = 0.0f;
    private const float k_TextPunchDuration = 0.18f;
    private const float k_TextPunchAmplitude = 0.10f;
    private const float k_TextPunchOscillations = 3.0f;

    private void Update()
    {
        UpdateMotionAnimation();
        UpdateLifetime();
        UpdateTextPunch();
    }

    public void Setup(CombatFeedPayload payload)
    {
        TargetId = payload.m_TargetUnit;
        Type = payload.m_Type;
        TotalAmount = payload.m_Amount;
        Prefix = payload.m_Prefix;
        Icon = payload.m_Icon;
        PlayBurstIcon = payload.m_PlayBurstIcon;
        NoAmount = payload.m_NoAmount;

        RefreshText();
    }

    public bool CanAggregate(CombatFeedPayload payload)
    {
        return IsCurrent
               && payload.m_TargetUnit == TargetId
               && payload.m_Type == Type;
    }

    public void AddAmount(int amount)
    {
        TotalAmount += amount;
        RefreshText();

        StopTextPunch();
        messageText.rectTransform.localScale = Vector3.one;
        m_IsTextPunchAnimating = true;
        m_TextPunchElapsed = 0.0f;
    }

    public void PlaySpawn(Vector2 spawnPos, Vector2 targetPos, float duration, bool ignoreTimeScale)
    {
        StopLifetime();
        KillMotionTweens();

        root.anchoredPosition = spawnPos;
        root.localScale = Vector3.one * 0.92f;
        canvasGroup.alpha = 0.0f;

        m_MotionAnimType = MotionAnimType.Spawn;
        m_MotionIgnoreTimeScale = ignoreTimeScale;
        m_MotionElapsed = 0.0f;
        m_MotionDuration = Mathf.Max(0.0001f, duration);

        m_MotionStartPos = spawnPos;
        m_MotionTargetPos = targetPos;
        m_MotionStartScale = Vector3.one * 0.92f;
        m_MotionTargetScale = Vector3.one;
        m_MotionStartAlpha = 0.0f;
        m_MotionTargetAlpha = 1.0f;
        m_MotionAlphaDuration = Mathf.Max(0.0001f, duration * 0.90f);
    }

    public void PlayShift(Vector2 targetPos, float targetAlpha, float duration, bool ignoreTimeScale)
    {
        StopLifetime();
        KillMotionTweens();

        m_MotionAnimType = MotionAnimType.Shift;
        m_MotionIgnoreTimeScale = ignoreTimeScale;
        m_MotionElapsed = 0.0f;
        m_MotionDuration = Mathf.Max(0.0001f, duration);

        m_MotionStartPos = root.anchoredPosition;
        m_MotionTargetPos = targetPos;
        m_MotionStartScale = root.localScale;
        m_MotionTargetScale = Vector3.one;
        m_MotionStartAlpha = canvasGroup.alpha;
        m_MotionTargetAlpha = targetAlpha;
        m_MotionAlphaDuration = Mathf.Max(0.0001f, duration * 0.90f);
    }

    public void ArmLifetime(float hold, float fadeDuration, bool ignoreTimeScale, Action<CombatFeedItem> onComplete)
    {
        StopLifetime();

        m_LifetimeState = LifetimeState.Hold;
        m_LifetimeIgnoreTimeScale = ignoreTimeScale;
        m_LifetimeTimer = hold;
        m_LifetimeFadeDuration = Mathf.Max(0.0001f, fadeDuration);
        m_LifetimeFadeStartAlpha = canvasGroup.alpha;
        m_LifetimeCompleteCallback = onComplete;
    }

    public void StopLifetime()
    {
        m_LifetimeState = LifetimeState.None;
        m_LifetimeTimer = 0.0f;
        m_LifetimeFadeDuration = 0.0f;
        m_LifetimeFadeStartAlpha = canvasGroup.alpha;
        m_LifetimeCompleteCallback = null;
    }

    public void ForceFadeOut(float duration, bool ignoreTimeScale, Action<CombatFeedItem> onComplete)
    {
        StopLifetime();
        KillMotionTweens();

        m_LifetimeState = LifetimeState.Fade;
        m_LifetimeIgnoreTimeScale = ignoreTimeScale;
        m_LifetimeTimer = 0.0f;
        m_LifetimeFadeDuration = Mathf.Max(0.0001f, duration);
        m_LifetimeFadeStartAlpha = canvasGroup.alpha;
        m_LifetimeCompleteCallback = onComplete;
    }

    private void RefreshText()
    {
        if (NoAmount)
        {
            messageText.text = Prefix;
            return;
        }

        messageText.text = Prefix + "+" + TotalAmount.ToString();
    }

    private void KillMotionTweens()
    {
        m_MotionAnimType = MotionAnimType.None;
        m_MotionElapsed = 0.0f;
    }

    private void UpdateMotionAnimation()
    {
        if (m_MotionAnimType == MotionAnimType.None)
            return;

        float deltaTime = m_MotionIgnoreTimeScale ? Time.unscaledDeltaTime : Time.deltaTime;
        m_MotionElapsed += deltaTime;

        float moveT = Mathf.Clamp01(m_MotionElapsed / m_MotionDuration);
        float alphaT = Mathf.Clamp01(m_MotionElapsed / m_MotionAlphaDuration);

        float easedMoveT = EaseOutCubic(moveT);
        float easedScaleT = EaseOutBack(moveT);

        root.anchoredPosition = Vector2.LerpUnclamped(m_MotionStartPos, m_MotionTargetPos, easedMoveT);
        root.localScale = Vector3.LerpUnclamped(m_MotionStartScale, m_MotionTargetScale, easedScaleT);
        canvasGroup.alpha = Mathf.Lerp(m_MotionStartAlpha, m_MotionTargetAlpha, alphaT);

        if (moveT >= 1.0f && alphaT >= 1.0f)
        {
            root.anchoredPosition = m_MotionTargetPos;
            root.localScale = m_MotionTargetScale;
            canvasGroup.alpha = m_MotionTargetAlpha;

            m_MotionAnimType = MotionAnimType.None;
            m_MotionElapsed = 0.0f;
        }
    }

    private void UpdateLifetime()
    {
        if (m_LifetimeState == LifetimeState.None)
            return;

        float deltaTime = m_LifetimeIgnoreTimeScale ? Time.unscaledDeltaTime : Time.deltaTime;

        if (m_LifetimeState == LifetimeState.Hold)
        {
            m_LifetimeTimer -= deltaTime;
            if (m_LifetimeTimer > 0.0f)
                return;

            m_LifetimeState = LifetimeState.Fade;
            m_LifetimeTimer = 0.0f;
            m_LifetimeFadeStartAlpha = canvasGroup.alpha;
            return;
        }

        if (m_LifetimeState == LifetimeState.Fade)
        {
            m_LifetimeTimer += deltaTime;

            float t = Mathf.Clamp01(m_LifetimeTimer / m_LifetimeFadeDuration);
            canvasGroup.alpha = Mathf.Lerp(m_LifetimeFadeStartAlpha, 0.0f, t);

            if (t >= 1.0f)
            {
                Action<CombatFeedItem> callback = m_LifetimeCompleteCallback;

                m_LifetimeState = LifetimeState.None;
                m_LifetimeTimer = 0.0f;
                m_LifetimeCompleteCallback = null;

                callback?.Invoke(this);
            }
        }
    }

    private void UpdateTextPunch()
    {
        if (!m_IsTextPunchAnimating)
            return;

        m_TextPunchElapsed += Time.unscaledDeltaTime;

        float t = Mathf.Clamp01(m_TextPunchElapsed / k_TextPunchDuration);
        float decay = 1.0f - t;
        float punch = Mathf.Sin(t * Mathf.PI * k_TextPunchOscillations) * k_TextPunchAmplitude * decay;

        messageText.rectTransform.localScale = Vector3.one * (1.0f + punch);

        if (t >= 1.0f)
        {
            messageText.rectTransform.localScale = Vector3.one;
            m_IsTextPunchAnimating = false;
            m_TextPunchElapsed = 0.0f;
        }
    }

    private void StopTextPunch()
    {
        m_IsTextPunchAnimating = false;
        m_TextPunchElapsed = 0.0f;
        messageText.rectTransform.localScale = Vector3.one;
    }

    private float EaseOutCubic(float t)
    {
        float invT = 1.0f - t;
        return 1.0f - invT * invT * invT;
    }

    private float EaseOutBack(float t)
    {
        const float s = 1.70158f;
        float x = t - 1.0f;
        return 1.0f + (s + 1.0f) * x * x * x + s * x * x;
    }

    private void OnDestroy()
    {
        StopLifetime();
        KillMotionTweens();
        StopTextPunch();
    }
}