//-----------------------------------
// RewardDataAsset
//-----------------------------------
using UnityEngine;

[CreateAssetMenu(fileName = "DataAssetReward_", menuName = "ScriptableObjects/Reward/DataAssetReward", order = 1)]
public class DataAssetReward : GuidAssetBase
{
    [Header("Reward Override")]
    public TransferBundle m_RewardOverride;

    [Header("Multiplier (optional) - min/max")]
    public Vector2 m_CreditsMul = Vector2.one;
    public Vector2 m_RareCreditsMul = Vector2.one;
    public Vector2 m_ItemCountMul = Vector2.one;
}