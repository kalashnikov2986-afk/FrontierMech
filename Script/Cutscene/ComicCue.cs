using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public enum CueEnterType
{
    None,
    FadeIn,
    SlideFromLeft,
    SlideFromRight,
    SlideFromTop,
    SlideFromBottom,
    PopIn,
    WipeInHorizontal,
    WipeInVertical
}

public enum InnerImageMotion
{
    None,
    MoveLeftToRight,
    MoveRightToLeft,
    MoveUp,
    MoveDown,
    ScaleTo
}

public enum AfterEnterEffect
{
    None,
    ShakePosHorizontal,
    ShakePosVertical,
    ShakeRotationZ,
    PunchPosHorizontal,
    PunchPosVertical,
    PunchRotationZ
}

[DisallowMultipleComponent]
public class ComicCue : MonoBehaviour
{
    public float m_Duration = 1.0f;

    [Header("入场方式")]
    public CueEnterType m_EnterType = CueEnterType.FadeIn;
    public float m_EnterDuration = 0.35f;
    public Ease m_EnterEase = Ease.OutQuad;

    [Header("入场选项")]
    public bool m_ResetOnAwake = true;
    public float m_SlidePixels = 180f;
    public bool m_AutoSetActive = true;

    [Header("入场后动画")]
    public AfterEnterEffect m_AfterEffect = AfterEnterEffect.None;
    public float m_AfterEffectDelay = 0f;
    public float m_AfterEffectDuration = 0.18f;
    public float m_AfterEffectStrength = 18f;
    public float m_AfterEffectRotStrength = 10f;
    public int m_AfterEffectVibrato = 18;
    public float m_AfterEffectRandomness = 90f;
    public bool m_AfterEffectFadeOut = true;
    public float m_AfterEffectElasticity = 1f;

    [Header("图片动画")]
    public Image m_Image;
    public InnerImageMotion m_ImageMotion = InnerImageMotion.None;
    public float m_ImageMotionDistance = 80f;
    public float m_ImageScaleTo = 1.1f;
    public bool m_ImageAnimStartAfterEnter = true;
    public float m_ImageAnimDelay = 0f;
    public Ease m_ImageAnimEase = Ease.InOutSine;

    [Header("音频（由父级 AudioSource 播放）")]
    public AudioClip m_AudioClip;
    public float m_AudioAt = 0f;
    public bool m_AudioAfterEnter = false;
    [Range(0f, 1f)] public float m_AudioVolume = 1f;
    public float m_AudioPitch = 1f;
    public float m_AudioFadeIn = 0.1f;
    public float m_AudioFadeOut = 0.1f;

    [Header("Bubbles")]
    public bool m_AutoCollectBubbles = true;
    public List<SpeechBubbleCue> m_Bubbles = new List<SpeechBubbleCue>();

    // 内部
    private RectTransform m_RT;
    private CanvasGroup m_CG;
    private Vector2 m_OriginalSize;
    private Sequence m_Seq;

    private RectTransform m_ImageRT;
    private Vector2 m_ImageOriginalPos;
    private Vector3 m_ImageOriginalScale = Vector3.one;

    void Awake()
    {
        m_RT = GetComponent<RectTransform>();
        m_CG = GetComponent<CanvasGroup>();
        if (!m_CG) m_CG = gameObject.AddComponent<CanvasGroup>();
        if (m_RT) m_OriginalSize = m_RT.sizeDelta;

        if (m_Image)
        {
            m_ImageRT = m_Image.rectTransform;
            m_ImageOriginalPos = m_ImageRT.anchoredPosition;
            m_ImageOriginalScale = m_ImageRT.localScale;
        }

        if (m_AutoCollectBubbles)
        {
            m_Bubbles.Clear();
            GetComponentsInChildren(true, m_Bubbles);
            m_Bubbles.RemoveAll(b => b.gameObject == this.gameObject);
        }

        //if (m_ResetOnAwake) ResetHidden();
    }

    public void ResetHidden()
    {
        if (m_CG) m_CG.alpha = 0f;
        if (m_RT)
        {
            //m_RT.localScale = Vector3.one;
            m_RT.sizeDelta = m_OriginalSize;
        }

        if (m_ImageRT)
        {
            m_ImageRT.anchoredPosition = m_ImageOriginalPos;
            m_ImageRT.localScale = m_ImageOriginalScale;
        }

        foreach (SpeechBubbleCue bubble in m_Bubbles)
            if (bubble) bubble.ResetHidden();
    }

    public void KillSequence()
    {
        if (m_Seq != null && m_Seq.IsActive()) m_Seq.Kill();
        m_Seq = null;
    }

    /// <summary>由 Director 逐个调用：从 0s 播放本 Cue，结束后回调 onCompleted。</summary>
    public void PlayCue(System.Action<Sequence> onBuilt, System.Action onCompleted)
    {
        KillSequence();
        if (m_AutoSetActive && !gameObject.activeSelf) gameObject.SetActive(true);

        m_Seq = DOTween.Sequence().SetUpdate(UpdateType.Normal, false);

        // —— 只有在“真正开始时”才设置初始可见状态，避免提前露痕迹 ——
        m_Seq.AppendCallback(() =>
        {
            //if (m_CG) m_CG.alpha = 0f;
            if (m_RT)
            {
                //m_RT.localScale = Vector3.one;
                //m_RT.sizeDelta = m_OriginalSize;
            }
            if (m_ImageRT)
            {
                //m_ImageRT.anchoredPosition = m_ImageOriginalPos;
                //m_ImageRT.localScale = m_ImageOriginalScale;
            }
        });

        // —— 入场 ——
        AppendEnterTween(m_Seq);

        // —— 入场后效果、内嵌图片动画、音频、气泡 ——
        AppendAfterEnterEffect(m_Seq);
        AppendAudioCue(m_Seq);
        AppendInnerImageMotion(m_Seq);

        foreach (SpeechBubbleCue bubble in m_Bubbles)
        {
            if (!bubble) continue;
            Sequence bubbleSeq = bubble.BuildSequence(0f).SetUpdate(UpdateType.Normal, false);
            m_Seq.Join(bubbleSeq);
        }

        // —— 到达本 Cue 结束 ——
        //m_Seq.AppendInterval(Mathf.Max(0f, m_Duration - m_EnterDuration)); // 保持总时长表达
        m_Seq.OnComplete(() => { onCompleted?.Invoke(); });

        onBuilt?.Invoke(m_Seq);
        m_Seq.Play();
    }

    private void AppendEnterTween(Sequence seq)
    {
        switch (m_EnterType)
        {
            case CueEnterType.None:
                if (m_CG) 
                    m_CG.alpha = 1f;
                break;

            case CueEnterType.FadeIn:
                if (m_CG) 
                    m_CG.alpha = 0f;
                seq.Append(m_CG.DOFade(1f, m_EnterDuration).SetEase(m_EnterEase));
                break;

            case CueEnterType.PopIn:
                //seq.AppendCallback(() =>
                //{
                if (m_CG) 
                    m_CG.alpha = 0f;
                if (m_RT) 
                    m_RT.localScale = Vector3.one * 0.85f;
                //});
                seq.Join(m_CG.DOFade(1f, m_EnterDuration).SetEase(m_EnterEase));
                if (m_RT) seq.Join(m_RT.DOScale(1f, m_EnterDuration).SetEase(m_EnterEase));
                break;

            case CueEnterType.SlideFromLeft: SlideIn(seq, new Vector2(-Mathf.Abs(m_SlidePixels), 0f)); break;
            case CueEnterType.SlideFromRight: SlideIn(seq, new Vector2(+Mathf.Abs(m_SlidePixels), 0f)); break;
            case CueEnterType.SlideFromTop: SlideIn(seq, new Vector2(0f, +Mathf.Abs(m_SlidePixels))); break;
            case CueEnterType.SlideFromBottom: SlideIn(seq, new Vector2(0f, -Mathf.Abs(m_SlidePixels))); break;

            case CueEnterType.WipeInHorizontal:
                if (m_RT)
                {
                    m_CG.alpha = 1f;
                    m_RT.sizeDelta = new Vector2(0f, m_OriginalSize.y);
                    seq.Append(m_RT.DOSizeDelta(m_OriginalSize, m_EnterDuration).SetEase(m_EnterEase));
                }
                else
                {
                    m_CG.alpha = 0f;
                    seq.Append(m_CG.DOFade(1f, m_EnterDuration).SetEase(m_EnterEase));
                }
                break;

            case CueEnterType.WipeInVertical:
                if (m_RT)
                {
                    m_CG.alpha = 1f;
                    m_RT.sizeDelta = new Vector2(m_OriginalSize.x, 0f);
                    seq.Append(m_RT.DOSizeDelta(m_OriginalSize, m_EnterDuration).SetEase(m_EnterEase));
                }
                else
                {
                    m_CG.alpha = 0f;
                    seq.Append(m_CG.DOFade(1f, m_EnterDuration).SetEase(m_EnterEase));
                }
                break;
        }
    }

    private void AppendAfterEnterEffect(Sequence host)
    {
        float start = Mathf.Max(0f, m_EnterDuration + Mathf.Max(0f, m_AfterEffectDelay));
        float remain = Mathf.Max(0f, m_Duration - start);
        if (m_AfterEffect == AfterEnterEffect.None || remain <= 1e-3f) return;

        float dur = Mathf.Min(m_AfterEffectDuration, remain);

        RectTransform rt = m_RT;
        Transform tr = (Transform)rt;
        Tween t = null;

        switch (m_AfterEffect)
        {
            case AfterEnterEffect.ShakePosHorizontal:
                if (rt) t = rt.DOShakeAnchorPos(dur, new Vector2(m_AfterEffectStrength, 0f),
                                                m_AfterEffectVibrato, m_AfterEffectRandomness,
                                                false, m_AfterEffectFadeOut);
                break;
            case AfterEnterEffect.ShakePosVertical:
                if (rt) t = rt.DOShakeAnchorPos(dur, new Vector2(0f, m_AfterEffectStrength),
                                                m_AfterEffectVibrato, m_AfterEffectRandomness,
                                                false, m_AfterEffectFadeOut);
                break;
            case AfterEnterEffect.ShakeRotationZ:
                if (tr) t = tr.DOShakeRotation(dur, new Vector3(0f, 0f, m_AfterEffectRotStrength),
                                               m_AfterEffectVibrato, m_AfterEffectRandomness,
                                               m_AfterEffectFadeOut);
                break;
            case AfterEnterEffect.PunchPosHorizontal:
                if (rt) t = rt.DOPunchAnchorPos(new Vector2(m_AfterEffectStrength, 0f),
                                                dur, m_AfterEffectVibrato, m_AfterEffectElasticity);
                break;
            case AfterEnterEffect.PunchPosVertical:
                if (rt) t = rt.DOPunchAnchorPos(new Vector2(0f, m_AfterEffectStrength),
                                                dur, m_AfterEffectVibrato, m_AfterEffectElasticity);
                break;
            case AfterEnterEffect.PunchRotationZ:
                if (tr) t = tr.DOPunchRotation(new Vector3(0f, 0f, m_AfterEffectRotStrength),
                                               dur, m_AfterEffectVibrato, m_AfterEffectElasticity);
                break;
        }

        if (t != null) host.Insert(start, t);
    }

    private void AppendAudioCue(Sequence host)
    {
        if (!m_AudioClip) return;

        float start = (m_AudioAfterEnter ? m_EnterDuration : 0f) + Mathf.Max(0f, m_AudioAt);
        if (start < 0f || start > m_Duration) return;

        float totalPlayable = Mathf.Min(m_AudioClip.length, m_Duration - start);
        if (totalPlayable <= 0f) return;

        host.InsertCallback(start, () =>
        {
            ComicCutsceneDirector director = GetComponentInParent<ComicCutsceneDirector>();
            if (!director) return;

            director.PlayCueAudio(
                m_AudioClip,
                m_AudioVolume,
                m_AudioPitch,
                m_AudioFadeIn,
                m_AudioFadeOut
            );
        });
    }

    private void AppendInnerImageMotion(Sequence host)
    {
        if (m_ImageMotion == InnerImageMotion.None || m_ImageRT == null)
            return;

        float start = (m_ImageAnimStartAfterEnter ? m_EnterDuration : 0f) + Mathf.Max(0f, m_ImageAnimDelay);
        float available = Mathf.Max(0f, m_Duration - start);
        if (available <= 1e-3f) return;

        Sequence imgSeq = DOTween.Sequence().SetUpdate(UpdateType.Normal, false);

        switch (m_ImageMotion)
        {
            case InnerImageMotion.MoveLeftToRight:
                {
                    Vector2 from = m_ImageOriginalPos;
                    Vector2 to = from + new Vector2(Mathf.Abs(m_ImageMotionDistance), 0f);
                    imgSeq.Append(m_ImageRT.DOAnchorPos(to, available).SetEase(m_ImageAnimEase));
                    break;
                }
            case InnerImageMotion.MoveRightToLeft:
                {
                    Vector2 from = m_ImageOriginalPos;
                    Vector2 to = from + new Vector2(-Mathf.Abs(m_ImageMotionDistance), 0f);
                    imgSeq.Append(m_ImageRT.DOAnchorPos(to, available).SetEase(m_ImageAnimEase));
                    break;
                }
            case InnerImageMotion.MoveUp:
                {
                    Vector2 from = m_ImageOriginalPos;
                    Vector2 to = from + new Vector2(0f, Mathf.Abs(m_ImageMotionDistance));
                    imgSeq.Append(m_ImageRT.DOAnchorPos(to, available).SetEase(m_ImageAnimEase));
                    break;
                }
            case InnerImageMotion.MoveDown:
                {
                    Vector2 from = m_ImageOriginalPos;
                    Vector2 to = from + new Vector2(0f, -Mathf.Abs(m_ImageMotionDistance));
                    imgSeq.Append(m_ImageRT.DOAnchorPos(to, available).SetEase(m_ImageAnimEase));
                    break;
                }
            case InnerImageMotion.ScaleTo:
                {
                    Vector3 from = m_ImageOriginalScale;
                    Vector3 to = from * Mathf.Max(0.0001f, m_ImageScaleTo);
                    imgSeq.Append(m_ImageRT.DOScale(to, available).SetEase(m_ImageAnimEase));
                    break;
                }
        }

        host.Insert(start, imgSeq);
    }

    private void SlideIn(Sequence seq, Vector2 offset)
    {
        if (!m_RT)
        {
            if (m_CG)
                m_CG.alpha = 0f;
            seq.Append(m_CG.DOFade(1f, m_EnterDuration).SetEase(m_EnterEase));
            return;
        }

        Vector2 target = m_RT.anchoredPosition;
        m_RT.anchoredPosition = target + offset;
        if (m_CG)
            m_CG.alpha = 0f;
        seq.Join(m_CG.DOFade(1f, m_EnterDuration).SetEase(m_EnterEase));
        seq.Join(m_RT.DOAnchorPos(m_RT.anchoredPosition - offset, m_EnterDuration).SetEase(m_EnterEase));
    }
}
