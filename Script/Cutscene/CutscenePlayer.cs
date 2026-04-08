using DG.Tweening;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

public class CutscenePlayer : MonoBehaviour
{
    public CutsceneLogic m_Logic = null;
    [Header("Image Track")]
    public List<CutsceneImageClip> m_ImageClips;

    [Header("Dialogue Track")]
    [SerializeField] private LocalizeStringEvent m_SubtitleTextLocale; // 说话者名称的本地化事件
    public TextMeshProUGUI m_SubtitleText;
    public GameObject m_SubtitleBG;

    public AudioSource m_VoiceSource;
    public List<CutsceneDialogueClip> m_DialogueClips;

    public AudioClip m_BGMClip;

    public float m_BGMDelay;
    public float m_VoiceDelay;

    [Header("Fade Overlay")]
    public Image m_FadeOverlay;

    private Sequence m_MainSequence;
    private Sequence m_SubtitleVoiceSequence;

    private void Start()
    {
        // 初始化隐藏所有图像对象
        foreach (CutsceneImageClip clip in m_ImageClips)
        {
            if (clip.imageObject != null)
                clip.imageObject.SetActive(false);
        }

        // 隐藏字幕
        // 设置说话者名称
        m_SubtitleTextLocale.StringReference.TableEntryReference = "None";

        m_SubtitleText.text = "";
        m_SubtitleBG.SetActive(false);

        // 设置 FadeOverlay 初始透明（但仍可保留在 UI 层）
        if (m_FadeOverlay != null)
            m_FadeOverlay.color = new Color(0, 0, 0, 0);

        PlayCutscene();
    }

    public void PlayCutscene()
    {
        m_MainSequence = DOTween.Sequence();
        m_SubtitleVoiceSequence = DOTween.Sequence();

        // BGM 延迟播放
        if (m_BGMClip != null)
        {
            m_MainSequence.AppendInterval(m_BGMDelay);
            m_MainSequence.AppendCallback(() =>
            {
                GlobalAudioManager.Instance.PlayBGMByClip(m_BGMClip);

            });
        }

        //图像动画
        foreach (CutsceneImageClip imageClip in m_ImageClips)
        {
            if (imageClip.skipThisClip)
                continue; //Skip if debug toggle is on

            m_MainSequence.AppendCallback(() =>
            {
                imageClip.imageObject.SetActive(true);

                RectTransform rt = imageClip.imageObject.GetComponent<RectTransform>();
                CanvasGroup cg = imageClip.imageObject.GetComponent<CanvasGroup>();

                cg.alpha = 0f;
                rt.anchoredPosition = imageClip.startPosition;
                rt.localScale = Vector3.one * imageClip.startScale;

                DOTween.To(() => cg.alpha, a => cg.alpha = a, 1f, imageClip.fadeInTime);
                rt.DOAnchorPos(imageClip.endPosition, imageClip.duration).SetEase(imageClip.moveEase);
                rt.DOScale(imageClip.endScale, imageClip.duration).SetEase(imageClip.moveEase);
            });

            m_MainSequence.AppendInterval(imageClip.duration);

            m_MainSequence.AppendCallback(() =>
            {
                CanvasGroup cg = imageClip.imageObject.GetComponent<CanvasGroup>();
                DOTween.To(() => cg.alpha, a => cg.alpha = a, 0f, imageClip.fadeOutTime)
                    .OnComplete(() =>
                    {
                        imageClip.imageObject.SetActive(false);
                    });
            });

            m_MainSequence.AppendInterval(imageClip.fadeOutTime);
        }

        m_SubtitleVoiceSequence = DOTween.Sequence();

        foreach (CutsceneDialogueClip diaClip in m_DialogueClips)
        {
            m_SubtitleVoiceSequence.AppendInterval(diaClip.delayAfterLast);

            m_SubtitleVoiceSequence.AppendCallback(() =>
            {
                m_SubtitleTextLocale.StringReference.TableEntryReference = diaClip.subtitle;
                //m_SubtitleText.text = diaClip.subtitle;
                m_SubtitleBG.SetActive(true);

                if (diaClip.voiceClip && m_VoiceSource)
                {
                    m_VoiceSource.Stop();
                    m_VoiceSource.clip = diaClip.voiceClip;
                    m_VoiceSource.Play();
                }
            });

            m_SubtitleVoiceSequence.AppendInterval(diaClip.duration);

            m_SubtitleVoiceSequence.AppendCallback(() =>
            {
                m_SubtitleTextLocale.StringReference.TableEntryReference = "None";
                m_SubtitleText.text = "";
                m_SubtitleBG.SetActive(false);
            });
        }

        // 最后统一回调
        float maxDuration = Mathf.Max(m_MainSequence.Duration(), m_SubtitleVoiceSequence.Duration());
        DOTween.Sequence()
            .AppendInterval(maxDuration)
            .AppendCallback(OnCutsceneFinished);
    }

    private void OnCutsceneFinished()
    {
        Debug.Log("Cutscene finished.");
        m_FadeOverlay.color = Color.black;
        m_Logic?.SkipToLoadout();
    }
}
