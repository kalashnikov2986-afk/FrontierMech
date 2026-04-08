using UnityEngine;

public class BuffRuntimeHealHP : BuffRuntimeBase
{
    private BuffHealHPEffectData m_EffectData;

    public BuffRuntimeHealHP(UnitCore dealer, UnitCore target, DataAssetBuff buffData)
        : base(dealer, target, buffData)
    {
        m_EffectData = m_BuffData.m_Effect as BuffHealHPEffectData;
    }
    public override void StartBuff()
    {
        base.StartBuff();
    }
    protected override void ApplyBuff()
    {
        // 周期 Tick 的治疗
        base.ApplyBuff(); // 播放 Apply 的反馈
        ApplyHealOnce();
    }
    //-----------------------------------
    // 实际治疗执行（统一入口）
    //-----------------------------------
    private void ApplyHealOnce()
    {
        if (m_Target != null && m_EffectData != null)
        {
            m_Target.GetCombatSystem().AddHP(m_EffectData.m_HPAmount, true);
        }
    }
}
