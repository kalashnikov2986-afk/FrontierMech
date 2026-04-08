using DG.Tweening;
using UnityEngine;

[System.Serializable]
public class CutsceneImageClip
{
    public GameObject imageObject;  // 场景中对应的 Image GameObject（含 RectTransform + CanvasGroup）

    public Vector2 startPosition;
    public Vector2 endPosition;

    public float startScale = 1f;
    public float endScale = 1f;

    public float duration = 3f;
    public float fadeInTime = 0.5f;
    public float fadeOutTime = 0.5f;

    public Ease moveEase = Ease.Linear;

    [Header("Debug Options")]
    public bool skipThisClip = false;
}