using UnityEngine;

public class UIPanelUpgrade : UIPanelBase
{
    [SerializeField] private UpgradeTreePanel m_UpgradeTreePanel;

    public void ShowPanel(bool b)
    {
        if(b)
        {
            UpgradableSystemType systemType = UpgradableSystemType.GlobalSystemUpgrade;
            gameObject.SetActive(true);
            m_GenericPanel.ShowFade(0.5f);
            if (m_UpgradeTreePanel != null)
            {
                m_UpgradeTreePanel.ShowPanel();
                m_UpgradeTreePanel.Bind(systemType);
            }
            SystemUIManager.Instance.m_CommonPanel.Bind(SystemUIManager.SubPanelEnum.UpgradePanel, "upgrade");
        }
        else
        {
            m_GenericPanel.HideFade(0.5f);
        }
    }

    public void RefreshCurrent()
    {
        if (m_UpgradeTreePanel != null)
        {
            m_UpgradeTreePanel.RebuildTree();
        }
    }
}
