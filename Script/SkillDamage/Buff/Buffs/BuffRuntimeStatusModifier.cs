using UnityEngine;

public class BuffRuntimeStatusModifier : BuffRuntimeBase
{
    private BuffStatusModifierEffectData m_EffectData;
    public BuffRuntimeStatusModifier(UnitCore dealer, UnitCore target, DataAssetBuff buffData)
            : base(dealer, target, buffData)
    {
        m_EffectData = buffData.m_Effect as BuffStatusModifierEffectData;
    }
    public override void StartBuff()
    {
        base.StartBuff();
    }
    public override void EndBuff()
    {
        base.EndBuff();
    }
}
