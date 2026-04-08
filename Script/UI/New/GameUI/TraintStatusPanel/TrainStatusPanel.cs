using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

//-----------------------------------
// TrainStatusPanel
//-----------------------------------
public class TrainStatusPanel : GenericPanelBase
{
    [Header("Base Progress")]
    [SerializeField]
    private GenericProgressUI m_TrainHP;
    [SerializeField]
    private GenericProgressUI m_TrainShield;

    [Header("Train Runtime UI")]
    [SerializeField]
    private TextMeshProUGUI m_ModeText;
    [SerializeField] private LocalizeStringEvent m_ModeTextLocale;

    [SerializeField]
    private TextMeshProUGUI m_StatusText;
    
    [SerializeField] private LocalizeStringEvent m_StatusTextLocale;

    [SerializeField]
    private List<Image> m_ColorChangeImages;

    [SerializeField]
    private Color m_DefaultTextColor = Color.white;


    //-----------------------------------
    // Awake
    //-----------------------------------
    protected override void Awake()
    {
        base.Awake();
        UpdateTrainStatus();
    }

    //-----------------------------------
    // UpdateTrainStatus
    //-----------------------------------
    public void UpdateTrainStatus()
    {
        HoverTrainSubSystem train = GetTrainSubSystem();
        if (train == null)
        {
            return;
        }

        BasicSystem basicSystem = train.GetUnitCore().GetBasicSystem();

        float curHP = basicSystem.GetDynamicData().m_CurHealth.Cur;
        float maxHP = basicSystem.GetDynamicData().m_CurHealth.Max;

        float curShield = basicSystem.GetDynamicData().m_CurShield.Cur;
        float maxShield = basicSystem.GetDynamicData().m_CurShield.Max;

        if (m_TrainHP != null)
        {
            m_TrainHP.SetValue(curHP, maxHP, false, curHP > maxHP);
        }

        if (m_TrainShield != null)
        {
            m_TrainShield.SetValue(curShield, maxShield, false, curShield > maxShield);
        }
    }

    //-----------------------------------
    // ApplyTrainSnapshot
    //-----------------------------------
    public void ApplyTrainSnapshot(TrainUIRuntimeSnapshot snapshot)
    {
        if (snapshot == null)
        {
            return;
        }
        string statusText = "Train_Cruise";
        if (snapshot.m_EscortSpeedState == HoverTrainSubSystem.EscortSpeedState.EscortSlow)
        {
            statusText = "Train_Escort_Near";
        }
        //    ? "Train_Cruise_Title"
       //     : "Train_Cruise_Title";
        string modeText = "Train_Cruise_Title";

        
        Color stateColor = GetTrainStateColor(snapshot);

        if (snapshot.m_StopReason == HoverTrainSubSystem.TrainStopReason.HoldCommand)
        {
            statusText = "Train_CommandStop";
        }
        else if (snapshot.m_StopReason == HoverTrainSubSystem.TrainStopReason.ObjectiveStop)
        {
            statusText = "Train_Reach_Text";
        }
        else if (snapshot.m_StopReason == HoverTrainSubSystem.TrainStopReason.EscortOutOfRange)
        {
            statusText = "Train_Escort_Far";
        }
        else if (snapshot.m_StopReason == HoverTrainSubSystem.TrainStopReason.WaitingForNextSpline)
        {
            statusText = "已停止：等待前方路线";
        }
        if (snapshot.m_IsUnderAttack)
        {
            statusText = "Train_UnderAttackSlow";
            PlayFlashScale();
        }
        m_ModeText.color = stateColor;
        if (m_ModeTextLocale != null)
        {
            m_ModeTextLocale.StringReference.TableEntryReference = modeText;
            m_ModeTextLocale.RefreshString();
        }

        m_StatusText.color = m_DefaultTextColor;
        if (m_StatusTextLocale != null)
        {
            m_StatusTextLocale.StringReference.TableEntryReference = statusText;
            m_StatusTextLocale.RefreshString();
        }

        for (int i = 0; i < m_ColorChangeImages.Count; i++)
        {
            if (m_ColorChangeImages[i] != null)
            {
                Color oldColor = m_ColorChangeImages[i].color;
                Color newColor = stateColor;
                newColor.a = oldColor.a;
                m_ColorChangeImages[i].color = newColor;
            }
        }
    }

    //-----------------------------------
    // Helpers
    //-----------------------------------
    private HoverTrainSubSystem GetTrainSubSystem()
    {
        UnitCore trainUnit = GetTrainUnitCore();
        if (trainUnit == null)
        {
            return null;
        }

        return trainUnit.GetHoverTrainSubSystem();
    }

    private UnitCore GetTrainUnitCore()
    {
        if (LevelUnitManager.Instance == null)
        {
            return null;
        }

        return LevelUnitManager.Instance.GetHoverTrain();
    }

    //-----------------------------------
    // Get Train State Color
    //-----------------------------------
    private Color GetTrainStateColor(TrainUIRuntimeSnapshot snapshot)
    {
        if (GameConstants.Instance == null)
        {
            return Color.white;
        }

        if (snapshot.m_StopReason == HoverTrainSubSystem.TrainStopReason.ObjectiveStop)
        {
            return GameConstants.Instance.m_IndicatorObjectiveOrangeColor;
        }

        if (snapshot.m_StopReason == HoverTrainSubSystem.TrainStopReason.EscortOutOfRange)
        {
            return GameConstants.Instance.m_IndicatorEscortFarAmberColor;
        }

        if (snapshot.m_StopReason == HoverTrainSubSystem.TrainStopReason.WaitingForNextSpline)
        {
            return GameConstants.Instance.m_IndicatorWaitingSplineColor;
        }

        if (snapshot.m_StopReason == HoverTrainSubSystem.TrainStopReason.HoldCommand)
        {
            return GameConstants.Instance.m_IndicatorHoldRedColor;
        }
        //if (snapshot.m_IsUnderAttack)
        //{
        //    return GameConstants.Instance.m_IndicatorUnderAttackColor;
        //}
        return GameConstants.Instance.m_IndicatorMoveBlueColor;
    }
}