using TMPro;
using UnityEngine;

public class UIPanelCommon : UIPanelBase
{
    [SerializeField]
    private GenericButton m_BackBtn;

    [SerializeField]
    private TextMeshProUGUI m_TitleText;

    public void ShowPanel(bool b)
    {
        if(b)
            m_GenericPanel.ShowFade(0.5f);
        else
            m_GenericPanel.HideFade(0.5f);
    }
    public void Bind(SystemUIManager.SubPanelEnum type, string titleText)
    {
        m_TitleText.text = titleText;
        if(type == SystemUIManager.SubPanelEnum.LobbyPanel)
        {
            m_BackBtn.m_OnSelect = () =>
            {
                SystemUIManager.Instance.ShowMain();
            };
        }
        else
        {
            m_BackBtn.m_OnSelect = () =>
            {
                SystemUIManager.Instance.ShowLobby();
            };
        }

    }
}
