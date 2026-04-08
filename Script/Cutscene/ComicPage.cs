using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

public enum PageEnterAnim { None, FadeIn }
public enum PageExitAnim { None, FadeOut }

[DisallowMultipleComponent]
public class ComicPage : MonoBehaviour
{
    [Header("Page FX")]
    public PageEnterAnim m_PageEnter = PageEnterAnim.FadeIn;
    public float m_PageEnterDuration = 0.25f;
    public Ease m_PageEnterEase = Ease.OutQuad;

    public PageExitAnim m_PageExit = PageExitAnim.FadeOut;
    public float m_PageExitDuration = 0.25f;
    public Ease m_PageExitEase = Ease.InQuad;

    [Header("Options")]
    [Tooltip("从子物体自动收集本页的 ComicCue")]
    public bool m_AutoCollectCues = true;

    [Tooltip("页内的 Cue 顺序（若自动收集，会在 Awake/Reset 时用层级顺序覆盖）")]
    public List<ComicCue> m_Cues = new List<ComicCue>();

    private CanvasGroup m_CG;

    void Awake()
    {
        m_CG = GetComponent<CanvasGroup>();
        if (!m_CG) m_CG = gameObject.AddComponent<CanvasGroup>();

        CollectCuesIfNeeded();
    }

    /// <summary>当需要时基于层级关系重新收集 Cue。</summary>
    public void CollectCuesIfNeeded()
    {
        if (!m_AutoCollectCues) return;
        m_Cues.Clear();
        GetComponentsInChildren(true, m_Cues);
        // 可按需要过滤掉自身挂载的 ComicCue（通常页面根节点不挂 Cue）
        // m_Cues.RemoveAll(c => c.gameObject == this.gameObject);
    }

    /// <summary>供 Director 查询页内 Cues。</summary>
    public List<ComicCue> GetCues() => m_Cues;

    /// <summary>进入页前，做成“可见=0，激活但不拦截”状态。</summary>
    public void PreparePageHidden()
    {
        if (!gameObject.activeSelf) gameObject.SetActive(true);
        m_CG.alpha = 0f;
        m_CG.blocksRaycasts = false;
        m_CG.interactable = false;

        // 同时把页内所有 Cue 重置为隐藏，避免首次渲染露痕
        foreach (ComicCue cue in m_Cues)
            if (cue) cue.ResetHidden();
    }

    /// <summary>页入场动画，结束后回调。</summary>
    public void EnterPage(System.Action onComplete)
    {
        switch (m_PageEnter)
        {
            case PageEnterAnim.None:
                m_CG.alpha = 1f;
                m_CG.blocksRaycasts = true;
                m_CG.interactable = true;
                onComplete?.Invoke();
                break;

            case PageEnterAnim.FadeIn:
                m_CG.alpha = 0f;
                m_CG.blocksRaycasts = false;
                m_CG.interactable = false;

                m_CG.DOFade(1f, m_PageEnterDuration)
                    .SetEase(m_PageEnterEase)
                    .SetUpdate(UpdateType.Normal, false)
                    .OnComplete(() =>
                    {
                        m_CG.blocksRaycasts = true;
                        m_CG.interactable = true;
                        onComplete?.Invoke();
                    });
                break;
        }
    }

    /// <summary>页退场动画，结束后回调（不主动禁用对象，交给 Director 控制以便复用）。</summary>
    public void ExitPage(System.Action onComplete)
    {
        switch (m_PageExit)
        {
            case PageExitAnim.None:
                onComplete?.Invoke();
                break;

            case PageExitAnim.FadeOut:
                m_CG.blocksRaycasts = false;
                m_CG.interactable = false;

                m_CG.DOFade(0f, m_PageExitDuration)
                    .SetEase(m_PageExitEase)
                    .SetUpdate(UpdateType.Normal, false)
                    .OnComplete(() =>
                    {
                        onComplete?.Invoke();
                    });
                break;
        }
    }

#if UNITY_EDITOR
    // 方便在编辑器里点 Reset 时马上看到自动收集效果
    void Reset()
    {
        m_CG = GetComponent<CanvasGroup>();
        if (!m_CG) m_CG = gameObject.AddComponent<CanvasGroup>();
        CollectCuesIfNeeded();
    }
#endif
}
