using System.Collections.Generic;
using UnityEngine;

public class BuffRuntimeRoar : BuffRuntimeBase
{
    private BuffRoarEffectData m_EffectData;

    public BuffRuntimeRoar(UnitCore dealer, UnitCore target, DataAssetBuff buffData)
        : base(dealer, target, buffData)
    {
        m_EffectData = m_BuffData.m_Effect as BuffRoarEffectData;

    }
    public override void StartBuff()
    {
        base.StartBuff();
        PawnAISystem ai = m_Dealer.GetPawnAISystem();
        if (ai != null)
            ai.SetRoared();
    }
    public override void EndBuff()
    {
        base.EndBuff();
    }
}
