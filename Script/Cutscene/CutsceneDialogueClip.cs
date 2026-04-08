using UnityEngine;

[System.Serializable]
public class CutsceneDialogueClip
{
    [TextArea(1, 4)]
    public string subtitle;

    public AudioClip voiceClip;

    public float delayAfterLast;  // 上一条之后延迟多久播放本条（相对时间）
    public float duration;        // 字幕显示多久
}