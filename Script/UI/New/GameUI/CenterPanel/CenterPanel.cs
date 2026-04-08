using UnityEngine;

public class CenterPanel : GenericPanelBase
{
    [SerializeField]
    GenericProgressUI m_HPUI;
    [SerializeField]
    GenericProgressUI m_ShieldUI;
    [SerializeField]
    GenericProgressUI m_FuelUI;

    public void UpdateHP(float current, float max, bool bInstant)
    {
        if (!bInstant)
            m_HPUI.SetValueAutoFlash(current, max);
        else
            m_HPUI.ApplyInstant(current, max);
    }
    public void UpdateShield(float current, float max, bool bInstant)
    {
        if(!bInstant)
            m_ShieldUI.SetValueAutoFlash(current, max);
        else
            m_ShieldUI.ApplyInstant(current, max);
    }
    public void UpdateFuel(float current, float max, bool bInstant)
    {
        if (!bInstant)
            m_FuelUI.SetValueAutoFlash(current, max);
        else
            m_FuelUI.ApplyInstant(current, max);
    }
    /*
    [SerializeField]
    ProgressBarUI m_PlayerHP;
    [SerializeField]
    ProgressBarUI m_PlayerAP;

    [SerializeField] 
    private ProgressBarUI m_CombatFuelUI;
    //[SerializeField]
    //private TextMeshProUGUI m_AmmoText;
    [SerializeField]
    private CanvasGroup m_CanvasGroup;
    public float m_FadeDuration = 0.3f;
    private Tween m_CurrentTween;
    private bool m_bShow = true;
    //public ProgressBarTextUI GetWeaponUI(int index)
    //{
    //    return m_CombatWeaponUIs[index];
    //}
    public ProgressBarUI GetCombatFuelUI()
    {
        return m_CombatFuelUI;
    }
    public override void UpdatePanel(UnitCore unitCore)
    {
        if (unitCore)
        {
            gameObject.SetActive(true);
            float minTime = 99999.0f;

            float hpRate = unitCore.GetBasicSystem().GetDynamicData().m_CurHealth.Rate;
            float apRate = unitCore.GetBasicSystem().GetDynamicData().m_CurShield.Rate;
            m_PlayerHP.UpdateBar(unitCore.GetBasicSystem().GetDynamicData().m_CurHealth.Cur, unitCore.GetBasicSystem().GetDynamicData().m_CurHealth.Max);
            m_PlayerAP.UpdateBar(unitCore.GetBasicSystem().GetDynamicData().m_CurShield.Cur, unitCore.GetBasicSystem().GetDynamicData().m_CurShield.Max);
            float lastChangeTime = m_PlayerHP.GetLastUpdateTimeFromNow();
            if (lastChangeTime < minTime)
            {
                minTime = lastChangeTime;
            }
            lastChangeTime = m_PlayerAP.GetLastUpdateTimeFromNow();
            if (lastChangeTime < minTime)
            {
                minTime = lastChangeTime;
            }
            lastChangeTime = m_CombatFuelUI.GetLastUpdateTimeFromNow();
            if (lastChangeTime < minTime)
            {
                minTime = lastChangeTime;
            }

            if (minTime < GameConstants.CenterUIFadeTime)
            {
                FadeIn();
            }
            else
            {
                FadeOut();
            }
        }
        else
        {
            gameObject.SetActive(false);
        }
    }
    public override void OnEnterVehicle(UnitCore unitCore)
    {
        if (unitCore != null)
        {
            m_PlayerHP.InitBar(unitCore.GetBasicSystem().GetDynamicData().m_CurHealth.Rate);
            m_PlayerAP.InitBar(unitCore.GetBasicSystem().GetDynamicData().m_CurShield.Rate);
            FadeIn();
        }
        else
        {
            m_PlayerHP.InitBar(LevelUnitManager.Instance.GetCurrentControl().GetBasicSystem().GetDynamicData().m_CurHealth.Rate);
            m_PlayerAP.InitBar(LevelUnitManager.Instance.GetCurrentControl().GetBasicSystem().GetDynamicData().m_CurShield.Rate);
            FadeIn();
        }
    }

    private void Update()
    {
        //if(LevelUnitManager.Instance.GetPlayerVehicle())
        //    m_AmmoText.text = LevelUnitManager.Instance.GetPlayerVehicle().GetBasicSystem().GetDynamicData().m_CurAmmo.Cur.ToString();
    }

    public void FadeIn()
    {
        if(m_bShow)
            return;
        m_CanvasGroup.gameObject.SetActive(true);
        m_CurrentTween?.Kill();
        m_CanvasGroup.alpha = 0;
        m_CurrentTween = m_CanvasGroup.DOFade(1, m_FadeDuration)
            .SetEase(Ease.OutQuad);
        m_bShow = true;
    }

    public void FadeOut()
    {
        if (!m_bShow)
            return;
        m_CurrentTween?.Kill();
        m_CurrentTween = m_CanvasGroup.DOFade(0, m_FadeDuration)
            .SetEase(Ease.InQuad)
            .OnComplete(() =>
            {
                m_CanvasGroup.gameObject.SetActive(false);
            });
        m_bShow = false;
    }

    internal ProgressBarTextUI GetWeaponUI(int uIIndex)
    {
        return null;
    }
    */
}
