using TMPro;
using UnityEngine;

public class ResourceWidget : UIPanelBase
{
    [SerializeField]
    private TextMeshProUGUI m_CreditsText;
    [SerializeField]
    private TextMeshProUGUI m_RareCreditsText;
    public void Start()
    {
        GlobalGameEconomyManager economy = GlobalGameManager.Instance.m_GlobalGameEconomyManager;
        economy.m_OnCurrencyChanged += OnCreditChanged;
        //GameMain.Instance.StartDelayedCall(2, () => 
        {
            m_CreditsText.text = GlobalProfileManager.Instance.ActiveProfile.m_Credits.ToString();
            m_RareCreditsText.text = GlobalProfileManager.Instance.ActiveProfile.m_RareCredits.ToString();
        }//);
        

    }
    public void OnDestroy()
    {
        if(GlobalGameManager.Instance)
        {
            GlobalGameEconomyManager economy = GlobalGameManager.Instance.m_GlobalGameEconomyManager;
            economy.m_OnCurrencyChanged -= OnCreditChanged;
        }
    }
    private void OnCreditChanged()
    {
        m_CreditsText.text = GlobalProfileManager.Instance.ActiveProfile.m_Credits.ToString();
        m_RareCreditsText.text = GlobalProfileManager.Instance.ActiveProfile.m_RareCredits.ToString();
    }
}
