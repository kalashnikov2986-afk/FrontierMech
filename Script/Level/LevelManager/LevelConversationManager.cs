//-----------------------------------
// LevelConversationManager（顺序播放版）
// - 单实例：仅管理一个 ConversationPanel
// - 不使用绝对时间轴 / 不支持多人重叠
// - 一行播完 -> 等待(全局gap vs 行内wait取最大) -> 下一行
//-----------------------------------
using System;
using System.Collections.Generic;
using UnityEngine;

public class LevelConversationManager : MonoBehaviour
{
    public static LevelConversationManager Instance { get; private set; }
    public event Action m_OnConversationEnded;
    private enum PlayState
    {
        None = 0,
        PlayingLine,
        WaitingGap
    }

    [Header("Single Conversation View")]
    [SerializeField] private ConversationPanel m_Panel;

    [Header("Playback Settings")]
    [SerializeField] private bool m_UseTypewriter = true;
    [SerializeField] private float m_MinLineSeconds = 1.2f;
    [SerializeField] private float m_DefaultInterLineGap = 0.2f;

    // 运行态
    private List<DialogLine> m_Dialogs;
    private int m_Index;
    private bool m_Running;

    private PlayState m_State = PlayState.None;
    private float m_StateRemainSeconds = 0f;
    private DialogLine m_CurrentLine;
    [Header("Conversation SFX (Fixed Rule)")]
    private const string SFX_CONV_START = "SFX_CONV_START";
    private const string SFX_LINE_START = "SFX_LINE_START";   // PlayingLine 音效（换人/新消息提示）
    private const string SFX_CONV_END = "SFX_CONV_END";
    // 避免开场叠音：第一行不播 line sfx
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (m_Panel != null)
        {
            m_Panel.HideFade(0.2f);
        }
    }
    public bool IsRunning()
    {
        return m_Running;
    }
    //-----------------------------------
    // 启动对话：传入 ConversationAsset（推荐）
    //-----------------------------------
    public bool StartConversation(DataAssetConversation asset)
    {
        if (asset == null)
        {
            Debug.LogWarning("[Conversation] StartConversation: asset == null");
            return false;
        }

        Conversation conversation = asset.m_ConversationData;
        StartConversation(conversation);
        PlayConversationSfx(SFX_CONV_START);
        return true;
    }
    public bool StartConversationByKey(string key)
    {
        DataAssetConversation asset = GlobalStaticDataManager.Instance.m_GlobalConversationDatabase.GetByGuid(key);
        if (asset == null)
        {
            Debug.LogWarning("[Conversation] 未找到 ConversationAsset，key=" + key);
            return false;
        }

        StartConversation(asset);
        return true;
    }

    //-----------------------------------
    // 启动对话：传入 Conversation
    //-----------------------------------
    public void StartConversation(Conversation conversation)
    {
        if (conversation == null || conversation.m_DialogLines == null || conversation.m_DialogLines.Count == 0)
        {
            Debug.LogWarning("[Conversation] 无有效 Conversation 或无对话内容。");
            return;
        }

        if (m_Running)
        {
            Debug.LogWarning("[Conversation] 已有会话在进行，忽略新的 Start。");
            return;
        }

        m_Dialogs = new List<DialogLine>(conversation.m_DialogLines);

        m_Index = 0;
        m_Running = true;
        m_State = PlayState.None;
        m_StateRemainSeconds = 0f;
        m_CurrentLine = null;

        if (m_Panel != null)
        {
            m_Panel.Clear();
            m_Panel.ShowFade(0.2f);
        }

        // 立即播放第一句
        PlayNextLineOrEnd();
    }

    //-----------------------------------
    // 强制停止
    //-----------------------------------
    public void StopAllConversations()
    {
        m_Running = false;

        if (m_Dialogs != null)
        {
            m_Dialogs.Clear();
        }

        m_State = PlayState.None;
        m_StateRemainSeconds = 0f;
        m_CurrentLine = null;
        m_Index = 0;

        if (m_Panel != null)
        {
            m_Panel.Clear();
            m_Panel.HideFade(0.2f);
        }
        PlayConversationSfx(SFX_CONV_END);
        Action ended = m_OnConversationEnded;
        if (ended != null) ended();
    }

    private void Update()
    {
        if (!m_Running)
        {
            return;
        }

        if (GameMain.Instance != null && GameMain.Instance.IsPauseGame())
        {
            return;
        }

        if (m_State == PlayState.None)
        {
            return;
        }

        float dt = Time.deltaTime;
        if (dt <= 0f)
        {
            return;
        }

        m_StateRemainSeconds -= dt;
        if (m_StateRemainSeconds > 0f)
        {
            return;
        }

        // 当前状态结束
        if (m_State == PlayState.PlayingLine)
        {
            // 行播完 -> 进入等待 gap
            float gap = GetGapAfterLine(m_CurrentLine);
            if (gap > 0f)
            {
                m_State = PlayState.WaitingGap;
                m_StateRemainSeconds = gap;
                return;
            }

            // gap == 0 -> 直接下一行
            PlayNextLineOrEnd();
            return;
        }

        if (m_State == PlayState.WaitingGap)
        {
            // gap 等完 -> 下一行
            PlayNextLineOrEnd();
            return;
        }
    }

    //-----------------------------------
    // 播放下一行；如果没有下一行就结束
    //-----------------------------------
    private void PlayNextLineOrEnd()
    {
        if (m_Dialogs == null || m_Panel == null)
        {
            EndConversation();
            return;
        }

        while (m_Index < m_Dialogs.Count && m_Dialogs[m_Index] == null)
            m_Index++;

        if (m_Index >= m_Dialogs.Count)
        {
            EndConversation();
            return;
        }

        DialogLine line = m_Dialogs[m_Index];
        m_Index++;

        m_CurrentLine = line;

        m_Panel.ShowFade(0.2f);
        m_Panel.ShowLine(line, m_UseTypewriter);

        PlayConversationSfx(SFX_LINE_START);

        float lineSeconds = GetLineDurationSeconds(line);
        m_State = PlayState.PlayingLine;
        m_StateRemainSeconds = lineSeconds;
    }

    private float GetLineDurationSeconds(DialogLine line)
    {
        if (line == null)
        {
            return 0f;
        }

        float length = line.m_TimeLength;
        if (length <= 1e-3f)
        {
            length = m_MinLineSeconds;
        }
        else if (length < m_MinLineSeconds)
        {
            length = m_MinLineSeconds;
        }

        return length;
    }

    private float GetGapAfterLine(DialogLine line)
    {
        float lineWait = 0f;
        if (line != null)
        {
            // 需要你在 DialogLine 里加：public float m_WaitAfterSeconds;
            lineWait = line.m_WaitAfterSeconds;
        }

        float gap = Mathf.Max(m_DefaultInterLineGap, lineWait);
        if (gap < 0f)
        {
            gap = 0f;
        }
        return gap;
    }

    private void EndConversation()
    {
        m_Running = false;

        m_State = PlayState.None;
        m_StateRemainSeconds = 0f;
        m_CurrentLine = null;

        if (m_Panel != null)
        {
            m_Panel.Clear();
            m_Panel.HideFade(0.2f);
        }

        PlayConversationSfx(SFX_CONV_END);

        Action ended = m_OnConversationEnded;
        if (ended != null) ended();
    }
    private void PlayConversationSfx(string key)
    {
        if (string.IsNullOrEmpty(key)) return;
        GlobalAudioManager.Instance.PlayAudioByName(key, false);
    }
}
