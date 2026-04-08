using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// ShopDataAsset
//-----------------------------------
[CreateAssetMenu(fileName = "DataAssetShop_", menuName = "ScriptableObjects/Shop/DataAssetShop")]
public class DataAssetShop : GuidAssetBase
{
    public ShopType m_ShopType;
    public UpgradableSystemType m_UpgradableSystemType;
    [Header("Upgrade")]
    public string m_UpgradeTreeGuid; // 对应 UpgradeTreeDataAsset 的 guid（从 UpgradeTreeDatabase 获取）

    [Header("Policies")]
    public ShopRefreshPolicy m_RefreshPolicy;

    [Header("初始解锁道具")]
    public List<DataAssetShopOffer> m_InitialUnlockOffers = new List<DataAssetShopOffer>();
}