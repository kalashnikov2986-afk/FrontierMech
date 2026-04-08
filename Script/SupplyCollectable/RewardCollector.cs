using UnityEngine;

public class RewardCollector : MonoBehaviour
{
    public UnitCore m_UnitCore;

    public bool CanCollect(CollectableItemBase collectableItemBase)
    {
        return true;
    }
}
