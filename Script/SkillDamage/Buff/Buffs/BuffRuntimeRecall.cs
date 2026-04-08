using UnityEngine;

public class BuffRuntimeRecall : BuffRuntimeBase
{
    private BuffRecallEffectData m_EffectData;
    public BuffRuntimeRecall(UnitCore dealer, UnitCore target, DataAssetBuff buffData)
            : base(dealer, target, buffData)
    {
        m_EffectData = buffData.m_Effect as BuffRecallEffectData;
    }
    public override void StartBuff()
    {
        base.StartBuff();
        LevelUnitManager.Instance.GetWanderMech().GetMechSystem().StartManualRecall(5.0f);
    }
    public override void EndBuff()
    {
        base.EndBuff();
    }
}
