using System.Collections.Generic;
using UnityEngine;
public class BuffRuntimeNull : BuffRuntimeBase
{
    private BuffNullEffectData m_EffectData;
    public BuffRuntimeNull(UnitCore dealer, UnitCore target, DataAssetBuff buffData)
        : base(dealer, target, buffData)
    {
        m_EffectData = m_BuffData.m_Effect as BuffNullEffectData;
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
