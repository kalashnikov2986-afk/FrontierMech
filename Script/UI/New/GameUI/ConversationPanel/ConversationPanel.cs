//-----------------------------------
// ConversationPanel（重构版）
// - 单一对话位：GenericDialog（名字+文本，本地化+打字机）
// - 单一头像位：GenericItemUI（仅负责图标；如需“说话放大”，用 Hover 通道）
//-----------------------------------
using UnityEngine;

public class ConversationPanel : GenericPanelBase
{
    [Header("Text (name + dialog)")]
    [SerializeField] private GenericDialog m_Dialog;

    [Header("Avatar (GenericItemUI)")]
    [SerializeField] private GenericItemUI m_Avatar;
    [SerializeField] private bool m_ScaleWhenSpeaking = false; // 通过 SetHover(true) 放大，不点亮高亮贴图
    [SerializeField] private bool m_ResetScaleOnClear = true;

    protected override void Awake()
    {
        base.Awake();
        HideInstant();
    }

    public void ShowLine(DialogLine line, bool useTypewriter = true)
    {
        if (line == null) return;

        // 每行开始先重置“说话状态”，避免残留
        if (m_Avatar != null && m_ResetScaleOnClear)
        {
            m_Avatar.SetHover(false);
        }

        // 头像 + 头像名（本地化）
        if (m_Avatar != null)
        {
            // 每行开始先重置“说话状态”，避免残留
            if (m_ResetScaleOnClear)
            {
                m_Avatar.SetHover(false);
            }

            if (line.m_NPCAsset != null)
            {
                // Icon
                if (line.m_NPCAsset.m_CombatPortrait != null)
                {
                    m_Avatar.SetIcon(line.m_NPCAsset.m_CombatPortrait);
                }
                else
                {
                    m_Avatar.SetIcon(null);
                }

                // Name (localized key)
                if (!string.IsNullOrEmpty(line.m_NPCAsset.m_NPCNameKey))
                {
                    m_Avatar.SetNameLocale(line.m_NPCAsset.m_NPCNameKey);
                }
                else
                {
                    //m_Avatar.ClearName();
                }

                if (m_ScaleWhenSpeaking)
                {
                    m_Avatar.SetHover(true);
                }
            }
            else
            {
                // 没 NPC：清空头像与名字
                m_Avatar.SetIcon(null);
                //m_Avatar.ClearName();
            }
        }

        // 名字 + 文本
        if (m_Dialog != null)
        {
            if (line.m_NPCAsset != null && !string.IsNullOrEmpty(line.m_NPCAsset.m_NPCNameKey))
                m_Dialog.SetNameLocale(line.m_NPCAsset.m_NPCNameKey);
            else
                m_Dialog.SetNamePlain(string.Empty);

            if (!string.IsNullOrEmpty(line.m_TextKey))
                m_Dialog.ShowLineByKey(line.m_TextKey, useTypewriter);
            else
                m_Dialog.ShowLinePlain(string.Empty, useTypewriter);
        }
    }

    public void Skip()
    {
        if (m_Dialog != null) m_Dialog.SkipTypewriter();
    }

    public void Clear()
    {
        if (m_Dialog != null) m_Dialog.Clear();

        if (m_Avatar != null)
        {
            if (m_ResetScaleOnClear) m_Avatar.SetHover(false);
            //m_Avatar.ClearName();
        }
    }
}
