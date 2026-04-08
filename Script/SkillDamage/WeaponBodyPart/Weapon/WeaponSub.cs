using System;
using UnityEngine;


//-----------------------------------
// WeaponSub
//-----------------------------------
public class WeaponSub : MonoBehaviour
{
    //protected float m_LastFiredTime = 0.0f;
    [Header("Muzzle")]
    [SerializeField] private Transform m_Muzzle;

    [SerializeField] protected FeedbackPlayer m_PreFireFeedback;
    [SerializeField] protected FeedbackPlayer m_FireFeedback;
    [SerializeField] protected FeedbackPlayer m_PostFireFeedback;
    public Transform GetMuzzle()
    {
        if (m_Muzzle != null)
            return m_Muzzle;
        return transform;
    }
    //-----------------------------------
    // Feedback
    //-----------------------------------
    public void PlayPreFire(bool isPlayerControl)
    {
        if (m_PostFireFeedback != null)
            m_PostFireFeedback.Stop();

        if (m_PreFireFeedback != null)
            m_PreFireFeedback.PlayFeedback(new FeedbackParam() { m_bIsPlayerControl = isPlayerControl });
    }

    public void PlayFire(bool isPlayerControl)
    {
        if (m_PreFireFeedback != null)
            m_PreFireFeedback.Stop();

        if (m_FireFeedback != null)
            m_FireFeedback.PlayFeedback(new FeedbackParam() { m_bIsPlayerControl = isPlayerControl });
    }

    public void PlayPostFire(bool isPlayerControl)
    {
        if (m_PostFireFeedback != null)
            m_PostFireFeedback.PlayFeedback(new FeedbackParam() { m_bIsPlayerControl = isPlayerControl });
    }
    //[SerializeField] private WeaponBodyPartSelector m_WeaponSelector;

    //protected void Awake()
    //{
    //    m_LastFiredTime = Mathf.NegativeInfinity;
    //-----------------------------------
    // 子炮口能否开火：检查背包弹药 + 间隔
    //-----------------------------------
    /*
    public bool WeaponSubCanFire()
    {
        UnitCore uc = m_WeaponSelector.GetUnitCore();
        WeaponBodyPartBase weapon = m_WeaponSelector.GetCurSelectWeapon();

        int ammoNeed = weapon.GetWeaponCommon().m_WeaponData.m_CommonWeaponData.m_AmmoConsumePerFire;
        GameConstants.BodyPartIndex slot = weapon.GetSlotIndex();

        if (ammoNeed > 0)
        {
            if (!uc.GetLootBindSystem().CanWeaponFire(slot, ammoNeed))
                return false;
        }

        float interval = uc.GetBasicSystem()
            .GetWeaponFiringInterval(weapon.GetWeaponCommon().m_WeaponData.m_CommonWeaponData,
                                     weapon.GetWeaponCommon().GetWeapon().m_CalculateWeaponType,
                                     out float minInterval);

        return Time.time - m_LastFiredTime >= interval;
    }

    public void OnStartFire(FireParam param)
    {
        m_LastFiredTime = Time.time;

        if (m_PostFireFeedback)
            m_PostFireFeedback.Stop();

        bool controlledByPlayer = m_WeaponSelector.GetUnitCore().GetBasicSystem().IsControlledByPlayer();
        if (m_PreFireFeedback)
            m_PreFireFeedback.PlayFeedback(new FeedbackParam() { m_bIsPlayerControl = controlledByPlayer });

        m_WeaponSelector.GetCurSelectWeapon().OnSubStartFire(param);
    }

    public ProjectileBase OnFire(FireParam param)
    {
        if (m_PreFireFeedback)
            m_PreFireFeedback.Stop();

        bool controlledByPlayer = m_WeaponSelector.GetUnitCore().GetBasicSystem().IsControlledByPlayer();
        if (m_FireFeedback)
            m_FireFeedback.PlayFeedback(new FeedbackParam() { m_bIsPlayerControl = controlledByPlayer });

        return m_WeaponSelector.GetCurSelectWeapon().OnSubFire(param);
    }

    public void OnEndFire(FireParam param)
    {
        bool controlledByPlayer = m_WeaponSelector.GetUnitCore().GetBasicSystem().IsControlledByPlayer();
        if (m_PostFireFeedback)
            m_PostFireFeedback.PlayFeedback(new FeedbackParam() { m_bIsPlayerControl = controlledByPlayer });

        m_WeaponSelector.GetCurSelectWeapon().OnSubEndFire(param);
    }
    */
}
