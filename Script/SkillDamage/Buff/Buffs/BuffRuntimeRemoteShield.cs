using System.Collections.Generic;
using UnityEngine;
using static UnityEditor.PlayerSettings;

public class BuffRuntimeRemoteShield : BuffRuntimeBase
{
    private BuffRemoteShieldEffectData m_EffectData;
    //private List<DamageTarget> m_CoverageTargets;
    private GenericObjectHandle m_Handle;
    public BuffRuntimeRemoteShield(UnitCore dealer, UnitCore target, DataAssetBuff buffData)
        : base(dealer, target, buffData)
    {
        m_EffectData = m_BuffData.m_Effect as BuffRemoteShieldEffectData;
    }
    /*
    public override void OnBuffApplyFeedbackCreaterStart(GenericObjectHandle handle)
    {
        //m_ShieldFeedbackComp.gameObject.transform.SetParent(GetAttachNode());
        //m_ShieldFeedbackComp.transform.localScale = Vector3.one;
        //m_ShieldFeedbackComp.transform.localPosition = Vector3.zero;
        //m_ShieldFeedbackComp.transform.localRotation = Quaternion.identity;
        handle.gameObject.transform.SetParent(null);
        Vector3 pos = handle.transform.position;
        pos = Utility.GetGroundPosRaycast(pos, pos);
        handle.transform.position = pos;

        DamageTarget[] damageTargets = handle.GetComponentsInChildren<DamageTarget>();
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
    */
    public override void StartBuff()
    {
        base.StartBuff();

        if (m_Handle)
        {
            GenericPoolingManager.Instance.RecycleItem(m_Handle);
            m_Handle = null;
        }
        m_Handle = GenericPoolingManager.Instance.GetItem(GenericPoolingManager.GenericType.Feedback, m_EffectData.m_ShieldPrefabKey);
        Transform bind = m_Target.GetAttachment().GetMuzzle(m_BuffData.m_AttachedNode);
        m_Handle.transform.SetParent(null);
        m_Handle.transform.position = Utility.GetGroundPosRaycast(bind.position, bind.position);
        m_Handle.transform.rotation = Quaternion.LookRotation(Utility.PlaneDirection(bind.forward), Vector3.up);
        m_Handle.SetActive(true);
        /*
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
        */
    }
    public override void EndBuff()
    {
        base.EndBuff();
        if (m_Handle)
        {
            GenericPoolingManager.Instance.RecycleItem(m_Handle);
            m_Handle = null;
        }
    }
}
