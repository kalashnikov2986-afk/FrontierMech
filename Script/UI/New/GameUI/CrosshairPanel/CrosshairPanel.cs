using System;
using UnityEngine;

public class CrosshairPanel : GenericPanelBase
{
    public class InitializeParam
    {
        public WeaponBodyPartBase m_WeaponBodyPart;
    }

    [SerializeField]
    private CrosshairItem m_CrossHairMain;
    [SerializeField]
    private CrosshairHitIndicator m_HitIndicator;
    private Vector2 m_OriginalPosition;

    [SerializeField]
    private RectTransform m_RectCanvas;
    public RectTransform m_CrossHairRoot;
    public InitializeParam m_InitParam;
    //public CrosshairCommanderFocusUI m_CommanderFocusUI;
    public void Initialize(InitializeParam param)
    {
        m_InitParam = param;

        m_CrossHairMain.SetWeaponLinked(m_InitParam.m_WeaponBodyPart);
        m_CrossHairMain.SetStyle(m_InitParam.m_WeaponBodyPart.m_CrosshairStyle, m_InitParam.m_WeaponBodyPart.m_ReloadStyle);
    }
    void Start()
    {
        m_OriginalPosition = m_CrossHairRoot.anchoredPosition; // Save original position
    }
/*

    public override void OnEnterVehicle(UnitCore unitCore)
    {
        if (unitCore != null)
        {
            SlotWeaponSystem slotSys = unitCore.GetSlotWeaponSystem();

            WeaponBodyPartBase mainWeapon = slotSys.GetBodyWeaponBySlot(GameConstants.BodyPartIndex.PrimarySlot);
            WeaponBodyPartBase secondaryWeapon = slotSys.GetBodyWeaponBySlot(GameConstants.BodyPartIndex.SecondarySlot);

            if (mainWeapon)
            {
                m_CrossHairMain.SetWeaponLinked(mainWeapon);
                m_CrossHairMain.SetStyle(mainWeapon.m_CrosshairStyle);
            }
            else if (secondaryWeapon)
            {
                m_CrossHairMain.SetWeaponLinked(secondaryWeapon);
                m_CrossHairMain.SetStyle(secondaryWeapon.m_CrosshairStyle);
            }
            m_CrossHairSecond.gameObject.SetActive(false);
        }
        else
        {
            m_CrossHairMain.SetWeaponLinked(null);
            m_CrossHairSecond.SetWeaponLinked(null);
        }
    }
*/
    public void ShowAutoAim(bool show)
    {
        m_CrossHairMain.ShowAutoAim(show);
    }

    public void PlayBodyPartFire()
    {
        //m_CrossHair.TriggerRecoil();
        //m_FireCrossAnim.Play("CombatUIFireCross", PlayMode.StopAll);
    }

    public void PlayKillTarget(UnitCore m_TargetUnit, int m_Value)
    {
        //throw new NotImplementedException();
    }

    public void PlayHit()
    {

        m_HitIndicator.ShowHitIndicatorHit();
        //throw new NotImplementedException();
    }

    public void PlayDead()
    {
        m_HitIndicator.ShowHitIndicatorDead();
        //m_HitIndicator.ShowHitIndicator();
        //throw new NotImplementedException();
    }
    public void MoveCrosshairToTarget(DamageTarget dt)
    {
        if (dt != null)
        {
            // Step 1: Convert world position to screen position
            Vector3 screenPos = LevelCameraManager.Instance.m_Camera.WorldToScreenPoint(dt.transform.position);

            // Step 2: Convert screen position to UI position
            RectTransform canvasRect = m_RectCanvas; // Get canvas RectTransform

            Vector2 uiPosition;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPos, null, out uiPosition))
            {
                // Step 3: Set the crosshair position
                m_CrossHairRoot.anchoredPosition = uiPosition;
            }
        }
        else
        {
            m_CrossHairRoot.anchoredPosition = m_OriginalPosition;
        }
    }
}
