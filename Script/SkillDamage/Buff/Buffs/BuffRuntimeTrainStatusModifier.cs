using System.Collections.Generic;
using UnityEngine;

public class BuffRuntimeTrainStatusModifier : BuffRuntimeBase
{
    private BuffTrainStatusModifierEffectData m_EffectData;
    public BuffRuntimeTrainStatusModifier(UnitCore dealer, UnitCore target, DataAssetBuff buffData)
            : base(dealer, target, buffData)
    {
        m_EffectData = buffData.m_Effect as BuffTrainStatusModifierEffectData;
    }
    public override void StartBuff()
    {
        base.StartBuff();
        
        List<UnitCore> all = LevelUnitManager.Instance.GetTurrets();
        all.Add(LevelUnitManager.Instance.GetHoverTrain());
        all.Add(LevelUnitManager.Instance.GetWanderMech());
        for(int i = 0; i < all.Count; i++)
        {
            UnitCore unit = all[i];
            if(unit != null)
            {
                BuffRuntimeBase buff = m_EffectData.m_Buff.CreateRuntime(m_Dealer, unit);
                unit.GetBuffSystem().AddBuff(buff);
            }
        }
    }
    public override void EndBuff()
    {
        base.EndBuff();
    }
}
