using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

public class ComicCutsceneDirector : MonoBehaviour
{
    [Header("Global")]
    public bool m_PlayOnStart = true;

    [Header("Pages (ordered)")]
    public List<ComicPage> m_Pages = new List<ComicPage>();

    public static ComicCutsceneDirector Instance { get; private set; }

    [Header("Manual Advance (Global)")]
    [Tooltip("点击后播放下一个 Cue / 翻页")]
    public bool m_EnableManualAdvance = true;

    [Header("Page FX")]
    public float m_PageGap = 0.2f;       // 翻页间的微小停顿（纯视觉）
    public GameObject m_PauseObject;     // “点击继续”提示

    [Header("Audio (shared source)")]
    public AudioSource m_GlobalAudioSource;
    private Tween m_AudioTween;

    [Header("Debug / Dev Options")]
    public int m_StartPageIndex = 0;
    public bool m_PlayFirstCueImmediately = true;   // 进入第一页后是否立刻播放第一个 Cue

    // 运行态
    private bool m_bInitialized = false;
    private int m_PageIndex = 0;
    private int m_CueIndex = -1;                    // -1 表示“尚未开始本页”
    private Sequence m_CurrentCueSeq;               // 正在播放的 Cue 动画
    private bool m_WaitingForAdvance = false;       // 当前是否等待点击继续

    void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        Initialize();
    }

    private void Initialize()
    {
        m_bInitialized = true;
    }

    void Start()
    {
        GameMain.Instance.RequestLockCursor(false, GameMain.LockLevel.Cutscene);
        if (m_PlayOnStart)
        {
            //GameMain.Instance.StartDelayedTimeCall(10.0f, () => 
            // 
                Play(); 
            //});
        }
    }

    void OnDestroy()
    {
        GameMain.Instance.RequestLockCursor(true, GameMain.LockLevel.Cutscene);
    }

    public void Play()
    {
        if (!m_bInitialized) Initialize();

        // 统一 Reset
        ResetAllCuesAndPages();

        m_PageIndex = Mathf.Clamp(m_StartPageIndex, 0, Mathf.Max(0, m_Pages.Count - 1));
        m_CueIndex = -1;
        m_WaitingForAdvance = false;
        TogglePauseHint(false);

        // 进入第一页
        ComicPage page = GetCurrentPage();
        if (page == null) return;

        page.PreparePageHidden(); // alpha=0, 不拦截
        page.EnterPage(() =>
        {
            if (m_PlayFirstCueImmediately)
                PlayNextCueInCurrentPage();
            else
            {
                // 等待玩家点击开始第一个 Cue
                m_WaitingForAdvance = true;
                TogglePauseHint(true);
            }
        });

        GlobalAudioManager.Instance.StopBGM(false);
    }

    public void Update()
    {
        if (!m_EnableManualAdvance) return;

        if (GlobalInputManager.Instance.m_LeftMouseButtonDown)
        {
            GlobalAudioManager.Instance.PlayAudioByName("ComSFX");
            Advance();
        }
            
    }

    /// <summary>点击：如果正在播 -> 快进到本 Cue 结束；如果已等待 -> 播放下一个 Cue/翻页；</summary>
    public void Advance()
    {
        if (!m_EnableManualAdvance) return;

        // 1) 播放中：先快进到当前 Cue 结束
        if (m_CurrentCueSeq != null && m_CurrentCueSeq.IsActive() && m_CurrentCueSeq.IsPlaying())
        {
            m_CurrentCueSeq.Complete(true);
            return;
        }

        // 2) 等待中：开始下一个
        if (m_WaitingForAdvance)
        {
            m_WaitingForAdvance = false;
            TogglePauseHint(false);

            // 继续下一个 Cue 或翻页
            PlayNextCueInCurrentPage();
        }
    }

    // —— 核心：按序播放下一个 Cue；若越界则退场本页并进入下一页 ——
    private void PlayNextCueInCurrentPage()
    {
        ComicPage page = GetCurrentPage();
        if (page == null) return;

        // 定位到下一个 Cue
        List<ComicCue> cues = page.GetCues();
        if (cues == null || cues.Count == 0)
        {
            // 空页：直接翻页
            ExitPageAndGotoNext();
            return;
        }

        // 还没开始过本页 -> 播放第一个
        if (m_CueIndex < 0) m_CueIndex = 0;
        else m_CueIndex++;

        // 本页播放完 -> 翻页
        if (m_CueIndex >= cues.Count)
        {
            ExitPageAndGotoNext();
            return;
        }

        // 播放当前 Cue
        ComicCue cue = cues[m_CueIndex];
        if (!cue)
        {
            // 跳过空引用
            PlayNextCueInCurrentPage();
            return;
        }

        // 设置“本 Cue 播完，进入等待点击”
        cue.PlayCue(seq =>
        {
            m_CurrentCueSeq = seq;
        },
        onCompleted: () =>
        {
            m_WaitingForAdvance = true;
            TogglePauseHint(true);
        });
    }

    private void ExitPageAndGotoNext()
    {
        ComicPage page = GetCurrentPage();
        if (page == null)
        {
            EndAll();
            return;
        }

        // 退出当前页，然后进入下一页
        page.ExitPage(() =>
        {
            DOVirtual.DelayedCall(m_PageGap, () =>
            {
                m_PageIndex++;
                m_CueIndex = -1;

                ComicPage next = GetCurrentPage();
                if (next == null)
                {
                    EndAll();
                    return;
                }

                next.PreparePageHidden();
                next.EnterPage(() =>
                {
                    // 进入新页后，直接播第一个 Cue（或等待点击，取决于你的偏好，这里直接播）
                    PlayNextCueInCurrentPage();
                });
            }).SetUpdate(UpdateType.Normal, false);
        });
    }

    private ComicPage GetCurrentPage()
    {
        if (m_Pages == null || m_PageIndex < 0 || m_PageIndex >= m_Pages.Count) return null;
        return m_Pages[m_PageIndex];
    }

    private void EndAll()
    {
        TogglePauseHint(false);
        // 这里可发送完成事件、解锁输入等
    }

    private void TogglePauseHint(bool on)
    {
        if (m_PauseObject) 
            m_PauseObject.SetActive(on);
    }

    private void ResetAllCuesAndPages()
    {
        foreach (ComicPage page in m_Pages)
        {
            if (!page) continue;
            page.CollectCuesIfNeeded();
            page.PreparePageHidden();
            foreach (ComicCue cue in page.m_Cues)
                if (cue) cue.ResetHidden();
        }
    }

    public void PlayCueAudio(AudioClip clip, float volume, float pitch, float fadeIn, float fadeOut)
    {
        if (!m_GlobalAudioSource || !clip) return;

        if (m_AudioTween != null && m_AudioTween.IsActive())
        {
            m_AudioTween.Kill();
            m_AudioTween = null;
        }
        if (m_GlobalAudioSource.isPlaying)
            m_GlobalAudioSource.Stop();

        m_GlobalAudioSource.clip = clip;
        m_GlobalAudioSource.volume = 0f;
        m_GlobalAudioSource.pitch = pitch;
        m_GlobalAudioSource.Play();

        if (fadeIn > 0f)
            m_AudioTween = DOTween.To(() => m_GlobalAudioSource.volume, v => m_GlobalAudioSource.volume = v, volume, fadeIn)
                                  .SetEase(Ease.Linear).SetUpdate(UpdateType.Normal, false);
        else
            m_GlobalAudioSource.volume = volume;

        float clipLen = clip.length;
        float effectiveFadeOut = fadeOut > 0f ? fadeOut : 0.08f;
        float fadeOutStart = Mathf.Max(0f, clipLen - effectiveFadeOut);

        DOVirtual.DelayedCall(fadeOutStart, () =>
        {
            if (!m_GlobalAudioSource) return;
            if (m_AudioTween != null && m_AudioTween.IsActive()) m_AudioTween.Kill();
            m_AudioTween = DOTween.To(() => m_GlobalAudioSource.volume, v => m_GlobalAudioSource.volume = v, 0f, effectiveFadeOut)
                                  .SetEase(Ease.Linear)
                                  .SetUpdate(UpdateType.Normal, false)
                                  .OnComplete(() => m_GlobalAudioSource.Stop());
        }).SetUpdate(UpdateType.Normal, false);
    }
}
