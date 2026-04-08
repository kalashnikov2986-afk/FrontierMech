using UnityEngine;
using UnityEngine.UI;

//-----------------------------------
// CrosshairHitIndicator
//-----------------------------------
public class CrosshairHitIndicator : MonoBehaviour
{
    [Header("UI Elements")]
    public CanvasGroup m_HitIndicatorCanvasGroup;

    [Header("Hit Cooldown (only for Hit)")]
    [Min(0f)] public float m_HitCooldown = 0.2f;
    private float m_NextHitAllowedTime = 0f;

    [Header("Hit RectTransforms (X shape 4 parts)")]
    public RectTransform m_TopLeftLine;
    public RectTransform m_TopRightLine;
    public RectTransform m_BottomLeftLine;
    public RectTransform m_BottomRightLine;

    [Header("Optional: color images")]
    public Image m_TopLeftImage;
    public Image m_TopRightImage;
    public Image m_BottomLeftImage;
    public Image m_BottomRightImage;

    [Header("Center (optional)")]
    public RectTransform m_CenterRect;

    [Header("Colors")]
    public Color m_HitColor = Color.white;
    public Color m_DeadColor = new Color(1f, 0.2f, 0.2f, 1f);

    [Header("Hit Timing (no move)")]
    [Min(0f)] public float m_HitFadeIn = 0.03f;
    [Min(0f)] public float m_HitHold = 0.08f;
    [Min(0f)] public float m_HitFadeOut = 0.12f;

    [Header("Dead Timing (move then fade out)")]
    [Min(0f)] public float m_DeadMoveDuration = 0.06f;
    [Min(0f)] public float m_DeadHoldAfterMove = 0.10f;
    [Min(0f)] public float m_DeadFadeOut = 0.18f;

    [Header("Dead Motion")]
    [Min(0f)] public float m_DeadMoveDistance = 14f;

    [Header("Update")]
    public bool m_IgnoreTimeScale = false;

    private enum IndicatorState
    {
        None,

        HitFadeIn,
        HitHold,
        HitFadeOut,

        DeadMove,
        DeadHold,
        DeadFadeOut
    }

    private IndicatorState m_State = IndicatorState.None;
    private float m_StateTimer = 0f;

    // 永久初始位置
    private Vector2 m_TL_Init;
    private Vector2 m_TR_Init;
    private Vector2 m_BL_Init;
    private Vector2 m_BR_Init;
    private bool m_HasInit;

    // Dead 动画起止位置
    private Vector2 m_TL_DeadStart;
    private Vector2 m_TR_DeadStart;
    private Vector2 m_BL_DeadStart;
    private Vector2 m_BR_DeadStart;

    private Vector2 m_TL_DeadEnd;
    private Vector2 m_TR_DeadEnd;
    private Vector2 m_BL_DeadEnd;
    private Vector2 m_BR_DeadEnd;

    //-----------------------------------
    // Unity
    //-----------------------------------
    private void Start()
    {
        CacheInitialPositionsOnce();
        ResetVisualImmediate();
    }

    private void Update()
    {
        if (m_State == IndicatorState.None)
        {
            return;
        }

        float dt = m_IgnoreTimeScale ? Time.unscaledDeltaTime : Time.deltaTime;
        m_StateTimer += dt;

        switch (m_State)
        {
            case IndicatorState.HitFadeIn:
                UpdateHitFadeIn();
                break;

            case IndicatorState.HitHold:
                UpdateHitHold();
                break;

            case IndicatorState.HitFadeOut:
                UpdateHitFadeOut();
                break;

            case IndicatorState.DeadMove:
                UpdateDeadMove();
                break;

            case IndicatorState.DeadHold:
                UpdateDeadHold();
                break;

            case IndicatorState.DeadFadeOut:
                UpdateDeadFadeOut();
                break;
        }
    }

    private void OnDisable()
    {
        StopAndReset();
    }

    //-----------------------------------
    // Public
    //-----------------------------------
    public void ShowHitIndicatorHit()
    {
        float now = m_IgnoreTimeScale ? Time.unscaledTime : Time.time;

        if (now < m_NextHitAllowedTime)
        {
            return;
        }

        GlobalAudioManager.Instance.PlayAudioByName("HitSFX");
        m_NextHitAllowedTime = now + m_HitCooldown;

        PlayHit(m_HitColor);
    }

    public void ShowHitIndicatorDead()
    {
        PlayDead(m_DeadColor);
        GlobalAudioManager.Instance.PlayAudioByName("KillSFX");
    }

    //-----------------------------------
    // Core
    //-----------------------------------
    private void PlayHit(Color color)
    {
        if (!EnsureValid())
        {
            return;
        }

        CacheInitialPositionsOnce();
        StopAndReset();

        ApplyColor(color);
        RestoreInitialPositions();

        m_HitIndicatorCanvasGroup.gameObject.SetActive(true);
        m_HitIndicatorCanvasGroup.alpha = 0f;

        EnterState(IndicatorState.HitFadeIn);
    }

    private void PlayDead(Color color)
    {
        if (!EnsureValid())
        {
            return;
        }

        CacheInitialPositionsOnce();
        StopAndReset();

        ApplyColor(color);
        RestoreInitialPositions();

        m_HitIndicatorCanvasGroup.gameObject.SetActive(true);
        m_HitIndicatorCanvasGroup.alpha = 1f;

        Vector2 center = GetCenterInParentSpace();

        Vector2 tlDir = SafeNorm(m_TL_Init - center);
        Vector2 trDir = SafeNorm(m_TR_Init - center);
        Vector2 blDir = SafeNorm(m_BL_Init - center);
        Vector2 brDir = SafeNorm(m_BR_Init - center);

        m_TL_DeadStart = m_TL_Init;
        m_TR_DeadStart = m_TR_Init;
        m_BL_DeadStart = m_BL_Init;
        m_BR_DeadStart = m_BR_Init;

        m_TL_DeadEnd = m_TL_Init + tlDir * m_DeadMoveDistance;
        m_TR_DeadEnd = m_TR_Init + trDir * m_DeadMoveDistance;
        m_BL_DeadEnd = m_BL_Init + blDir * m_DeadMoveDistance;
        m_BR_DeadEnd = m_BR_Init + brDir * m_DeadMoveDistance;

        EnterState(IndicatorState.DeadMove);
    }

    //-----------------------------------
    // Hit Updates
    //-----------------------------------
    private void UpdateHitFadeIn()
    {
        float t = GetPhase01(m_HitFadeIn);
        m_HitIndicatorCanvasGroup.alpha = Mathf.Lerp(0f, 1f, t);

        if (m_StateTimer >= m_HitFadeIn)
        {
            m_HitIndicatorCanvasGroup.alpha = 1f;

            if (m_HitHold > 0f)
            {
                EnterState(IndicatorState.HitHold);
            }
            else
            {
                EnterState(IndicatorState.HitFadeOut);
            }
        }
    }

    private void UpdateHitHold()
    {
        m_HitIndicatorCanvasGroup.alpha = 1f;

        if (m_StateTimer >= m_HitHold)
        {
            EnterState(IndicatorState.HitFadeOut);
        }
    }

    private void UpdateHitFadeOut()
    {
        float t = GetPhase01(m_HitFadeOut);
        m_HitIndicatorCanvasGroup.alpha = Mathf.Lerp(1f, 0f, t);

        if (m_StateTimer >= m_HitFadeOut)
        {
            DisableAndReset();
        }
    }

    //-----------------------------------
    // Dead Updates
    //-----------------------------------
    private void UpdateDeadMove()
    {
        float t = GetPhase01(m_DeadMoveDuration);
        float easedT = EaseOutQuad01(t);

        m_TopLeftLine.anchoredPosition = Vector2.LerpUnclamped(m_TL_DeadStart, m_TL_DeadEnd, easedT);
        m_TopRightLine.anchoredPosition = Vector2.LerpUnclamped(m_TR_DeadStart, m_TR_DeadEnd, easedT);
        m_BottomLeftLine.anchoredPosition = Vector2.LerpUnclamped(m_BL_DeadStart, m_BL_DeadEnd, easedT);
        m_BottomRightLine.anchoredPosition = Vector2.LerpUnclamped(m_BR_DeadStart, m_BR_DeadEnd, easedT);

        if (m_StateTimer >= m_DeadMoveDuration)
        {
            m_TopLeftLine.anchoredPosition = m_TL_DeadEnd;
            m_TopRightLine.anchoredPosition = m_TR_DeadEnd;
            m_BottomLeftLine.anchoredPosition = m_BL_DeadEnd;
            m_BottomRightLine.anchoredPosition = m_BR_DeadEnd;

            if (m_DeadHoldAfterMove > 0f)
            {
                EnterState(IndicatorState.DeadHold);
            }
            else
            {
                EnterState(IndicatorState.DeadFadeOut);
            }
        }
    }

    private void UpdateDeadHold()
    {
        m_HitIndicatorCanvasGroup.alpha = 1f;

        if (m_StateTimer >= m_DeadHoldAfterMove)
        {
            EnterState(IndicatorState.DeadFadeOut);
        }
    }

    private void UpdateDeadFadeOut()
    {
        float t = GetPhase01(m_DeadFadeOut);
        m_HitIndicatorCanvasGroup.alpha = Mathf.Lerp(1f, 0f, t);

        if (m_StateTimer >= m_DeadFadeOut)
        {
            DisableAndReset();
        }
    }

    //-----------------------------------
    // Init / Reset
    //-----------------------------------
    private void CacheInitialPositionsOnce()
    {
        if (m_HasInit)
        {
            return;
        }

        Canvas.ForceUpdateCanvases();

        m_TL_Init = m_TopLeftLine.anchoredPosition;
        m_TR_Init = m_TopRightLine.anchoredPosition;
        m_BL_Init = m_BottomLeftLine.anchoredPosition;
        m_BR_Init = m_BottomRightLine.anchoredPosition;

        m_HasInit = true;
    }

    private void RestoreInitialPositions()
    {
        m_TopLeftLine.anchoredPosition = m_TL_Init;
        m_TopRightLine.anchoredPosition = m_TR_Init;
        m_BottomLeftLine.anchoredPosition = m_BL_Init;
        m_BottomRightLine.anchoredPosition = m_BR_Init;
    }

    private void ResetVisualImmediate()
    {
        if (m_HitIndicatorCanvasGroup == null)
        {
            return;
        }

        m_HitIndicatorCanvasGroup.alpha = 0f;
        m_HitIndicatorCanvasGroup.gameObject.SetActive(false);

        if (m_HasInit)
        {
            RestoreInitialPositions();
        }

        m_State = IndicatorState.None;
        m_StateTimer = 0f;
    }

    private void DisableAndReset()
    {
        RestoreInitialPositions();
        m_HitIndicatorCanvasGroup.alpha = 0f;
        m_HitIndicatorCanvasGroup.gameObject.SetActive(false);

        m_State = IndicatorState.None;
        m_StateTimer = 0f;
    }

    private void StopAndReset()
    {
        m_State = IndicatorState.None;
        m_StateTimer = 0f;

        if (m_HasInit)
        {
            RestoreInitialPositions();
        }

        if (m_HitIndicatorCanvasGroup != null)
        {
            m_HitIndicatorCanvasGroup.alpha = 0f;
            m_HitIndicatorCanvasGroup.gameObject.SetActive(false);
        }
    }

    private void EnterState(IndicatorState state)
    {
        m_State = state;
        m_StateTimer = 0f;
    }

    //-----------------------------------
    // Helpers
    //-----------------------------------
    private float GetPhase01(float duration)
    {
        if (duration <= 0f)
        {
            return 1f;
        }

        return Mathf.Clamp01(m_StateTimer / duration);
    }

    private static float EaseOutQuad01(float t)
    {
        t = Mathf.Clamp01(t);
        return 1f - (1f - t) * (1f - t);
    }

    private Vector2 GetCenterInParentSpace()
    {
        if (m_CenterRect != null)
        {
            return m_CenterRect.anchoredPosition;
        }

        return Vector2.zero;
    }

    private static Vector2 SafeNorm(Vector2 v)
    {
        float sqr = v.sqrMagnitude;
        if (sqr < 0.0001f)
        {
            return Vector2.up;
        }

        return v / Mathf.Sqrt(sqr);
    }

    private void ApplyColor(Color c)
    {
        if (m_TopLeftImage != null) m_TopLeftImage.color = c;
        if (m_TopRightImage != null) m_TopRightImage.color = c;
        if (m_BottomLeftImage != null) m_BottomLeftImage.color = c;
        if (m_BottomRightImage != null) m_BottomRightImage.color = c;
    }

    private bool EnsureValid()
    {
        if (m_HitIndicatorCanvasGroup == null)
        {
            Debug.LogError("m_HitIndicatorCanvasGroup is null");
            return false;
        }

        if (m_TopLeftLine == null || m_TopRightLine == null || m_BottomLeftLine == null || m_BottomRightLine == null)
        {
            Debug.LogError("One or more line RectTransforms are null");
            return false;
        }

        return true;
    }
}