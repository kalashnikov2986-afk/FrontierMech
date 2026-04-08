//-----------------------------------
// RewardDataAsset
//-----------------------------------
using UnityEngine;

[CreateAssetMenu(fileName = "DataAssetShopOffer_", menuName = "ScriptableObjects/Shop/DataAssetShopOffer", order = 1)]
//DataAssetShopOffer 是商店里的一个个商品,也是工坊的配方，包含交换输入和输出，限额、解锁条件等信息。
public class DataAssetShopOffer : GuidAssetBase
{
    [Header("Exchange")]
    public TransferBundle m_Cost;
    public TransferBundle m_Reward;

    [Header("Limit")]
    public int m_Limit = -1; // -1 = infinite

    [Header("Unlock")]
    public bool m_DefaultUnlocked = true;
    public string m_UnlockBlueprintItemGuid; // 蓝图道具
    public UnlockGate m_Gate;

    [Header("UI")]
    public CraftShopCategory m_Category;
}