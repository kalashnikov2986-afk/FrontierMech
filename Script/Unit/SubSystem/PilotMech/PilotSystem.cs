using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------------
// 驾驶员
//-----------------------------------------
public class PilotSystem : UnitSystemBase
{
    protected VehicleSystem m_EnteredVehicle; // 当前玩家进入的载具
    public PilotAttachment m_PilotAttachment; // 玩家附件
    private bool m_bAiming;
    private bool m_bLeftAiming;
    private bool m_bRightAiming;
    protected override void OnInitialize()
    {
        InitialEnterSelf();
    }
    protected override void OnUninitialize()
    {

    }
    protected override void OnUnitSystemAwake()
    {
        base.OnUnitSystemAwake();
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.EnterVehicleEvent, OnEnterVehicle);
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.ControllerInputEvent, OnControllerInput);
        // 初始化玩家和单位附件
        m_PilotAttachment = GetUnitCore().GetComponent<PilotAttachment>();
    }

    protected override void OnUnitSystemStart()
    {
        base.OnUnitSystemStart();
    }

    protected override void OnUnitSystemDestroy()
    {
        base.OnUnitSystemDestroy();
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.EnterVehicleEvent, OnEnterVehicle);
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.ControllerInputEvent, OnControllerInput);
    }
    // 更新方法
    protected override void OnUnitSystemUpdate()
    {
        if (!IsGamePlayPhase())
            return;
        base.OnUnitSystemUpdate();
    }

    // 获取当前载具
    public VehicleSystem GetVehicle() { return m_EnteredVehicle; }
    private void OnEnterVehicle(CustomEventData arg)
    {
        EnterVehicleEventData evt = (EnterVehicleEventData)arg;
        if(evt.m_Pilot != m_UnitCore)
        {
            Debug.LogError("OnEnterVehicle");
            return;
        }
            
        if (!evt.m_bInitialEnter &&(  m_EnteredVehicle == null || evt.m_Vehicle != m_EnteredVehicle.GetUnitCore()))
        {
            Debug.LogError("OnEnterVehicle");
            return;
        }
        //这里的消息是相反的，进入驾驶载具相当与退出机甲载具
        if (evt.m_Enter)
        {
            //单位管理器注册玩家单位
            LevelUnitManager.Instance.RegisterUnit(GetUnitCore());
            // 显示玩家角色
            m_UnitCore.gameObject.SetActive(true);
            m_EnteredVehicle = null;
            // 将摄像机目标切换回玩家
            LevelCameraManager.Instance.SetUnitCore(GetUnitCore());
            m_UnitCore.GetAttachment().m_BodyRotateYawNode.GetComponentInChildren<TransformSync>().SetSyncSource(LevelCameraManager.Instance.m_Camera.transform);

            //LevelCameraManager.Instance.GetTransformSync().SetPosSmooth(true);
        }
        else
        {
            //单位管理器注销玩家单位
            LevelUnitManager.Instance.UnregisterUnit(GetUnitCore());
            //隐藏玩家角色
            m_UnitCore.SetActive(false);
        }
    }
    //外部接口
    public bool TryEnter(UnitCore unitVehicle)
    {
        if (!m_UnitCore.IsInitialize())
        {
            //非运行时创建的单位
            m_UnitCore.Initialize(GameConstants.GetUnitSideByLayer(m_UnitCore.gameObject.layer));
        }
        if (m_EnteredVehicle != null) 
            return false;
        if (unitVehicle == null)
            return false;
        VehicleSystem vehicleSys = unitVehicle.GetVehicleSystem();
        if (!vehicleSys.CanEnterVehicle())
            return false;
        
        EnterVehicle(vehicleSys);
        
        return true;
    }
    //外部接口
    public void TryExit()
    {
        if (m_EnteredVehicle == null)
            return;
        ExitVehicle();
    }

    public void SwitchToVehicle(UnitCore unitVehicle)
    {
        if (!unitVehicle)
            return;
        if(m_EnteredVehicle != null && m_EnteredVehicle == unitVehicle.GetVehicleSystem())
            return;
        TryExit();
        TryEnter(unitVehicle);
    }

    // 玩家进入载具的方法
    private void EnterVehicle(VehicleSystem vehicle)
    {
        LevelUnitManager.Instance.OnPreEnterVehicle(vehicle.GetUnitCore());
        m_EnteredVehicle = vehicle;
        LevelUnitManager.Instance.SetCurrentControl(vehicle.GetUnitCore());
        //这里的消息是相反的，进入驾驶载具相当与退出机甲载具
        m_UnitCore.Dispatch(CustomEventData.EventType.EnterVehicleEvent, new EnterVehicleEventData() { m_Enter = false, m_Pilot = m_UnitCore, m_Vehicle = vehicle.GetUnitCore() });
        m_EnteredVehicle.GetUnitCore().Dispatch(CustomEventData.EventType.EnterVehicleEvent, new EnterVehicleEventData() {m_Enter = true, m_Pilot = m_UnitCore, m_Vehicle = vehicle.GetUnitCore()});
        LevelUnitManager.Instance.OnPostEnterVehicle(vehicle.GetUnitCore());

        LevelUIManager.Instance.m_CombatUI.m_GameUnitListPanel.UpdateIcon();

    }
    // 玩家退出载具的方法
    private void ExitVehicle()
    {
        LevelUnitManager.Instance.OnPreExitVehicle(m_EnteredVehicle.GetUnitCore());
        LevelUnitManager.Instance.SetCurrentControl(m_UnitCore);
        VehicleSystem veh = m_EnteredVehicle;
        //这里的消息是相反的，进入驾驶载具相当与退出机甲载具
        m_UnitCore.Dispatch(CustomEventData.EventType.EnterVehicleEvent, new EnterVehicleEventData() { m_Enter = true, m_Pilot = m_UnitCore, m_Vehicle = veh.GetUnitCore() });
        veh.GetUnitCore().Dispatch(CustomEventData.EventType.EnterVehicleEvent, new EnterVehicleEventData() { m_Enter = false, m_Pilot = m_UnitCore, m_Vehicle = veh.GetUnitCore() });
        UnitCore uc = veh.GetUnitCore();
        m_EnteredVehicle = null;
        LevelUnitManager.Instance.OnPostExitVehicle(uc);
    }
    //初始化进入自己
    private void InitialEnterSelf()
    {
        // 将摄像机目标切换回玩家
        LevelUnitManager.Instance.SetCurrentControl(m_UnitCore);
        //LevelCameraManager.Instance.SetUnitCore(GetUnitCore());
        //m_UnitCore.GetAttachment().m_BodyRotateYawNode.GetComponent<TransformSync>().SetSyncSource(LevelCameraManager.Instance.m_Camera.transform);

        m_UnitCore.Dispatch(CustomEventData.EventType.EnterVehicleEvent, new EnterVehicleEventData() { m_Enter = true, m_Pilot = m_UnitCore, m_Vehicle = null, m_bInitialEnter = true });

    }

    public void LoadToPilotPt(Transform m_PilotPt)
    {
        if(m_PilotPt)
            m_UnitCore.SetParent(m_PilotPt);
        else
            m_UnitCore.SetParent(LevelUnitManager.Instance.GetRootNode());
        if (m_PilotPt)
            m_UnitCore.ResetPos();
    }

    private void OnControllerInput(CustomEventData arg)
    {
        ControllerInputEventData evt = (ControllerInputEventData)arg;

        //LevelCombatLevelManager.Instance.m_LevelCombatPlayerControl.IsEnableControl(out bool bRotate, out bool bFireAndMovement);
        if (!GameMain.Instance.IsInputEnable())
            return;

        // 例：V 键按下切换视角（保留在 ControlSystem 更合理）
        if (evt.primaryButton == GlobalInputManager.CtrlButton.V_KEY && evt.bDown == 1)
        {
            // LevelCameraManager.Instance.SetCameraView(...);
        }
        if (evt.primaryButton == GlobalInputManager.CtrlButton.RMB)
        {
            if (evt.bDown == 1)
            {
                m_UnitCore.GetPlayerAnimatorSystem().PlayAnimBool(AnimatorNameID.ParamName.Aim, true);
                m_bRightAiming = true;
            }
            else if (evt.bDown == 0)
            {
                m_UnitCore.GetPlayerAnimatorSystem().PlayAnimBool(AnimatorNameID.ParamName.Aim, false);
                m_bRightAiming = false;
            }
        }
        if (evt.primaryButton == GlobalInputManager.CtrlButton.LMB )
        {
            if(evt.bDown == 1)
            {
                m_UnitCore.GetPlayerAnimatorSystem().PlayAnimBool(AnimatorNameID.ParamName.Aim, true);
                m_bLeftAiming = true;
            }
            else if(evt.bDown == 0)
            {
                m_UnitCore.GetPlayerAnimatorSystem().PlayAnimBool(AnimatorNameID.ParamName.Aim, false);
                m_bLeftAiming = false;
            }
        }
        m_bAiming = m_bLeftAiming || m_bRightAiming;
    }

    public bool IsAiming()
    {
        return m_bAiming;
    }
}
