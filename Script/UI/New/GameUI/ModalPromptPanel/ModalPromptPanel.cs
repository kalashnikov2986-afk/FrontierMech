using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Localization.Components;

public class ModalPromptPanel : GenericPanelBase
{
    //-----------------------------------
    // 弱提示模态面板类（支持本地化提示文本）
    //-----------------------------------

    [Header("关闭按钮")]
    public Button m_ConfirmButton;

    private bool m_IsPaused = false;
    private Action m_OnCloseHint;

    [Header("Text Elements")]
    [SerializeField] private TextMeshProUGUI m_Text;
    [SerializeField] private LocalizeStringEvent m_TextLocale;

    //-----------------------------------
    // 面板初始化：监听关闭按钮点击事件
    //-----------------------------------
    protected override void Awake()
    {
        base.Awake();
        m_ConfirmButton.onClick.AddListener(OnConfirmClicked);
    }

    //-----------------------------------
    // 显示提示：设定本地化键、可选暂停游戏、回调关闭事件
    //-----------------------------------
    public void ShowHint(string localeKey, bool bPauseGame, Action onCloseHint)
    {
        if (bPauseGame)
        {
            GameMain.Instance.PauseGame(true);
        }
        m_IsPaused = bPauseGame;
        m_OnCloseHint = onCloseHint;

        GameMain.Instance.RequestLockCursor(false, GameMain.LockLevel.Hint);

        // 设置本地化键
        m_TextLocale.StringReference.TableEntryReference = localeKey;
        // 若直接使用原始 Text 字段也可以 fallback：
        // m_Text.text = LocalizationSettings.StringDatabase.GetLocalizedString(table, localeKey);

        gameObject.SetActive(true);
    }

    //-----------------------------------
    // 点击确认按钮后的处理：恢复游戏状态、执行关闭回调、隐藏面板
    //-----------------------------------
    private void OnConfirmClicked()
    {
        if (m_IsPaused)
        {
            GameMain.Instance.PauseGame(false);
        }
        m_OnCloseHint?.Invoke();
        m_OnCloseHint = null;

        GameMain.Instance.RequestLockCursor(true, GameMain.LockLevel.Hint);

        HidePanel();
    }

    //-----------------------------------
    // 隐藏当前面板（由基类或调用方实现或复写）
    //-----------------------------------
    private void HidePanel()
    {
        gameObject.SetActive(false);
    }
}
