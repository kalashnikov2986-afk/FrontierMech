using System.Collections.Generic;
using UnityEngine;

public class WeaponBodyPartSelector : MonoBehaviour
{
    public List<WeaponBodyPartBase> m_Weapons;
    public int m_CurSelect = 0;

    public List<FeedbackPlayer> m_SwitchEnterFeedback;

    [Header("Override Slot")]
    public List<WeaponSlotEntryTrans> m_OverrideWeaponSlots;
    public Transform m_OverridePitchNode;
    [SerializeField]
    private Transform m_OverrideBodyTurretRotatePitchNode;

    public List<Renderer> m_OverrideRenderer;

    [SerializeField]
    private FeedbackPlayer m_OnEnterFeedback;
    [SerializeField]
    private FeedbackPlayer m_OnExitFeedback;

    public UnitCore m_UnitCore;
   
    public WeaponBodyPartBase GetCurSelectWeapon()
    {
        return m_Weapons[m_CurSelect];
    }

    public void SetWeaponIndex(int index, bool bPlayFeedback)
    {
        if (m_Weapons == null)
            return;

        if (index < 0 || index >= m_Weapons.Count)
            return;

        m_CurSelect = index;

        if (bPlayFeedback && m_SwitchEnterFeedback != null && index < m_SwitchEnterFeedback.Count)
        {
            m_SwitchEnterFeedback[index].PlayFeedback(new FeedbackParam());
        }

        m_Weapons[index].OnWeaponSelect();
    }

    public int GetWeaponIndex()
    {
        return m_CurSelect;
    }

    public void SetBodyPartIndex(GameConstants.BodyPartIndex slotIndex)
    {
        if (m_Weapons == null)
            return;

        for (int i = 0; i < m_Weapons.Count; i++)
        {
            m_Weapons[i].SetWeaponSelector(this);
            m_Weapons[i].SetBodyPartIndex(slotIndex);
        }
    }

    public void SetUnitCore(UnitCore unitCore)
    {
        m_UnitCore = unitCore;

        if (m_OverridePitchNode != null)
        {
            unitCore.GetAttachment().m_BodyRotatePitchNode = m_OverridePitchNode;
        }
        if (m_OverrideBodyTurretRotatePitchNode != null)
        {
            unitCore.GetAttachment().m_BodyTurretRotatePitchNode = m_OverrideBodyTurretRotatePitchNode;
        }
        for (int i = 0; i < m_OverrideWeaponSlots.Count; ++i)
        {
            bool bFound = false;
            for (int n = 0; n < unitCore.GetAttachment().m_WeaponSlots.Count; n++)
            {
                if (unitCore.GetAttachment().m_WeaponSlots[n].m_Slot == m_OverrideWeaponSlots[i].m_Slot)
                {
                    if (m_OverrideWeaponSlots[i].m_MuzzleTransform != null)
                        unitCore.GetAttachment().m_WeaponSlots[n].m_MuzzleTransform = m_OverrideWeaponSlots[i].m_MuzzleTransform;
                    if (m_OverrideWeaponSlots[i].m_SlotParent != null)
                        unitCore.GetAttachment().m_WeaponSlots[n].m_SlotParent = m_OverrideWeaponSlots[i].m_SlotParent;

                    bFound = true;
                    break;
                }
            }

            if (!bFound)
            {
                WeaponSlotEntryTrans trans = new WeaponSlotEntryTrans();
                trans.m_Slot = m_OverrideWeaponSlots[i].m_Slot;
                trans.m_MuzzleTransform = m_OverrideWeaponSlots[i].m_MuzzleTransform;
                trans.m_SlotParent = m_OverrideWeaponSlots[i].m_SlotParent;
                unitCore.GetAttachment().m_WeaponSlots.Add(trans);
            }
        }

        if (m_OverrideRenderer != null && m_OverrideRenderer.Count > 0)
        {
            FeedbackPlayer feedback = unitCore.GetAttachment().m_DeadFeedback;
            for (int k = 0; k < feedback.m_Feedbacks.Count; k++)
            {
                if (feedback.m_Feedbacks[k].GetFeedbackType() == FeedbackBase.FeedbackType.DissolveFeedback)
                {
                    DissolveFeedback df = (DissolveFeedback)feedback.m_Feedbacks[k];
                    List<Renderer> renderers = df.GetRenderers();
                    for (int i = 0; i < m_OverrideRenderer.Count; ++i)
                    {
                        renderers.Add(m_OverrideRenderer[i]);
                    }
                }
            }
        }

        if (m_Weapons != null)
        {
            for (int i = 0; i < m_Weapons.Count; i++)
            {
                m_Weapons[i].SetUnitCore(unitCore);
            }
        }
    }

    public void SetRadar(RadarDetector radar)
    {
        if (m_Weapons == null)
            return;

        for (int i = 0; i < m_Weapons.Count; i++)
        {
            m_Weapons[i].SetRadar(radar);
        }
    }

    public void OnEnterVehicle(bool bEnable)
    {
        if (bEnable)
            m_OnEnterFeedback?.PlayFeedback(new FeedbackParam());
        else
            m_OnExitFeedback?.PlayFeedback(new FeedbackParam());
    }

    public UnitCore GetUnitCore()
    {
        return m_UnitCore;
    }

    public void EnableFire(bool v)
    {
        if (m_Weapons == null)
            return;

        for (int i = 0; i < m_Weapons.Count; i++)
        {
            WeaponCommon wc = m_Weapons[i].GetWeaponCommon();
            if (wc != null)
            {
                wc.EnableFire(v);
            }
        }
    }
}
