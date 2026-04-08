//-----------------------------------------------
// GenericDialog：纯文本对话位（无头像、无动画、无音频）
// - 名字：TextMeshProUGUI + LocalizeStringEvent（可选）
// - 文本：TextMeshProUGUI + LocalizeStringEvent（可选）
// - 打字机：自动检测：有空白 => 按“词/空白块”；无空白 => 按字符（字素簇）
//-----------------------------------------------
using System;
using System.Globalization;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Components;

public class GenericDialog : MonoBehaviour
{
    [Header("Name")]
    [SerializeField] private TextMeshProUGUI m_NameText;
    private LocalizeStringEvent m_NameLocale;

    [Header("Dialog Text")]
    [SerializeField] private TextMeshProUGUI m_DialogText;
    private LocalizeStringEvent m_DialogTextLocale;

    [Header("Typewriter")]
    [SerializeField] private bool m_EnableTypewriterByDefault = true;

    // 以前是 m_WordInterval；现在更准确叫 token interval（不改字段名也行）
    [SerializeField] private float m_WordInterval = 0.02f;

    // 自动检测：有空白按词块；无空白按字符
    [SerializeField] private bool m_AutoDetectTokenMode = true;

    // 运行态（打字机）
    private string m_FullText;
    private string[] m_Tokens;
    private int m_TokenIndex;
    private float m_Timer;
    private bool m_IsTyping;

    // 正则：把文本拆成 [非空白块] 或 [空白块]，以保留空格/换行
    private static readonly Regex s_TokenRegex = new Regex(@"\s+|[^\s]+", RegexOptions.Compiled);

    private void Awake()
    {
        if (m_NameText != null) m_NameText.text = string.Empty;
        if (m_NameLocale == null && m_NameText != null)
        {
            m_NameLocale = m_NameText.GetComponent<LocalizeStringEvent>();
        }

        if (m_DialogText != null) m_DialogText.text = string.Empty;
        if (m_DialogTextLocale == null && m_DialogText != null)
        {
            m_DialogTextLocale = m_DialogText.GetComponent<LocalizeStringEvent>();
        }
    }

    //-------------------------------------------
    // 名字设置（本地化/纯文本）
    //-------------------------------------------
    public void SetNameLocale(string nameKey)
    {
        if (m_NameLocale != null && !string.IsNullOrEmpty(nameKey))
        {
            m_NameLocale.StringReference.TableEntryReference = nameKey;
            m_NameLocale.RefreshString();
            if (m_NameText != null) m_NameText.text = string.Empty;
        }
        else if (m_NameText != null)
        {
            m_NameText.text = nameKey ?? string.Empty;
        }
    }

    public void SetNamePlain(string plainName)
    {
        if (m_NameText != null) m_NameText.text = plainName ?? string.Empty;
    }

    //-------------------------------------------
    // 文本设置（本地化/纯文本）
    //-------------------------------------------
    public void ShowLineByKey(string textKey, bool useTypewriter = true)
    {
        if (m_DialogText != null) m_DialogText.text = string.Empty;

        bool willType = useTypewriter && m_EnableTypewriterByDefault;
        m_IsTyping = willType;

        if (m_DialogTextLocale != null && !string.IsNullOrEmpty(textKey))
        {
            // 防止重复监听累积
            m_DialogTextLocale.OnUpdateString.RemoveListener(OnLocalizedTextUpdated);
            m_DialogTextLocale.OnUpdateString.AddListener(OnLocalizedTextUpdated);

            m_DialogTextLocale.StringReference.TableEntryReference = textKey;
            m_DialogTextLocale.RefreshString();
        }
        else
        {
            // 无本地化组件：直接当作纯文本
            ShowLinePlain(textKey, useTypewriter);
        }
    }

    public void ShowLinePlain(string text, bool useTypewriter = true)
    {
        if (m_DialogText == null) return;

        m_FullText = text ?? string.Empty;

        if (useTypewriter && m_EnableTypewriterByDefault)
        {
            m_Tokens = BuildTokens(m_FullText);
            m_TokenIndex = 0;
            m_Timer = 0f;
            m_IsTyping = true;
            m_DialogText.text = string.Empty;
        }
        else
        {
            m_DialogText.text = m_FullText;
            m_IsTyping = false;
            m_Tokens = null;
            m_TokenIndex = 0;
            m_Timer = 0f;
        }
    }

    //-------------------------------------------
    // 控制
    //-------------------------------------------
    public void SkipTypewriter()
    {
        if (!m_IsTyping || m_DialogText == null) return;

        m_DialogText.text = m_FullText ?? string.Empty;
        m_IsTyping = false;
    }

    public void Clear()
    {
        if (m_NameText != null) m_NameText.text = string.Empty;
        if (m_DialogText != null) m_DialogText.text = string.Empty;

        if (m_DialogTextLocale != null)
        {
            m_DialogTextLocale.OnUpdateString.RemoveListener(OnLocalizedTextUpdated);
        }

        m_FullText = string.Empty;
        m_IsTyping = false;
        m_Tokens = null;
        m_TokenIndex = 0;
        m_Timer = 0f;
    }

    public void SetWordInterval(float seconds)
    {
        m_WordInterval = Mathf.Max(0f, seconds);
    }

    private void Update()
    {
        if (!m_IsTyping || m_Tokens == null || m_DialogText == null) return;
        if (m_TokenIndex >= m_Tokens.Length) return;

        m_Timer += Time.deltaTime;
        if (m_Timer >= m_WordInterval)
        {
            m_DialogText.text += m_Tokens[m_TokenIndex];
            m_TokenIndex++;
            m_Timer = 0f;

            if (m_TokenIndex >= m_Tokens.Length)
            {
                m_IsTyping = false;
            }
        }
    }

    private void OnLocalizedTextUpdated(string localizedText)
    {
        if (m_DialogTextLocale != null)
        {
            m_DialogTextLocale.OnUpdateString.RemoveListener(OnLocalizedTextUpdated);
        }

        if (m_DialogText == null) return;

        m_FullText = localizedText ?? string.Empty;

        if (m_IsTyping)
        {
            m_Tokens = BuildTokens(m_FullText);
            m_TokenIndex = 0;
            m_Timer = 0f;
            m_DialogText.text = string.Empty;
        }
        else
        {
            m_DialogText.text = m_FullText;
        }
    }

    //-------------------------------------------
    // Tokenize（关键）：自动检测空白；无空白则按“字素簇”拆分
    //-------------------------------------------
    private string[] BuildTokens(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return Array.Empty<string>();
        }

        if (!m_AutoDetectTokenMode)
        {
            // 如果你以后想强制按“词块”，可在这里扩展
            return TokenizeByWhitespaceBlocks(text);
        }

        bool hasWhitespace = ContainsWhitespace(text);
        if (hasWhitespace)
        {
            return TokenizeByWhitespaceBlocks(text);
        }

        // 无空白：按“文本元素”（字素簇），比 char 更安全（emoji/组合字符不被拆坏）
        return TokenizeByTextElements(text);
    }

    private bool ContainsWhitespace(string text)
    {
        for (int i = 0; i < text.Length; i++)
        {
            if (char.IsWhiteSpace(text[i]))
            {
                return true;
            }
        }
        return false;
    }

    private string[] TokenizeByWhitespaceBlocks(string text)
    {
        MatchCollection matches = s_TokenRegex.Matches(text);
        if (matches == null || matches.Count == 0)
        {
            return new string[] { text };
        }

        string[] tokens = new string[matches.Count];
        for (int i = 0; i < matches.Count; i++)
        {
            tokens[i] = matches[i].Value;
        }
        return tokens;
    }

    private string[] TokenizeByTextElements(string text)
    {
        StringInfo info = new StringInfo(text);
        int count = info.LengthInTextElements;
        string[] tokens = new string[count];

        for (int i = 0; i < count; i++)
        {
            tokens[i] = info.SubstringByTextElements(i, 1);
        }
        return tokens;
    }
}
