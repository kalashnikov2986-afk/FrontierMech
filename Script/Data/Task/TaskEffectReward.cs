using UnityEngine;
//-----------------------------------
// TaskEffectReward (示例：发奖励)
//-----------------------------------

[CreateAssetMenu(fileName = "TaskEffect_Reward_", menuName = "ScriptableObjects/Task/Effects/Reward")]
public class TaskEffectReward : TaskEffectBase
{
    public TransferBundle m_Reward;

    public override void Apply(TaskContext ctx)
    {
        PlayerProfileRuntime profile = ctx.m_Profile;

        // 货币
        profile.m_Credits += m_Reward.m_Currency.m_Credits;
        profile.m_RareCredits += m_Reward.m_Currency.m_RareCredits;

        // 道具（复用你已有 AddItemBatch）
        // 注意：BuildNeedItems 是 cost 用的，你可以写一个 BuildAddItems(m_Reward)
        // 这里略：按你的 TransferBundle 结构实现即可
    }
}
