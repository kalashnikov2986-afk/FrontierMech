using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
public partial class GlobalDebugManager
{
    private void Sys_Show(string[] args)
    {
        if (args.Length >= 1)
        {
            if (args[0] == "pack")
                SystemUIManager.Instance.m_SystemStoragePanel.ShowPanel(true);
            else if (args[0] == "shopbuy")
                SystemUIManager.Instance.m_ShopPanel.ShowPanelBuy(UpgradableSystemType.ShopGeneral);
            else if (args[0] == "shopsell")
                SystemUIManager.Instance.m_ShopPanel.ShowPanelSell();
            else if (args[0] == "shopupgrade")
                SystemUIManager.Instance.m_ShopPanel.ShowUpgrade(UpgradableSystemType.ShopGeneral);

            else if (args[0] == "blackmarketbuy")
                SystemUIManager.Instance.m_BlackMarketPanel.ShowPanelBuy(UpgradableSystemType.BlackMarket_A);
            else if (args[0] == "blackmarketsell")
                SystemUIManager.Instance.m_BlackMarketPanel.ShowPanelSell();
            else if (args[0] == "blackmarketupgrade")
                SystemUIManager.Instance.m_BlackMarketPanel.ShowUpgrade(UpgradableSystemType.BlackMarket_A);

            else if (args[0] == "upgrade")
                SystemUIManager.Instance.m_UpgradePanel.ShowPanel(true);
            else if (args[0] == "workshop_compose")
                SystemUIManager.Instance.m_WorkshopPanel.ShowCompose(UpgradableSystemType.WorkshopGeneral);
            else if (args[0] == "workshop_upgrade")
                SystemUIManager.Instance.m_WorkshopPanel.ShowUpgrade(UpgradableSystemType.WorkshopGeneral);

            else if (args[0] == "mailbox")
                SystemUIManager.Instance.m_MailboxPanel.ShowPanel(true);

            else if (args[0] == "task")
                SystemUIManager.Instance.m_TaskPanel.ShowPanel(true);
            
        }
    }
}
