using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class ShopBuyPromptPanel : GenericPanelBase
{
    public ShopBuyPanel m_ShopBuyPanel;
    public SubContainerPanel m_SubContainerPanel;
    public CostWidget m_CostWidget;

    [SerializeField]
    private GenericButton m_BuyBtn;

    private GameShopRuntime m_CurrentShopRuntime;

    protected override void Awake()
    {
        base.Awake();

        if (m_ShopBuyPanel != null && m_ShopBuyPanel.m_ShopBuyControl != null)
        {
            m_ShopBuyPanel.m_ShopBuyControl.m_OnSlotPointerClickCB += OnClickShopItem;
        }

        if (m_BuyBtn != null)
        {
            m_BuyBtn.m_OnSelect = OnBuy;
        }
    }

    private void OnDestroy()
    {
        if (m_ShopBuyPanel != null && m_ShopBuyPanel.m_ShopBuyControl != null)
        {
            m_ShopBuyPanel.m_ShopBuyControl.m_OnSlotPointerClickCB -= OnClickShopItem;
        }
    }

    public void CloseShop()
    {
        HideInstant();
    }

    public void ShowShop(DataAssetShop shopData)
    {
        GameShopRuntime runtime = null;
        if (shopData != null)
        {
            runtime = GlobalGameManager.Instance.m_GlobalGameShopManager.GetShop(shopData.AssetGuid);
        }

        ShowShop(runtime);
    }

    public void ShowShop(GameShopRuntime shopRuntime)
    {
        if (m_ShopBuyPanel == null || m_ShopBuyPanel.m_ShopBuyControl == null)
            return;

        m_CurrentShopRuntime = shopRuntime;

        if (m_BuyBtn != null && m_BuyBtn.transform.parent != null)
        {
            m_BuyBtn.transform.parent.gameObject.SetActive(true);
        }

        m_ShopBuyPanel.m_ShopBuyControl.BindData(shopRuntime);
        m_ShopBuyPanel.ShowInstant();

        TrySelectDefaultCommodity();
        ShowInstant();
    }

    private void OnClickShopItem( ShopBuyControl shopControl, int index, ShopOfferRuntimeRecord entry, PointerEventData eventData)
    {
        if (shopControl == null)
            return;

        if (index < 0)
            return;

        shopControl.SelectIndex(index, false);
        ShowSelectedCommodity(entry);
    }

    private void ShowSelectedCommodity(ShopOfferRuntimeRecord entry)
    {
        if (m_SubContainerPanel == null)
            return;
        string guid = entry.GetShopOffer().m_Reward.m_Items[0].m_ItemGuid;
        DataAssetLoot staticData = GlobalStaticDataManager.Instance.m_GlobalLootDatabase.GetByGuid(guid);
        if (staticData == null)
        {
            m_SubContainerPanel.HideInstant();
            return;
        }

        m_SubContainerPanel.ShowShopBuyEntry(entry);
        m_CostWidget.SetByTransferBundle(entry.GetShopOffer().m_Cost);
    }

    private void TrySelectDefaultCommodity()
    {
        ShopBuyControl control = m_ShopBuyPanel != null ? m_ShopBuyPanel.m_ShopBuyControl : null;
        if (control == null)
            return;

        int count = control.GetOfferCount();
        if (count <= 0)
        {
            control.ClearSelection();
            if (m_SubContainerPanel != null)
            {
                m_SubContainerPanel.HideInstant();
            }
            return;
        }

        for (int i = 0; i < count; i++)
        {
            ShopOfferRuntimeRecord entry = control.GetShopOffer(i);
            DataAssetLoot staticData = entry.GetMainRewardStaticData();
            if (staticData == null)
                continue;

            int page = i / control.GetPageSlotLimit();
            control.SetCurrentPage(page);
            control.SelectIndex(i, false);
            ShowSelectedCommodity(entry);
            return;
        }

        control.ClearSelection();
        if (m_SubContainerPanel != null)
        {
            m_SubContainerPanel.HideInstant();
        }
    }

    public void RefreshAfterTrade()
    {
        ShopBuyControl control = m_ShopBuyPanel != null ? m_ShopBuyPanel.m_ShopBuyControl : null;
        if (control == null)
            return;

        control.RefreshFromRuntime();

        int selectedIndex = control.GetSelectedIndex();
        if (selectedIndex >= 0 && selectedIndex < control.GetOfferCount())
        {
            ShopOfferRuntimeRecord entry = control.GetShopOffer(selectedIndex);
            DataAssetLoot staticData = entry.GetMainRewardStaticData();
            if (staticData != null)
            {
                ShowSelectedCommodity(entry);
                return;
            }
        }

        TrySelectDefaultCommodity();
    }

    protected override void OnShow(bool v)
    {
        base.OnShow(v);

        if (!v && m_SubContainerPanel != null)
        {
            m_SubContainerPanel.HideInstant();
        }
    }

    private void OnBuy()
    {
        ShopBuyControl control = m_ShopBuyPanel != null ? m_ShopBuyPanel.m_ShopBuyControl : null;
        if (control == null || m_CurrentShopRuntime == null || m_CurrentShopRuntime.m_Static == null)
            return;

        int selectedIndex = control.GetSelectedIndex();
        if (selectedIndex < 0)
            return;

        if (GlobalGameManager.Instance.m_GlobalGameTradeManager.TryBuy(
            m_CurrentShopRuntime.m_Static.AssetGuid,
            selectedIndex,
            1,
            out string reason))
        {
            RefreshAfterTrade();
            GlobalAudioManager.Instance.PlayAudioByName("TradeSFX");
            Debug.Log("Buy OK!");
        }
        else
        {
            Debug.Log("Buy error! " + reason);
        }
    }

    public GameShopRuntime GetCurShopRuntime()
    {
        return m_CurrentShopRuntime;
    }
}