using System;
using UnityEngine;

//-----------------------------------
// LevelCombatPlayerControl
//-----------------------------------
public class LevelCombatPlayerControl
{
    public enum ControlMode
    {
        None = 0,
        UnitNormal = 1,
        UseSkill = 2,
        UseItem = 3,
    }
    private readonly LevelCombatLevelManager m_Manager;
    // 控制状态开关
    //private bool m_bEnableControl = true;       // 总体允许（由剧情/暂停外部控制）
    //private bool m_bRotate = true;              // 允许旋转
    //private bool m_bFireAndMovement = true;     // 允许射击与移动
    private bool m_bSavingAmmoMode = false;     // 省弹模式（影响 AI 开火/UI 指示）
    private ControlMode m_CurrentControlMode = ControlMode.UnitNormal;
    public LevelCombatPlayerControl(LevelCombatLevelManager manager)
    {
        m_Manager = manager;
        /*
        // 示例：长按 7 键 → 召回机甲；轻按 7 键 → 切到机甲控制
        GameMain.Instance.StartDelayedCall(1, () =>
        {
            GlobalInputManager.Instance.SetHold(GlobalInputManager.CtrlButton.KEY_F1, 1.0f,
            onHold: () => { CallbackWanderMech(); },
            null,
            onCancel: () => { SwitchToSlotControlUnit(6); },
            triggerOnce: true);
        });
        */
    }

    //-----------------------------------
    // 生命周期驱动（由 Manager.Update 调用）
    //-----------------------------------
    public void Tick()
    {
        UpdateSystemInput();
        // 暂停时是否屏蔽输入：交由外部统一判断，这里默认只在非暂停时处理
        if (!GameMain.Instance.IsPauseGame())
        {
            UpdateControllerInput();
        }
    }
    public void UpdateSystemInput()
    {
        // 菜单
        if (GlobalInputManager.Instance.m_ESCKeyDown)
        {
            GameCommonUI.Instance.m_MenuPanel.Show(!GameCommonUI.Instance.m_MenuPanel.IsShow());
        }

        // 省弹模式
        if (GlobalInputManager.Instance.m_TabKeyDown)
        {
            SwitchFiringMode(!GetSavingFiringMode());

            ItemPromptPanel ItemPanel = LevelUIManager.Instance.m_CommonUI.m_ItemPromptPanel;
            if (ItemPanel.IsAnimating()) { return; }
            ItemPanel.Show_Backpack();
            if (ItemPanel.IsShown())
            {
                GameMain.Instance.PauseGame(false);
                LevelPostProcessManager.Instance.SetMenuOpen(false);
                LevelUIManager.Instance.m_CommonUI.m_QuickbarPanel.transform.SetParent(LevelUIManager.Instance.m_CommonUI.transform);
                ItemPanel.HidePop(0.5f);
                GameMain.Instance.RequestLockCursor(true, GameMain.LockLevel.ItemPanel);
                GameMain.Instance.RequestBlockInput(false, GameMain.LockLevel.ItemPanel);
            }

            else
            {
                GameMain.Instance.PauseGame(true);
                LevelPostProcessManager.Instance.SetMenuOpen(true);
                LevelUIManager.Instance.m_CommonUI.m_QuickbarPanel.transform.SetParent(ItemPanel.GetRoot());
                ItemPanel.ShowPop(0.5f);
                GameMain.Instance.RequestLockCursor(false, GameMain.LockLevel.ItemPanel);
                GameMain.Instance.RequestBlockInput(true, GameMain.LockLevel.ItemPanel);
            }

        }
    }
    //-----------------------------------
    // 玩家按键入口（仅处理“一级指令”）
    //-----------------------------------
    public void UpdateControllerInput()
    {
        
        /*
        // 列车移动
        if (GlobalInputManager.Instance.m_ZKeyDown)
        {
            HoverTrainSwitchMovement();
        }
        if (GlobalInputManager.Instance.m_HKeyDown)
        {
            HoverTrainSwitchAncher();
        }
        */
        /*
        // 机甲长任务（跟随列车）
        if (GlobalInputManager.Instance.m_HKeyDown)
        {
            UpdateWanderMechCommand();
        }
        */
        // 槽位切换（0~5 炮塔）
        ///*
        if (GlobalInputManager.Instance.m_F2KeyDown) { SwitchToSlotControlUnit(0); }
        else if (GlobalInputManager.Instance.m_F3KeyDown) { SwitchToSlotControlUnit(1); }
        else if (GlobalInputManager.Instance.m_F4KeyDown) { SwitchToSlotControlUnit(2); }
        else if (GlobalInputManager.Instance.m_F5KeyDown) { SwitchToSlotControlUnit(3); }
        else if (GlobalInputManager.Instance.m_F6KeyDown) { SwitchToSlotControlUnit(4); }
        else if (GlobalInputManager.Instance.m_F7KeyDown) { SwitchToSlotControlUnit(5); }

        else if (GlobalInputManager.Instance.m_F1KeyDown) { SwitchToSlotControlUnit(6); }

        else if (GlobalInputManager.Instance.m_ZKeyDown) { SwitchTrainMove(); }
        //else if (GlobalInputManager.Instance.m_HKeyDown) { LevelUnitManager.Instance.GetWanderMech().GetMechSystem().StartManualRecall(5.0f); }
        //*/
    }

    private void SwitchTrainMove()
    {
        LevelUnitManager.Instance.GetHoverTrain().GetHoverTrainSubSystem().ToggleTrainCommandRunning();
    }

    //-----------------------------------
    // 指定槽位切换控制权（0-5 炮塔，6 机甲）
    //-----------------------------------
    public void SwitchToSlotControlUnit(int index)
    {
        UnitCore ucPlayer = LevelUnitManager.Instance.GetPlayerPilot();
        PilotSystem pilot = ucPlayer != null ? ucPlayer.GetPilotSystem() : null;
        if (pilot == null) return;

        if (index < 6)
        {
            System.Collections.Generic.List<UnitCore> turrets = LevelUnitManager.Instance.GetTurrets();
            if (index >= 0 && index < turrets.Count)
            {
                UnitCore nextUnit = turrets[index];
                if (nextUnit != null && !nextUnit.GetBasicSystem().IsDead())
                {
                    pilot.SwitchToVehicle(nextUnit);
                }
            }
        }
        else if (index == 6)
        {
            UnitCore mech = LevelUnitManager.Instance.GetWanderMech();
            if (mech != null
                && !mech.GetBasicSystem().IsDead()
                && mech.GetBasicSystem().CanAttack()
                && mech.GetBasicSystem().CanMove())
            {
                pilot.SwitchToVehicle(mech);
            }
        }
    }
    //-----------------------------------
    //召回机甲
    //-----------------------------------
    public void CallbackWanderMech()
    {
        MechMountToTrain(true);
    }
    //-----------------------------------
    // 机甲锚定到列车（或解除）
    //-----------------------------------
    public void MechMountToTrain(bool b)
    {
        UnitCore train = LevelUnitManager.Instance.GetHoverTrain();
        HoverTrainSubSystem trainSys = train != null ? train.GetHoverTrainSubSystem() : null;
        //trainSys.EnableInteract(!b);
        UnitCore mech = LevelUnitManager.Instance.GetWanderMech();
        if (mech == null) return;
        MountSystem mountSys = mech.GetMountSystem();
        //AIMovementSystem aiMovSys = mech.GetAIMovementSystem();
        if (train != null && trainSys != null && mountSys != null && b)
        {
            mountSys.Mount(trainSys.GetHoverTrainAttachment().m_MechSlot.transform);
            //aiMovSys.SetPosition(trainSys.GetHoverTrainAttachment().m_MechSlot.transform.position);
            //aiMovSys.Anchor(trainSys.GetHoverTrainAttachment().m_MechSlot.transform);
        }
        else if (mountSys != null)
        {
            mountSys.Mount(null);
            //aiMovSys.Anchor(null);
        }
    }
    public void MechMoveToTrain()
    {
        UnitCore mech = LevelUnitManager.Instance.GetWanderMech();
        if (mech == null) return;
        UnitCore train = LevelUnitManager.Instance.GetHoverTrain();
        HoverTrainSubSystem trainSys = train != null ? train.GetHoverTrainSubSystem() : null;
        if (train != null && trainSys != null)
        {
            mech.GetPlayerMoveSystem().SetPosition(trainSys.GetHoverTrainAttachment().m_MechSlot.transform.position);
            //aiMovSys.SetPosition(trainSys.GetHoverTrainAttachment().m_MechSlot.transform.position);
            //aiMovSys.Anchor(trainSys.GetHoverTrainAttachment().m_MechSlot.transform);
        }
    }
    /*
    //-----------------------------------
    // H 键行为：若机甲处于 AI 状态，给其团队下达“跟随列车”的长任务
    //-----------------------------------
    public void UpdateWanderMechCommand()
    {
        UnitCore mech = LevelUnitManager.Instance.GetWanderMech();
        if (mech == null) return;

        if (LevelUnitManager.Instance.GetCurrentControl() != mech)
        {
            UnitCore train = LevelUnitManager.Instance.GetHoverTrain();
            PawnAISystem pawnAI = mech.GetPawnAISystem();
            if (pawnAI != null && train != null)
            {
                ITeamLongTermTaskParam param =
                    TeamLongTermTaskBase.CreateTeamLongTermTaskWithParams(
                        TeamLongTermTaskBase.CreateTeamLongTermTaskParam.CreateFollowTask(
                            train.transform, new Vector2(20.0f, 20.0f)));
                pawnAI.GetTeam().RequestAssignTeamTask(param);
            }
        }
    }
    */



    //-----------------------------------
    // 列车移动开关
    //-----------------------------------
    /*
    public void HoverTrainSwitchMovement()
    {
        UnitCore train = LevelUnitManager.Instance.GetHoverTrain();
        if (train == null) return;
        HoverTrainSubSystem trainSys = train.GetHoverTrainSubSystem();
        if (trainSys != null)
        {
            trainSys.SwitchMovement();
        }
    }
    public void HoverTrainSwitchAncher()
    {
        UnitCore train = LevelUnitManager.Instance.GetHoverTrain();
        if (train == null) return;
        HoverTrainSubSystem trainSys = train.GetHoverTrainSubSystem();
        if (trainSys != null)
        {
            trainSys.SwitchAnchor();
        }
    }
    */
    //-----------------------------------
    // 省弹模式（影响 UI 指示与 AI 开火）
    //-----------------------------------
    public void SwitchFiringMode(bool v)
    {
        m_bSavingAmmoMode = v;
        if (LevelUIManager.Instance != null
            && LevelUIManager.Instance.m_CombatUI != null
            && LevelUIManager.Instance.m_CombatUI.m_ControlStatusPanel != null)
        {
            //LevelUIManager.Instance.m_CombatUI.m_ControlStatusPanel.UpdateAllowFire(!m_bSavingAmmoMode);
        }
    }
    public bool GetSavingFiringMode()
    {
        return m_bSavingAmmoMode;
    }



    public ControlMode GetCurrentControlMode()
    {
        return m_CurrentControlMode;
    }
    public void SetCurrentControlMode(ControlMode cm)
    {
        m_CurrentControlMode = cm;
    }

    public void SetMechControlLocked(bool v)
    {
        if(v)
        {
            LevelUnitManager.Instance.GetWanderMech().GetActionAbilitySystem().Apply((int)(
            ActionAbilitySystem.AbilityAction.Move |
            ActionAbilitySystem.AbilityAction.Turn |
            ActionAbilitySystem.AbilityAction.Fire |
            ActionAbilitySystem.AbilityAction.UseSkill),
            ActionAbilitySystem.AbilityOp.Block);
        }
        else
        {
            LevelUnitManager.Instance.GetWanderMech().GetActionAbilitySystem().Apply((int)(
            ActionAbilitySystem.AbilityAction.Move |
            ActionAbilitySystem.AbilityAction.Turn |
            ActionAbilitySystem.AbilityAction.Fire |
            ActionAbilitySystem.AbilityAction.UseSkill),
            ActionAbilitySystem.AbilityOp.Unblock);
        }
    }

    //-----------------------------------
    // 控制项开关（不改变总体 m_bEnableControl）
    //-----------------------------------
    //public void EnableControl(bool bRotate, bool bFireAndMovement)
    //{
    //    m_bRotate = bRotate;
    //    m_bFireAndMovement = bFireAndMovement;
    //}

    //-----------------------------------
    // 查询是否允许玩家控制（并回传旋转/射击移动两个子开关）
    //-----------------------------------
    //public bool IsEnableControl(out bool bRotate, out bool bFireAndMovement)
    //{
    //    bRotate = m_bRotate;
    //    bFireAndMovement = m_bFireAndMovement;
    //    return m_bEnableControl;
    //}

    //-----------------------------------
    // 外部（剧情/暂停）统一启用/禁用总控
    //-----------------------------------
    //public void SetMasterEnable(bool enable)
    //{
    //    m_bEnableControl = enable;
    //}
}
