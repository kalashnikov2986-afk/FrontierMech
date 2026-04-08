using System.Collections.Generic;
using UnityEngine;

public class BuffRuntimeBindShield : BuffRuntimeBase
{
    private BuffBindShieldEffectData m_EffectData;
    private List<DamageTarget> m_CoverageTargets = new List<DamageTarget>();
    private GenericObjectHandle m_Handle;
    public BuffRuntimeBindShield(UnitCore dealer, UnitCore target, DataAssetBuff buffData)
        : base(dealer, target, buffData)
    {
        m_EffectData = m_BuffData.m_Effect as BuffBindShieldEffectData;
    }

    public override void StartBuff()
    {
        base.StartBuff();

        if(m_Handle)
        {
            GenericPoolingManager.Instance.RecycleItem(m_Handle);
            m_Handle = null;
        }
        m_Handle = GenericPoolingManager.Instance.GetItem(GenericPoolingManager.GenericType.Feedback, m_EffectData.m_ShieldPrefabKey);
        Transform bind = m_Target.GetAttachment().GetMuzzle(m_BuffData.m_AttachedNode);
        m_Handle.transform.SetParent(bind);
        m_Handle.transform.localPosition = Vector3.zero;
        m_Handle.transform.localRotation = Quaternion.identity;
        m_Handle.SetActive(true);
        DamageTarget[] damageTargets = m_Handle.GetComponentsInChildren<DamageTarget>();
        for (int i = 0; i < damageTargets.Length; i++)
        {
            if (damageTargets[i].m_TargetVolumeType == GameConstants.DamageTargetVolume.ShieldCoverage)
            {
                m_Target.GetCombatSystem().AddDamageTargetCoverage(damageTargets[i]);
                damageTargets[i].SetUnitCore(m_Target);
                m_CoverageTargets.Add(damageTargets[i]);
            }
        }
    }
    public override void EndBuff()
    {
        base.EndBuff();
        if (m_Target != null)
        {
            for (int i = 0; i < m_CoverageTargets.Count; i++)
            {
                m_Target.GetCombatSystem().RemoveDamageTargetCoverage(m_CoverageTargets[i]);
            }
        }
        m_CoverageTargets.Clear();
        if (m_Handle)
        {
            GenericPoolingManager.Instance.RecycleItem(m_Handle);
            m_Handle = null;
        }
    }
}
