using System;
using UnityEngine;

public class UIPanelStorage : UIPanelBase
{
    public ItemPromptPanel m_ItemPromptPanel;
    public QuickbarPanel m_QuickbarPanel;
    public void ShowPanel(bool b)
    {
        if(b)
        {
            m_GenericPanel.ShowFade(0.5f);
            m_ItemPromptPanel.Show_Storage();
            SystemUIManager.Instance.m_CommonPanel.Bind(SystemUIManager.SubPanelEnum.StoragePanel, "storage");
        }
        else
        {
            m_GenericPanel.HideFade(0.5f);
        }
    }
}
