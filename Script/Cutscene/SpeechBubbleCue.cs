using DG.Tweening;
using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public class SpeechBubbleCue : MonoBehaviour
{
    [Header("Timing (relative to Cue)")]
    public float m_StartTimeInCue = 0f;

    [Header("Enter")]
    public CueEnterType m_EnterType = CueEnterType.FadeIn;
    public float m_EnterDuration = 0.3f;
    public Ease m_EnterEase = Ease.OutQuad;
    //public bool m_UseUnscaledTime = false;
    public float m_SlidePixels = 120f;

    [Header("Typewriter")]
    public bool m_EnableTypewriter = false;
    public float m_CharsPerSecond = 30f;
    public TMP_Text m_Text;

    private RectTransform m_RT;
    private CanvasGroup m_CG;
    private Vector2 m_OriginalSize;
    private Sequence m_Seq;

    void Awake()
    {
        m_RT = GetComponent<RectTransform>();
        m_CG = GetComponent<CanvasGroup>();
        if (!m_CG) m_CG = gameObject.AddComponent<CanvasGroup>();
        if (!m_Text) m_Text = GetComponentInChildren<TMP_Text>(true);
        if (m_RT) m_OriginalSize = m_RT.sizeDelta;
    }

    public void ResetHidden()
    {
        // 不要再 SetActive(false)；否则当帧计数为 0，打字机无内容
        // gameObject.SetActive(false);

        // 用透明隐藏 + 禁交互（出现时再打开）
        m_CG.alpha = 0f;
        m_CG.blocksRaycasts = false;
        m_CG.interactable = false;

        if (m_RT)
        {
            //m_RT.localScale = Vector3.one;
            m_RT.sizeDelta = m_OriginalSize;
        }
        if (m_Text && m_EnableTypewriter)
        {
            m_Text.maxVisibleCharacters = 0;
        }
    }

    public Sequence BuildSequence(float cueAbsStart)
    {
        KillSequence();
        Sequence seq = DOTween.Sequence().SetUpdate(UpdateType.Normal, false);

        // 确保激活（若你别处曾关过）
        if (!gameObject.activeSelf) seq.AppendCallback(() => gameObject.SetActive(true));

        float absDelay = m_StartTimeInCue;  // 只做“相对 Cue”的延时
        //float absDelay = Mathf.Max(0f, cueAbsStart + m_StartTimeInCue);
        if (absDelay > 0f) seq.AppendInterval(absDelay);

        // 入场
        AppendEnterTween(seq);

        // 打字机（与入场同时 or 之后开始：看你需求，默认 Join 同时进行）
        if (m_EnableTypewriter && m_Text)
        {
            // 1) 先准备字符数（保持 Active + alpha=0 才能拿到）
            m_Text.ForceMeshUpdate(true, true);
            int total = m_Text.textInfo.characterCount;
            if (total <= 0) total = SafeCountVisibleChars(m_Text.text); // 去掉富文本标签的兜底
            if (total <= 0) total = 1; // 防止 0

            m_Text.maxVisibleCharacters = 0;
            float dur = (m_CharsPerSecond > 0f) ? total / m_CharsPerSecond : 0.0001f;

            // 2) 只做“相对 Cue”的延时（你之前我已提醒过，别叠加父延时）
            float relDelay = Mathf.Max(0f, m_StartTimeInCue);
            if (relDelay > 0f) seq.AppendInterval(relDelay);

            // 3) 创建打字机 tween（不再 ChangeEndValue）
            var typeTween = DOTween.To(
                () => m_Text.maxVisibleCharacters,
                v => m_Text.maxVisibleCharacters = v,
                total, dur
            ).SetEase(Ease.Linear)
             .SetUpdate(UpdateType.Normal, false);

            // 4) 和入场并行 or 串行：二选一
            // 并行（推荐）
            seq.Join(typeTween);
            // 若想入场后再打字：用 seq.Append(typeTween);
        }

        m_Seq = seq;
        return m_Seq;
    }

    private static int SafeCountVisibleChars(string s)
    {
        if (string.IsNullOrEmpty(s)) return 0;
        int count = 0;
        bool inTag = false;
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            if (c == '<') { inTag = true; continue; }
            if (c == '>' && inTag) { inTag = false; continue; }
            if (inTag) continue;
            count++;
        }
        return count;
    }

    private void AppendEnterTween(Sequence seq)
    {
        switch (m_EnterType)
        {
            case CueEnterType.FadeIn:
                m_CG.alpha = 0f;
                seq.Append(m_CG.DOFade(1f, m_EnterDuration).SetEase(m_EnterEase)
                    .OnComplete(() => { m_CG.blocksRaycasts = true; m_CG.interactable = true; }));
                break;

            case CueEnterType.PopIn:
                m_CG.alpha = 0f;
                if (m_RT) m_RT.localScale = Vector3.one * 0.85f;
                seq.Join(m_CG.DOFade(1f, m_EnterDuration).SetEase(m_EnterEase));
                if (m_RT) seq.Join(m_RT.DOScale(1f, m_EnterDuration).SetEase(m_EnterEase));
                seq.AppendCallback(() => { m_CG.blocksRaycasts = true; m_CG.interactable = true; });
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
                    seq.Append(m_RT.DOSizeDelta(m_OriginalSize, m_EnterDuration).SetEase(m_EnterEase)
                        .OnComplete(() => { m_CG.blocksRaycasts = true; m_CG.interactable = true; }));
                }
                else
                {
                    m_CG.alpha = 0f;
                    seq.Append(m_CG.DOFade(1f, m_EnterDuration).SetEase(m_EnterEase)
                        .OnComplete(() => { m_CG.blocksRaycasts = true; m_CG.interactable = true; }));
                }
                break;

            case CueEnterType.WipeInVertical:
                if (m_RT)
                {
                    m_CG.alpha = 1f;
                    m_RT.sizeDelta = new Vector2(m_OriginalSize.x, 0f);
                    seq.Append(m_RT.DOSizeDelta(m_OriginalSize, m_EnterDuration).SetEase(m_EnterEase)
                        .OnComplete(() => { m_CG.blocksRaycasts = true; m_CG.interactable = true; }));
                }
                else
                {
                    m_CG.alpha = 0f;
                    seq.Append(m_CG.DOFade(1f, m_EnterDuration).SetEase(m_EnterEase)
                        .OnComplete(() => { m_CG.blocksRaycasts = true; m_CG.interactable = true; }));
                }
                break;

            default:
                m_CG.alpha = 1f;
                m_CG.blocksRaycasts = true;
                m_CG.interactable = true;
                break;
        }
    }

    private void SlideIn(Sequence seq, Vector2 offset)
    {
        if (!m_RT)
        {
            m_CG.alpha = 0f;
            seq.Append(m_CG.DOFade(1f, m_EnterDuration).SetEase(m_EnterEase));
            return;
        }
        Vector2 target = m_RT.anchoredPosition;
        m_RT.anchoredPosition = target + offset;
        m_CG.alpha = 0f;
        seq.Join(m_CG.DOFade(1f, m_EnterDuration).SetEase(m_EnterEase));
        seq.Join(m_RT.DOAnchorPos(target, m_EnterDuration).SetEase(m_EnterEase));
        seq.AppendCallback(() => { m_CG.blocksRaycasts = true; m_CG.interactable = true; });
    }

    public void KillSequence()
    {
        if (m_Seq != null && m_Seq.IsActive()) m_Seq.Kill();
        m_Seq = null;
    }
}
