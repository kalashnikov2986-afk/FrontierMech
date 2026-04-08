using DG.Tweening;
using UnityEngine;

public class GameCombatUI : MonoBehaviour
{
    public CenterPanel m_CenterPanelPanel;
    public MarkerPanel m_MarkPanelPanel;
    public InteractionPanel m_InteractionPanel;
    public InteractionCommonPanel m_InteractionCommonPanel;
    public ItemUsingPanel m_ItemUsingPanel;
    public CrosshairPanel m_CrosshairPanel;

    public ScreenEffectPanel m_ScreenEffectPanel;
    public ScreenDamagePanel m_ScreenDamagePanel;
    public GameUnitListPanel m_GameUnitListPanel;
    public TrainStatusPanel m_TrainStatusPanel;
    public ObjectivePopupPanel m_ObjectivePopupPanel;
    public ResourcePanel m_ResourcePanel;
    public InformationPanel m_InfomationPanel;
    public ObjectivePanel m_ObjectivePanel;
    public ConversationPanel m_ConversationPanel;
    public ControlStatusPanel m_ControlStatusPanel;
    public MiniMapPanel m_MiniMapPanel;
    public SelfInformationPanel m_SelfInfomationPanel;

    [SerializeField]
    private CanvasGroup m_CanvasGroup;
    [SerializeField]
    private CanvasGroup m_CanvasGroupOverlay;
    //public Canvas m_CombatUICanvas;

    void Update()
    {
        //m_CombatPlayerTopUI?.UpdatePanel(m_UnitCore);
        //m_CombatCenterUI?.UpdatePanel(m_UnitCore);
        //m_CombatSkillUI?.UpdatePanel(m_UnitCore);
        //m_CombatMiniMap?.UpdatePanel(m_UnitCore);
        //m_CombatCenterLowerUI?.UpdatePanel(m_UnitCore);
        //m_CombatTopStatusUI?.UpdatePanel(m_UnitCore);
        //m_CombatCrosshairUI?.UpdatePanel(m_UnitCore);
        //m_CombatUIScreenEffect?.UpdatePanel(m_UnitCore);
        //m_CombatTrainUI?.UpdatePanel(m_UnitCore);
    }


    public void OnEnterVehicle(UnitCore unitCore)
    {
        //m_UnitCore = unitCore;
        //m_CombatPlayerTopUI?.OnEnterVehicle(m_UnitCore);
        //m_CombatCenterUI?.OnEnterVehicle(m_UnitCore);
        //m_CombatSkillUI?.OnEnterVehicle(m_UnitCore);
        //m_CombatMiniMap?.OnEnterVehicle(m_UnitCore);
        //m_CombatCenterLowerUI?.OnEnterVehicle(m_UnitCore);
        //m_CombatTopStatusUI?.OnEnterVehicle(m_UnitCore);
        //m_CombatCrosshairUI?.OnEnterVehicle(m_UnitCore);
        //m_CombatUIScreenEffect?.OnEnterVehicle(m_UnitCore);
        //m_CombatTrainUI?.OnEnterVehicle(m_UnitCore);
    }

    public void ShowCombatUI(bool show)
    {
        if (m_CanvasGroup == null)
            return;
        if (m_CanvasGroupOverlay == null)
            return;
        //m_CanvasGroup.interactable = show;
        //m_CanvasGroup.blocksRaycasts = show;

        //m_CanvasGroupOverlay.interactable = show;
        //m_CanvasGroupOverlay.blocksRaycasts = show;
        float targetAlpha = show ? 1f : 0f;
        float duration = 0.5f; // fade duration in seconds

        m_CanvasGroup.DOFade(targetAlpha, duration).SetUpdate(true);
        m_CanvasGroupOverlay.DOFade(targetAlpha, duration).SetUpdate(true);

        //if (m_CanvasGroupOverlay == null)
       //    return;

        //m_CanvasGroupOverlay.interactable = show;
        //m_CanvasGroupOverlay.blocksRaycasts = show;
    }
}
