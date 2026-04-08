using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------------
//  载具
//-----------------------------------------
public class VehicleSystem : UnitSystemBase
{
    //private float m_LastTimeEntering = float.NegativeInfinity; // 上次进入载具的时间
    //private float m_LastNoticeFireTime = float.NegativeInfinity;
    private PilotSystem m_EnteredPilot;
    protected override void OnInitialize()
    {

    }
    protected override void OnUninitialize()
    {
        m_EnteredPilot = null;
    }
    // 初始化方法
    protected override void OnUnitSystemAwake()
    {
        base.OnUnitSystemAwake();
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.EnterVehicleEvent, OnEnterVehicle);
    }
    protected override void OnUnitSystemDestroy()
    {
        base.OnUnitSystemDestroy();
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.EnterVehicleEvent, OnEnterVehicle);
    }
    // 更新方法
    protected override void OnUnitSystemUpdate()
    {
        if (!IsGamePlayPhase())
            return;
        base.OnUnitSystemUpdate();
    }
    private void OnEnterVehicle(CustomEventData arg)
    {
        EnterVehicleEventData evt = (EnterVehicleEventData)arg;
        EnableSubSystem(evt.m_Enter);
        if (evt.m_Enter)
        {
            Debug.Assert(evt.m_Vehicle == m_UnitCore);
            Debug.Assert(m_EnteredPilot == null);
            //m_LastTimeEntering = Time.time;// 记录进入时间
            GetUnitCore().gameObject.tag = "Player";// 设置载具为玩家单位
            // 订阅事件：死亡、伤害、武器发射等
            m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.DeadEvent, OnDead);
            m_EnteredPilot = evt.m_Pilot.GetPilotSystem();
            m_EnteredPilot.LoadToPilotPt(m_UnitCore.GetAttachment().m_PilotPt);
            // 设置摄像机目标为当前载具
            LevelCameraManager.Instance.SetUnitCore(m_UnitCore);
            // 设置摄像机旋转节点同步
            m_UnitCore.GetAttachment().m_BodyRotateYawNode.GetComponentInChildren<TransformSync>().SetSyncSource(LevelCameraManager.Instance.m_Camera.transform);
            //bool smoothPos = ((int)m_UnitCore.GetUnitData().m_UnitTypeMask & (int)GameConstants.UnitTypeMask.Moveable) > 0;
            //LevelCameraManager.Instance.GetTransformSync().SetPosSmooth(smoothPos);
        }
        else
        {

            GetUnitCore().gameObject.tag = "Untagged";// 恢复单位标签
            Debug.Assert(m_EnteredPilot != null);// 确保有飞行员在载具中
            // 取消事件订阅
            m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.DeadEvent, OnDead);

            // 恢复飞行员对象的父对象
            m_EnteredPilot.LoadToPilotPt(null);
            m_EnteredPilot = null;
            m_UnitCore.GetAttachment().m_BodyRotateYawNode.GetComponentInChildren<TransformSync>().SetSyncSource(null);
        }
    }
    //事件响应
    private void OnDead(CustomEventData eventData)
    {
        if (m_EnteredPilot != null)
        {
            m_EnteredPilot.TryExit();// 如果飞行员在载具中，触发飞行员退出载具逻辑
        }
    }

    // 检查是否可以退出载具
    public bool CanExitVehicle() { return m_EnteredPilot != null; }
    // 检查是否可以进入载具
    public bool CanEnterVehicle() { return m_EnteredPilot == null; }
    public UnitCore GetPilot() { return m_EnteredPilot?.GetUnitCore(); }
}
