using System.Collections.Generic;
using UnityEngine;
// -----------------------------
// - 负责玩家与场景中 Interactable 的交互（聚焦、开始/更新/停止）
// -----------------------------
public class PlayerInteractionSystem : UnitSystemBase
{
    // 交互数据
    protected EntityBase m_FocusInteractable = null;
    protected EntityBase m_CurInteracting = null;
    protected float m_UseKeyDownTime = Mathf.NegativeInfinity;
    protected bool m_UseKeyPressForExitMech = false;
    protected float m_CurTime;
    protected float m_MaxTime;

    // 触发器
    protected InteractorTrigger m_InteractorTrigger;

    // 状态
    public enum InteractState { Idle, Interacting }
    protected InteractState m_InteractState = InteractState.Idle;
    // —— 保险丝：避免重复订阅 / 保证成对解锁 ——
    private bool m_MoveGateLocked = false;    // 是否已对 Move 做过一次 Block

    protected override void OnInitialize()
    {
        m_InteractState = InteractState.Idle;
        m_FocusInteractable = null;
        m_CurInteracting = null;
        m_UseKeyDownTime = Mathf.NegativeInfinity;
        m_UseKeyPressForExitMech = false;
        m_CurTime = 0;
        m_MaxTime = 0;
        m_MoveGateLocked = false;
    }

    protected override void OnUninitialize() { }

    protected override void OnUnitSystemAwake()
    {
        base.OnUnitSystemAwake();
        m_InteractorTrigger = m_UnitCore.GetAttachment().m_Interactor;
        m_InteractorTrigger.SetUnitCore(m_UnitCore);
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.EnterVehicleEvent, OnEnterVehicle);
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.ControllerInputEvent, OnControllerInput);
    }
    protected override void OnUnitSystemDestroy()
    {
        base.OnUnitSystemDestroy();
        // 组件销毁前，确保交互收尾与解锁
        EnsureInteractionTerminated(true);
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.EnterVehicleEvent, OnEnterVehicle);
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.ControllerInputEvent, OnControllerInput);
    }
    protected override void OnUnitSystemUpdate()
    {
        base.OnUnitSystemUpdate();

        // 若当前不受玩家控制，但处于交互中，立刻收尾（防漏 Unblock）
        if (!m_UnitCore.GetBasicSystem().IsControlledByPlayer())
        {
            if (m_InteractState == InteractState.Interacting)
            {
                EnsureInteractionTerminated(true); // cancel = true
            }
            return;
        }

        // 刷新聚焦对象
        m_FocusInteractable = m_InteractorTrigger.GetClosestInteractable();

        m_UnitCore.GetUISystem().UpdateInteraction(m_InteractState, m_CurInteracting, m_FocusInteractable);
        
    }

    protected override void OnUnitSystemEnable(bool bEnable)
    {
        if (bEnable)
        {
            if (m_InteractorTrigger != null)
            {
                m_InteractorTrigger.gameObject.SetActive(true);
            }
        }
        else
        {
            // 系统被禁用时，确保交互被安全终止并解锁
            EnsureInteractionTerminated(true);
            if (m_InteractorTrigger != null)
            {
                m_InteractorTrigger.gameObject.SetActive(false);
            }
        }
    }
    // —— 封装开始/结束交互，集中管理 UI + Move 门控 ——
    private void BeginInteraction(EntityBase target, float totalTime)
    {
        m_MaxTime = totalTime;
        m_CurTime = 0;
        m_InteractState = InteractState.Interacting;
        m_CurInteracting = target;

        // 仅当尚未上锁时才 Block（防二次 Block）
        if (!m_MoveGateLocked)
        {
            m_UnitCore.GetActionAbilitySystem().Apply(
                (int)ActionAbilitySystem.AbilityAction.Move,
                ActionAbilitySystem.AbilityOp.Block);
            m_MoveGateLocked = true;
        }
        m_UnitCore.GetUISystem().StartInteractionProgress();
        //LevelUIManager.Instance.m_CombatUI.m_CombatCenterLowerUI
        //    .GetInteractionUI().StartProgress();
    }
    private void EnsureInteractionTerminated(bool cancel)
    {
        if (m_InteractState != InteractState.Interacting)
        {
            // 即使已不是交互中，也做一次幂等的解锁
            TryUnlockMoveGate();
            return;
        }

        // 尝试通知交互体
        if (m_CurInteracting != null)
        {
            if (cancel)
            {
                m_CurInteracting.StopInteract(this);
            }
            // 若不是取消但外部调用此函数，视作取消收尾；完成场景专走正常路径
        }

        m_CurInteracting = null;
        m_InteractState = InteractState.Idle;

        // UI 收尾
        m_UnitCore.GetUISystem().StopInteractionProgress();
        // LevelUIManager.Instance.m_CombatUI.m_CombatCenterLowerUI
        //    .GetInteractionUI().StopProgress();

        // Move 解锁（幂等）
        TryUnlockMoveGate();
    }

    private void TryUnlockMoveGate()
    {
        if (m_MoveGateLocked)
        {
            m_UnitCore.GetActionAbilitySystem().Apply(
                (int)ActionAbilitySystem.AbilityAction.Move,
                ActionAbilitySystem.AbilityOp.Unblock);
            m_MoveGateLocked = false;
        }
    }
    // -----------------------------
    //事件
    // -----------------------------
    private void OnEnterVehicle(CustomEventData eventData)
    {
        EnterVehicleEventData evt = (EnterVehicleEventData)eventData;
        EnableSubSystem(evt.m_Enter);
    }

    private void OnControllerInput(CustomEventData eventData)
    {
        if (!IsEnableSubSystem())
            return;
        // 战斗阶段是否允许输入
        //LevelCombatLevelManager.Instance.m_LevelCombatPlayerControl.IsEnableControl(out bool bRotate, out bool bFireAndMovement);
        if (!GameMain.Instance.IsInputEnable()) return;

        ControllerInputEventData evt = (ControllerInputEventData)eventData;

        // 按下开始
        if (evt.primaryButton == GlobalInputManager.CtrlButton.F_KEY && evt.bDown == 1)
        {
            if (m_InteractState == InteractState.Interacting) return;

            bool success = false;

            // 1) 先尝试聚焦对象
            if (m_FocusInteractable)
            {
                success = m_FocusInteractable.StartInteract(this, out float time, null);
                if (success)
                {
                    BeginInteraction(m_FocusInteractable, time);
                }
            }
        }
        // 长按更新
        else if (evt.primaryButton == GlobalInputManager.CtrlButton.F_KEY && evt.bDown == 2)
        {
            if (m_InteractState == InteractState.Interacting && m_CurInteracting != null)
            {
                if (m_CurInteracting.UpdateInteract(this, out float rate))
                {
                    m_UnitCore.GetUISystem().UpdateInteractionProgress(rate);
                    // 进度完成：正常完成 + 解锁
                    if (rate >= 1.0f)
                    {
                        m_CurInteracting.CompleteInteract(this);
                        m_CurInteracting = null;
                        m_InteractState = InteractState.Idle;
                        m_UnitCore.GetUISystem().StopInteractionProgress();
                        TryUnlockMoveGate();
                    }
                }
                else
                {
                    // 交互体拒绝继续：视作取消
                    EnsureInteractionTerminated(true);
                }
            }
        }
        // 抬起结束：取消
        else if (evt.primaryButton == GlobalInputManager.CtrlButton.F_KEY && evt.bDown == 0)
        {
            if (m_InteractState == InteractState.Interacting)
            {
                EnsureInteractionTerminated(true);
            }
        }
    }
}
