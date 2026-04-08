using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// HoverTrainUISystem
// HoverTrain UI交互
//-----------------------------------
public class HoverTrainUISystem : UnitSystemBase
{
    //-----------------------------------
    // Train UI Runtime Event
    //-----------------------------------
    private TrainUIRuntimeSnapshot m_LastTrainUISnapshot;
    protected override void OnInitialize()
    {
        //LevelUIManager.Instance.m_CombatUI.m_InteractionPanel.HidePrompt();
    }

    protected override void OnUninitialize()
    {
    }
    protected override void OnUnitSystemAwake()
    {
        base.OnUnitSystemAwake();
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.DamageEvent, OnDamage);
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.TrainUIStateEvent, OnTrainUIStateEvent);
    }
    protected override void OnUnitSystemDestroy()
    {
        base.OnUnitSystemDestroy();
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.DamageEvent, OnDamage);
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.TrainUIStateEvent, OnTrainUIStateEvent);
    }
    protected override void OnUnitSystemUpdate()
    {
        base.OnUnitSystemUpdate();
    }
    private void OnDamage(CustomEventData eventData)
    {
        DamageEventData evt = eventData as DamageEventData;
        if (evt == null)
        {
            return;
        }

        if (LevelUIManager.Instance == null || LevelUIManager.Instance.m_CombatUI == null)
        {
            return;
        }

        //--------------------------------------------------
        // 1) 玩家当前控制单位的中心面板
        //--------------------------------------------------
        if (LevelUnitManager.Instance.GetCurrentControl() == GetUnitCore())
        {
            if (GetUnitCore() == LevelUnitManager.Instance.GetWanderMech()
                || GetUnitCore() == LevelUnitManager.Instance.GetPlayerPilot())
            {
                if (evt.m_DmgToHP != 0)
                {
                    LevelUIManager.Instance.m_CombatUI.m_CenterPanelPanel.UpdateHP(
                        m_UnitCore.GetBasicSystem().GetDynamicData().m_CurHealth.Cur,
                        m_UnitCore.GetBasicSystem().GetDynamicData().m_CurHealth.Max,
                        false
                    );

                    if (evt.m_DmgToHP < 0)
                        LevelUIManager.Instance.m_CombatUI.m_ScreenDamagePanel.PlayHpDecrease();
                    else
                        LevelUIManager.Instance.m_CombatUI.m_ScreenDamagePanel.PlayHpIncrease();
                }

                if (evt.m_DmgToShield != 0)
                {
                    LevelUIManager.Instance.m_CombatUI.m_CenterPanelPanel.UpdateShield(
                        m_UnitCore.GetBasicSystem().GetDynamicData().m_CurShield.Cur,
                        m_UnitCore.GetBasicSystem().GetDynamicData().m_CurShield.Max,
                        false
                    );

                    if (evt.m_DmgToShield < 0)
                        LevelUIManager.Instance.m_CombatUI.m_ScreenDamagePanel.PlayShieldBreak();
                }
            }
        }

        //--------------------------------------------------
        // 2) 列车状态面板：收到伤害就立刻刷新，不等 TrainUIStateEvent
        //--------------------------------------------------
        if (GetUnitCore() == LevelUnitManager.Instance.GetHoverTrain())
        {
            if (evt.m_DmgToHP != 0 || evt.m_DmgToShield != 0)
            {
                TrainStatusPanel trainStatusPanel = GetTrainStatusPanel();
                if (trainStatusPanel != null)
                {
                    trainStatusPanel.UpdateTrainStatus();
                }
            }
        }
    }

    private void OnTrainUIStateEvent(CustomEventData eventData)
    {
        if (LevelUnitManager.Instance == null)
        {
            return;
        }
        TrainUIStateEventData evt = eventData as TrainUIStateEventData;
        if (evt == null || evt.m_Snapshot == null)
        {
            return;
        }

        if (evt.m_TrainUnit != LevelUnitManager.Instance.GetHoverTrain())
        {
            return;
        }

        TrainStatusPanel trainStatusPanel = GetTrainStatusPanel();
        bool stateChanged = m_LastTrainUISnapshot != null && !evt.m_Snapshot.IsSameState(m_LastTrainUISnapshot);

        trainStatusPanel.ApplyTrainSnapshot(evt.m_Snapshot);
        trainStatusPanel.UpdateTrainStatus();

        if (stateChanged)
        {
            ShowTrainStateToast(evt.m_Snapshot);
        }

        m_LastTrainUISnapshot = evt.m_Snapshot.Clone();
    }

    private void ShowTrainStateToast(TrainUIRuntimeSnapshot snapshot)
    {
        if (snapshot == null)
        {
            return;
        }

        if (GameCommonUI.Instance == null || GameCommonUI.Instance.m_TopToastPanel == null)
        {
            return;
        }

        string title = "Train_Cruise_Title";
        string content = "Train_Cruise";
        Color color = GetTrainStateColor(snapshot);

        if (snapshot.m_StopReason == HoverTrainSubSystem.TrainStopReason.HoldCommand)
        {
            title = "Train_Cruise_Title";
            content = "Train_CommandStop";
        }
        else if (snapshot.m_StopReason == HoverTrainSubSystem.TrainStopReason.ObjectiveStop)
        {
            title = "Train_Cruise_Title";
            content = "Train_Reach_Text";
        }
        else if (snapshot.m_StopReason == HoverTrainSubSystem.TrainStopReason.EscortOutOfRange)
        {
            title = "Train_Cruise_Title";
            content = "Train_Escort_Far";
        }
        else if (snapshot.m_StopReason == HoverTrainSubSystem.TrainStopReason.WaitingForNextSpline)
        {
            title = "Train_Cruise_Title";
            content = "Train_WaitingRoute";
        }
        //else if (snapshot.m_IsUnderAttack)
        //{
        //    title = "Train_Cruise_Title";
        //    content = "Train_UnderAttackSlow";
        //}
        else
        {
            if (snapshot.m_EscortSpeedState == HoverTrainSubSystem.EscortSpeedState.TransitFast)
            {
                title = "Train_Cruise_Title";
                content = "Train_Cruise";
            }
            else
            {
                title = "Train_Cruise_Title";
                content = "Train_Escort_Near";
            }
        }

        GameCommonUI.Instance.m_TopToastPanel.ShowTrainState(title, content, color, 1.2f);
    }
    private Color GetTrainStateColor(TrainUIRuntimeSnapshot snapshot)
    {
        if (GameConstants.Instance == null)
        {
            return Color.white;
        }
        if (snapshot == null)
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
        if (snapshot.m_IsUnderAttack)
        {
            return GameConstants.Instance.m_IndicatorUnderAttackColor;
        }
        return GameConstants.Instance.m_IndicatorMoveBlueColor;
    }
    private TrainStatusPanel GetTrainStatusPanel()
    {
        if (LevelUIManager.Instance == null)
        {
            return null;
        }

        if (LevelUIManager.Instance.m_CombatUI == null)
        {
            return null;
        }

        return LevelUIManager.Instance.m_CombatUI.m_TrainStatusPanel;
    }
}
