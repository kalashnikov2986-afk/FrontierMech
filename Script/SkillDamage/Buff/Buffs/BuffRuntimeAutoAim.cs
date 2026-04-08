using UnityEngine;
//-----------------------------------------------
//×Ô¶¯Ãé×¼ Buff
//-----------------------------------------------
public class BuffRuntimeAutoAim : BuffRuntimeBase
{
    private BuffAutoAimEffectData m_EffectData;
    public BuffRuntimeAutoAim(UnitCore dealer, UnitCore target, DataAssetBuff buffData)
            : base(dealer, target, buffData)
    {
        m_EffectData = buffData.m_Effect as BuffAutoAimEffectData;
    }

    public override void StartBuff()
    {
        base.StartBuff();
        LevelUIManager.Instance.m_CombatUI.m_CrosshairPanel.ShowAutoAim(true);

    }
    public override void EndBuff()
    {
        base.EndBuff();
        LevelUIManager.Instance.m_CombatUI.m_CrosshairPanel.ShowAutoAim(false);
    }
}
