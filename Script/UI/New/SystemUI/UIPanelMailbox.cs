using UnityEngine;

public class UIPanelMailbox : UIPanelBase
{
    [SerializeField] private MailboxPromptPanel m_MailboxPromptPanel;
    public void ShowPanel(bool b)
    {
        if(b)
        {
            m_GenericPanel.ShowFade(0.5f);
            m_MailboxPromptPanel.ShowClaim(GlobalProfileManager.Instance.ActiveProfile.m_Mailbox);
            SystemUIManager.Instance.m_CommonPanel.Bind(SystemUIManager.SubPanelEnum.MailboxPanel, "mailbox");
        }
        else
        {
            m_GenericPanel.HideFade(0.5f);
        }
    }
}
