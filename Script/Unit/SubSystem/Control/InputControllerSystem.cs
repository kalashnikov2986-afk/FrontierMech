using System;
using UnityEngine;
using static GameMain;

//-----------------------------------
// ControlSystem
// - 统一采集玩家输入（仅此处轮询）
// - 向 UnitEventSystem 派发 ControllerInputEvent
// - 可在此处理纯“视角/控制模式”类逻辑（例如 V 键）
//-----------------------------------
public class InputControllerSystem : UnitSystemBase
{
    protected override void OnInitialize() { }

    protected override void OnUninitialize() { }

    protected override void OnUnitSystemAwake()
    {
        base.OnUnitSystemAwake();
        // 如需处理输入后的二次逻辑（例如切视角），订阅事件即可
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.EnterVehicleEvent, OnEnterVehicle);
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.ControllerInputEvent, OnControllerInput);
    }
    protected override void OnUnitSystemDestroy()
    {
        base.OnUnitSystemDestroy();
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.EnterVehicleEvent, OnEnterVehicle);
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.ControllerInputEvent, OnControllerInput);
    }

    protected override void OnUnitSystemUpdate()
    {
        if (!IsGamePlayPhase())
            return;

        base.OnUnitSystemUpdate();
        if(!IsEnableSubSystem())
            return;
        UpdateControllerPolling();   // 统一只在这里轮询
    }
    private void OnEnterVehicle(CustomEventData arg)
    {
        EnterVehicleEventData evt = (EnterVehicleEventData)arg;
        EnableSubSystem(evt.m_Enter);
    }
    //-----------------------------------
    // 输入采集（统一轮询一次）
    //-----------------------------------
    private void UpdateControllerPolling()
    {
        // 建议用一个小助手统一派发，减少重复
        ProcessKey(GlobalInputManager.Instance.m_ESCKeyDown,
                   GlobalInputManager.Instance.m_ESCKeyUp,
                   GlobalInputManager.Instance.m_ESCKeyValue,
                   GlobalInputManager.CtrlButton.ESC_KEY);

        ProcessKey(GlobalInputManager.Instance.m_FKeyDown,
                   GlobalInputManager.Instance.m_FKeyUp,
                   GlobalInputManager.Instance.m_FKeyValue,
                   GlobalInputManager.CtrlButton.F_KEY);

        ProcessKey(GlobalInputManager.Instance.m_EKeyDown,
                   GlobalInputManager.Instance.m_EKeyUp,
                   GlobalInputManager.Instance.m_EKeyValue,
                   GlobalInputManager.CtrlButton.E_KEY);

        ProcessKey(GlobalInputManager.Instance.m_ReloadKeyDown,
                   GlobalInputManager.Instance.m_ReloadKeyUp,
                   GlobalInputManager.Instance.m_ReloadKeyValue,
                   GlobalInputManager.CtrlButton.RELOAD_KEY);

        ProcessKey(GlobalInputManager.Instance.m_SpaceKeyDown,
                   GlobalInputManager.Instance.m_SpaceKeyUp,
                   GlobalInputManager.Instance.m_SpaceKeyValue,
                   GlobalInputManager.CtrlButton.SPACE_KEY);

        ProcessKey(GlobalInputManager.Instance.m_QKeyDown,
                   GlobalInputManager.Instance.m_QKeyUp,
                   GlobalInputManager.Instance.m_QKeyValue,
                   GlobalInputManager.CtrlButton.Q_KEY);

        ProcessKey(GlobalInputManager.Instance.m_LeftMouseButtonDown,
                   GlobalInputManager.Instance.m_LeftMouseButtonUp,
                   GlobalInputManager.Instance.m_LeftMouseButtonValue,
                   GlobalInputManager.CtrlButton.LMB);

        ProcessKey(GlobalInputManager.Instance.m_MiddleMouseButtonDown,
                   GlobalInputManager.Instance.m_MiddleMouseButtonUp,
                   GlobalInputManager.Instance.m_MiddleMouseButtonValue,
                   GlobalInputManager.CtrlButton.MMB);

        ProcessKey(GlobalInputManager.Instance.m_RightMouseButtonDown,
                   GlobalInputManager.Instance.m_RightMouseButtonUp,
                   GlobalInputManager.Instance.m_RightMouseButtonValue,
                   GlobalInputManager.CtrlButton.RMB);

        ProcessKey(GlobalInputManager.Instance.m_VKeyDown,
                   GlobalInputManager.Instance.m_VKeyUp,
                   GlobalInputManager.Instance.m_VKeyValue,
                   GlobalInputManager.CtrlButton.V_KEY);

        ProcessKey(GlobalInputManager.Instance.m_DebugKeyDown,
                   GlobalInputManager.Instance.m_DebugKeyUp,
                   GlobalInputManager.Instance.m_DebugKeyValue,
                   GlobalInputManager.CtrlButton.DEBUG_KEY);

        ProcessKey(GlobalInputManager.Instance.m_EnterKeyDown,
                   GlobalInputManager.Instance.m_EnterKeyUp,
                   GlobalInputManager.Instance.m_EnterKeyValue,
                   GlobalInputManager.CtrlButton.ENTER_KEY);

        ProcessKey(GlobalInputManager.Instance.m_ShiftKeyDown,
                   GlobalInputManager.Instance.m_ShiftKeyUp,
                   GlobalInputManager.Instance.m_ShiftKeyValue,
                   GlobalInputManager.CtrlButton.SHIFT_KEY);

        ProcessKey(GlobalInputManager.Instance.m_ZKeyDown,
                   GlobalInputManager.Instance.m_ZKeyUp,
                   GlobalInputManager.Instance.m_ZKeyValue,
                   GlobalInputManager.CtrlButton.Z_KEY);

        ProcessKey(GlobalInputManager.Instance.m_GKeyDown,
                   GlobalInputManager.Instance.m_GKeyUp,
                   GlobalInputManager.Instance.m_GKeyValue,
                   GlobalInputManager.CtrlButton.G_KEY);

        ProcessKey(GlobalInputManager.Instance.m_HKeyDown,
                   GlobalInputManager.Instance.m_HKeyUp,
                   GlobalInputManager.Instance.m_HKeyValue,
                   GlobalInputManager.CtrlButton.H_KEY);

        ProcessKey(GlobalInputManager.Instance.m_1KeyDown,
                   GlobalInputManager.Instance.m_1KeyUp,
                   GlobalInputManager.Instance.m_1KeyValue,
                   GlobalInputManager.CtrlButton.KEY_1);

        ProcessKey(GlobalInputManager.Instance.m_2KeyDown,
                   GlobalInputManager.Instance.m_2KeyUp,
                   GlobalInputManager.Instance.m_2KeyValue,
                   GlobalInputManager.CtrlButton.KEY_2);

        ProcessKey(GlobalInputManager.Instance.m_3KeyDown,
                   GlobalInputManager.Instance.m_3KeyUp,
                   GlobalInputManager.Instance.m_3KeyValue,
                   GlobalInputManager.CtrlButton.KEY_3);

        ProcessKey(GlobalInputManager.Instance.m_4KeyDown,
                   GlobalInputManager.Instance.m_4KeyUp,
                   GlobalInputManager.Instance.m_4KeyValue,
                   GlobalInputManager.CtrlButton.KEY_4);

        ProcessKey(GlobalInputManager.Instance.m_5KeyDown,
                   GlobalInputManager.Instance.m_5KeyUp,
                   GlobalInputManager.Instance.m_5KeyValue,
                   GlobalInputManager.CtrlButton.KEY_5);

        ProcessKey(GlobalInputManager.Instance.m_6KeyDown,
                   GlobalInputManager.Instance.m_6KeyUp,
                   GlobalInputManager.Instance.m_6KeyValue,
                   GlobalInputManager.CtrlButton.KEY_6);

        ProcessKey(GlobalInputManager.Instance.m_7KeyDown,
                   GlobalInputManager.Instance.m_7KeyUp,
                   GlobalInputManager.Instance.m_7KeyValue,
                   GlobalInputManager.CtrlButton.KEY_7);

        ProcessKey(GlobalInputManager.Instance.m_8KeyDown,
                   GlobalInputManager.Instance.m_8KeyUp,
                   GlobalInputManager.Instance.m_8KeyValue,
                   GlobalInputManager.CtrlButton.KEY_8);

        ProcessKey(GlobalInputManager.Instance.m_9KeyDown,
                   GlobalInputManager.Instance.m_9KeyUp,
                   GlobalInputManager.Instance.m_9KeyValue,
                   GlobalInputManager.CtrlButton.KEY_9);

        ProcessKey(GlobalInputManager.Instance.m_0KeyDown,
                   GlobalInputManager.Instance.m_0KeyUp,
                   GlobalInputManager.Instance.m_0KeyValue,
                   GlobalInputManager.CtrlButton.KEY_0);

        ProcessKey(GlobalInputManager.Instance.m_F1KeyDown,
                   GlobalInputManager.Instance.m_F1KeyUp,
                   GlobalInputManager.Instance.m_F1KeyValue,
                   GlobalInputManager.CtrlButton.KEY_F1);

        ProcessKey(GlobalInputManager.Instance.m_F2KeyDown,
                   GlobalInputManager.Instance.m_F2KeyUp,
                   GlobalInputManager.Instance.m_F2KeyValue,
                   GlobalInputManager.CtrlButton.KEY_F2);

        ProcessKey(GlobalInputManager.Instance.m_F3KeyDown,
                   GlobalInputManager.Instance.m_F3KeyUp,
                   GlobalInputManager.Instance.m_F3KeyValue,
                   GlobalInputManager.CtrlButton.KEY_F3);

        ProcessKey(GlobalInputManager.Instance.m_F4KeyDown,
                   GlobalInputManager.Instance.m_F4KeyUp,
                   GlobalInputManager.Instance.m_F4KeyValue,
                   GlobalInputManager.CtrlButton.KEY_F4);

        ProcessKey(GlobalInputManager.Instance.m_F5KeyDown,
                   GlobalInputManager.Instance.m_F5KeyUp,
                   GlobalInputManager.Instance.m_F5KeyValue,
                   GlobalInputManager.CtrlButton.KEY_F5);

        ProcessKey(GlobalInputManager.Instance.m_F6KeyDown,
                   GlobalInputManager.Instance.m_F6KeyUp,
                   GlobalInputManager.Instance.m_F6KeyValue,
                   GlobalInputManager.CtrlButton.KEY_F6);

        ProcessKey(GlobalInputManager.Instance.m_F7KeyDown,
                   GlobalInputManager.Instance.m_F7KeyUp,
                   GlobalInputManager.Instance.m_F7KeyValue,
                   GlobalInputManager.CtrlButton.KEY_F7);

        ProcessKey(GlobalInputManager.Instance.m_F8KeyDown,
                   GlobalInputManager.Instance.m_F8KeyUp,
                   GlobalInputManager.Instance.m_F8KeyValue,
                   GlobalInputManager.CtrlButton.KEY_F8);

        ProcessKey(GlobalInputManager.Instance.m_F9KeyDown,
                   GlobalInputManager.Instance.m_F9KeyUp,
                   GlobalInputManager.Instance.m_F9KeyValue,
                   GlobalInputManager.CtrlButton.KEY_F9);

        ProcessKey(GlobalInputManager.Instance.m_F10KeyDown,
                   GlobalInputManager.Instance.m_F10KeyUp,
                   GlobalInputManager.Instance.m_F10KeyValue,
                   GlobalInputManager.CtrlButton.KEY_F10);

        ProcessKey(GlobalInputManager.Instance.m_F11KeyDown,
                   GlobalInputManager.Instance.m_F11KeyUp,
                   GlobalInputManager.Instance.m_F11KeyValue,
                   GlobalInputManager.CtrlButton.KEY_F11);

        ProcessKey(GlobalInputManager.Instance.m_F12KeyDown,
                   GlobalInputManager.Instance.m_F12KeyUp,
                   GlobalInputManager.Instance.m_F12KeyValue,
                   GlobalInputManager.CtrlButton.KEY_F12);
    }

    private void ProcessKey(bool down, bool up, bool hold, GlobalInputManager.CtrlButton button)
    {
        if (GameMain.Instance.IsPauseGame())
            return;

        if (down) DispatchCtrl(button, 1);
        if (up) DispatchCtrl(button, 0);
        if (hold) DispatchCtrl(button, 2);
    }

    private void DispatchCtrl(GlobalInputManager.CtrlButton button, int state01Hold)
    {
        if (GameMain.Instance.IsPauseGame())
        {
            return;
        }
        m_UnitCore.GetEventSystem().Dispatch(
            CustomEventData.EventType.ControllerInputEvent,
            new ControllerInputEventData(button, state01Hold)
        );
    }

    //-----------------------------------
    // 可在此处理“控制模式/视角”等通用逻辑
    //-----------------------------------
    private void OnControllerInput(CustomEventData arg)
    {
        ControllerInputEventData evt = (ControllerInputEventData)arg;

        if (!GameMain.Instance.IsInputEnable())
            return;
        //LevelCombatLevelManager.Instance.m_LevelCombatPlayerControl.IsEnableControl(out bool bRotate, out bool bFireAndMovement);
        //if (!bFireAndMovement)
        //    return;

        // 例：V 键按下切换视角（保留在 ControlSystem 更合理）
        if (evt.primaryButton == GlobalInputManager.CtrlButton.V_KEY && evt.bDown == 1)
        {
            // LevelCameraManager.Instance.SetCameraView(...);
        }
    }
}
