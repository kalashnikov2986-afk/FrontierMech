using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// UISystem
// UI交互
//-----------------------------------
public class UISystem : UnitSystemBase
{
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
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.EnterVehicleEvent, OnEnterVehicle);
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.DamageEvent, OnDamage);
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.FireEvent, OnFire);
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.ChangeWeaponEvent, OnSwitchWeapon);
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.CombatFeedEvent, OnCombatFeed);

    }
    protected override void OnUnitSystemDestroy()
    {
        base.OnUnitSystemDestroy();
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.DamageEvent, OnDamage);
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.EnterVehicleEvent, OnEnterVehicle);
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.FireEvent, OnFire);
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.ChangeWeaponEvent, OnSwitchWeapon);
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.CombatFeedEvent, OnCombatFeed);
        
    }
    protected override void OnUnitSystemUpdate()
    {
        base.OnUnitSystemUpdate();

        if (LevelUnitManager.Instance.GetCurrentControl() != GetUnitCore())
            return;


        LevelUIManager.Instance.m_CombatUI.m_ScreenDamagePanel.BeginEnemyProximityBatch();

        List<UnitCore> enemies = LevelUnitManager.Instance.GetUnitCoreBySideWithinDistance(
            GameConstants.Side.SideB | GameConstants.Side.SideC,
            GetUnitCore().GetPosition(),
            75.0f);

        Vector3 playerPos = GetUnitCore().GetPosition();
        Vector3 playerForward = LevelCameraManager.Instance.GetCamera().transform.forward;
        playerForward.y = 0f;

        if (playerForward.sqrMagnitude > 0.0001f)
        {
            playerForward.Normalize();

            for (int i = 0; i < enemies.Count; i++)
            {
                Vector3 enemyPos = enemies[i].transform.position;

                Vector3 toEnemy = enemyPos - playerPos;
                toEnemy.y = 0f;

                if (toEnemy.sqrMagnitude <= 0.0001f)
                {
                    continue;
                }

                toEnemy.Normalize();

                float dot = Vector3.Dot(playerForward, toEnemy);

                // 只有在身后时才显示
                if (dot < -0.15f)
                {
                    LevelUIManager.Instance.m_CombatUI.m_ScreenDamagePanel.PushEnemyProximity(
                        enemyPos,
                        playerPos,
                        playerForward);
                }
            }
        }

        LevelUIManager.Instance.m_CombatUI.m_ScreenDamagePanel.EndEnemyProximityBatch();

        //-----------------------------------
        // ✅ 武器过热：每帧刷新（冷却时也更新 UI）
        //-----------------------------------
        WeaponBodyPartBase weapon = GetCurrentFireWeaponBody();
        if (weapon != null)
        {
            WeaponCommon wc = weapon.GetWeaponCommon();
            if (wc != null && wc.m_WeaponData != null && wc.m_WeaponData.m_CommonWeaponData != null)
            {
                if (wc.m_WeaponData.m_CommonWeaponData.m_OverheatMax > 0.0f)
                {
                    float totalHeat = weapon.GetUnitCore().GetBasicSystem().GetHeatCapacity(wc.m_WeaponData.m_CommonWeaponData);

                    if(weapon.GetSlotIndex() == GameConstants.BodyPartIndex.PrimarySlot)
                        LevelUIManager.Instance.m_CombatUI.m_ControlStatusPanel.WeaponApplyInstant(0, wc.GetOverheatValue(), totalHeat);
                    else if (weapon.GetSlotIndex() == GameConstants.BodyPartIndex.SecondarySlot)
                        LevelUIManager.Instance.m_CombatUI.m_ControlStatusPanel.WeaponApplyInstant(1, wc.GetOverheatValue(), totalHeat);
                }
            }
        }

        if (m_UnitCore.GetUnitCoreType() != GameConstants.UnitCoreType.UnitCoreTypeControllable && m_UnitCore.GetUnitCoreType() != GameConstants.UnitCoreType.UnitCorePilot)
            return;

        LevelUIManager.Instance.m_CombatUI.m_CenterPanelPanel.UpdateFuel(
            m_UnitCore.GetBasicSystem().GetDynamicData().m_CurDash.Cur,
            m_UnitCore.GetBasicSystem().GetDynamicData().m_CurDash.Max,
            false
        );
    }
    private void OnEnterVehicle(CustomEventData arg)
    {
        EnterVehicleEventData evt = (EnterVehicleEventData)arg;
        EnableSubSystem(evt.m_Enter);
        if (evt.m_Enter)
        {
            WeaponBodyPartBase weaponNot = GetNotCurrentFireWeaponBody();
            if (weaponNot)
            {
                //武器面板
                ControlStatusPanel.InitializeWeaponParam cswParam = new ControlStatusPanel.InitializeWeaponParam();
                cswParam.m_WeaponBodyPart = weaponNot;
                LevelUIManager.Instance.m_CombatUI.m_ControlStatusPanel.InitializeWeapon(cswParam);

                WeaponData weaponData = weaponNot.GetWeaponCommon().m_WeaponData;
                float totalHeat = weaponNot.GetUnitCore().GetBasicSystem().GetHeatCapacity(weaponData.m_CommonWeaponData);
                if (weaponNot.GetSlotIndex() == GameConstants.BodyPartIndex.PrimarySlot)
                    LevelUIManager.Instance.m_CombatUI.m_ControlStatusPanel.WeaponApplyInstant(0, weaponNot.GetWeaponCommon().GetOverheatValue(), totalHeat);
                else if (weaponNot.GetSlotIndex() == GameConstants.BodyPartIndex.SecondarySlot)
                    LevelUIManager.Instance.m_CombatUI.m_ControlStatusPanel.WeaponApplyInstant(1, weaponNot.GetWeaponCommon().GetOverheatValue(), totalHeat);
                //技能
                SkillSystem skillSys = m_UnitCore.GetProxyUnitCore().GetSkillSystem();
                //SkillSystem skillSys = m_UnitCore.GetSkillSystem();
                List<SkillRuntime> skills = skillSys.GetPlayerSkills();
                ControlStatusPanel.InitializeSkillParam cssParam = new ControlStatusPanel.InitializeSkillParam();
                cssParam.m_Skills = skills;
                LevelUIManager.Instance.m_CombatUI.m_ControlStatusPanel.InitializeSkills(cssParam);

                //准心显示
                CrosshairPanel.InitializeParam chParam = new CrosshairPanel.InitializeParam();
                chParam.m_WeaponBodyPart = weaponNot;
                LevelUIManager.Instance.m_CombatUI.m_CrosshairPanel.Initialize(chParam);
            }
            //武器信息显示
            WeaponBodyPartBase weapon = GetCurrentFireWeaponBody();
            if (weapon)
            {
                //武器面板
                ControlStatusPanel.InitializeWeaponParam cswParam = new ControlStatusPanel.InitializeWeaponParam();
                cswParam.m_WeaponBodyPart = weapon;
                LevelUIManager.Instance.m_CombatUI.m_ControlStatusPanel.InitializeWeapon(cswParam);

                WeaponData weaponData = weapon.GetWeaponCommon().m_WeaponData;
                float totalHeat = weapon.GetUnitCore().GetBasicSystem().GetHeatCapacity(weaponData.m_CommonWeaponData);
                if (weapon.GetSlotIndex() == GameConstants.BodyPartIndex.PrimarySlot)
                    LevelUIManager.Instance.m_CombatUI.m_ControlStatusPanel.WeaponApplyInstant(0, weapon.GetWeaponCommon().GetOverheatValue(), totalHeat);
                else if (weapon.GetSlotIndex() == GameConstants.BodyPartIndex.SecondarySlot)
                    LevelUIManager.Instance.m_CombatUI.m_ControlStatusPanel.WeaponApplyInstant(1, weapon.GetWeaponCommon().GetOverheatValue(), totalHeat);
                //技能
                SkillSystem skillSys = m_UnitCore.GetProxyUnitCore().GetSkillSystem();
                //SkillSystem skillSys = m_UnitCore.GetSkillSystem();
                List<SkillRuntime> skills = skillSys.GetPlayerSkills();
                ControlStatusPanel.InitializeSkillParam cssParam = new ControlStatusPanel.InitializeSkillParam();
                cssParam.m_Skills = skills;
                LevelUIManager.Instance.m_CombatUI.m_ControlStatusPanel.InitializeSkills(cssParam);

                //准心显示
                CrosshairPanel.InitializeParam chParam = new CrosshairPanel.InitializeParam();
                chParam.m_WeaponBodyPart = weapon;
                LevelUIManager.Instance.m_CombatUI.m_CrosshairPanel.Initialize(chParam);
            }

            if (GetUnitCore() == LevelUnitManager.Instance.GetWanderMech()
            || GetUnitCore() == LevelUnitManager.Instance.GetPlayerPilot())
            {
                LevelUIManager.Instance.m_CombatUI.m_CenterPanelPanel.ShowFade(0.2f);

                LevelUIManager.Instance.m_CombatUI.m_CenterPanelPanel.UpdateHP(
                        m_UnitCore.GetBasicSystem().GetDynamicData().m_CurHealth.Cur,
                        m_UnitCore.GetBasicSystem().GetDynamicData().m_CurHealth.Max,
                        true
                        );

                LevelUIManager.Instance.m_CombatUI.m_CenterPanelPanel.UpdateShield(
                        m_UnitCore.GetBasicSystem().GetDynamicData().m_CurShield.Cur,
                        m_UnitCore.GetBasicSystem().GetDynamicData().m_CurShield.Max,
                        true
                        );
                LevelUIManager.Instance.m_CombatUI.m_CenterPanelPanel.UpdateFuel(
                        m_UnitCore.GetBasicSystem().GetDynamicData().m_CurDash.Cur,
                        m_UnitCore.GetBasicSystem().GetDynamicData().m_CurDash.Max,
                        true
                        );
            }
            else 
            {
                LevelUIManager.Instance.m_CombatUI.m_CenterPanelPanel.HideFade(0.2f);
            }
        }
        else
        {

        }
    }

    private void OnDamage(CustomEventData eventData)
    {
        if (LevelUnitManager.Instance.GetCurrentControl() != GetUnitCore())
            return;
        if (GetUnitCore() == LevelUnitManager.Instance.GetWanderMech()
            || GetUnitCore() == LevelUnitManager.Instance.GetPlayerPilot())
        {
            DamageEventData evt = (DamageEventData)eventData;// 将事件数据转换为 DamageEventData 类型
            if (evt != null)
            {
                if (evt.m_DmgToHP != 0)
                {
                    LevelUIManager.Instance.m_CombatUI.m_CenterPanelPanel.UpdateHP(
                        m_UnitCore.GetBasicSystem().GetDynamicData().m_CurHealth.Cur,
                        m_UnitCore.GetBasicSystem().GetDynamicData().m_CurHealth.Max,
                            false
                        );

                    //LevelUIManager.Instance.m_CombatUI.m_ScreenDamagePanel.PlayHitAngle(UnityEngine.Random.Range(0, 360.0f));
                    if(evt.m_DmgToHP < 0)
                    {
                        LevelUIManager.Instance.m_CombatUI.m_ScreenDamagePanel.PlayHpDecrease();

                        if(evt.m_DmgInfo.m_DamageDealer != null)
                            LevelUIManager.Instance.m_CombatUI.m_ScreenDamagePanel.PlayHit(evt.m_DmgInfo.m_DamageDealer.GetPosition(), m_UnitCore.GetPosition(), LevelCameraManager.Instance.GetCamera().transform.forward);
                    }
                    else
                        LevelUIManager.Instance.m_CombatUI.m_ScreenDamagePanel.PlayHpIncrease();
                    //if (bShow == 3)
                    //    ui.PlayHpIncrease();

                }

                if (evt.m_DmgToShield != 0)
                {
                    LevelUIManager.Instance.m_CombatUI.m_CenterPanelPanel.UpdateShield(
                        m_UnitCore.GetBasicSystem().GetDynamicData().m_CurShield.Cur,
                        m_UnitCore.GetBasicSystem().GetDynamicData().m_CurShield.Max,
                            false
                        );
                    if (evt.m_DmgToShield < 0)
                    {
                        LevelUIManager.Instance.m_CombatUI.m_ScreenDamagePanel.PlayShieldBreak();

                        if (evt.m_DmgInfo.m_DamageDealer != null)
                            LevelUIManager.Instance.m_CombatUI.m_ScreenDamagePanel.PlayHit(evt.m_DmgInfo.m_DamageDealer.GetPosition(), m_UnitCore.GetPosition(), LevelCameraManager.Instance.GetCamera().transform.forward);
                    }
                }
            }
        }
    }
    
    // 当武器发射或命中时的回调方法
    private void OnFire(CustomEventData arg0)
    {
        if (LevelUnitManager.Instance.GetCurrentControl() != GetUnitCore())
            return;
        FireEventData evt = (FireEventData)arg0;// 将事件数据转换为 FireEventData 类型
        if (evt != null)
        {
            WeaponBodyPartBase weapon = GetCurrentFireWeaponBody();
            if (weapon)
            {
                WeaponData weaponData = weapon.GetWeaponCommon().m_WeaponData;
                float totalHeat = weapon.GetUnitCore().GetBasicSystem().GetHeatCapacity(weaponData.m_CommonWeaponData);
                if (weapon.GetSlotIndex() == GameConstants.BodyPartIndex.PrimarySlot)
                    LevelUIManager.Instance.m_CombatUI.m_ControlStatusPanel.WeaponFire(0, weapon.GetWeaponCommon().GetOverheatValue(), totalHeat);
                else if (weapon.GetSlotIndex() == GameConstants.BodyPartIndex.SecondarySlot)
                    LevelUIManager.Instance.m_CombatUI.m_ControlStatusPanel.WeaponFire(1, weapon.GetWeaponCommon().GetOverheatValue(), totalHeat);
            }
            // 目标死亡
            if (evt.m_bFireToDead)
            {
                LevelUIManager.Instance.m_CombatUI?.m_CrosshairPanel.PlayDead();
            }
            // 目标命中
            else if (evt.m_bFireToDamage)
            {
                LevelUIManager.Instance.m_CombatUI?.m_CrosshairPanel.PlayHit();
            }
        }
    }
    /*
    private void OnReload(CustomEventData arg0)
    {
        if (LevelUnitManager.Instance.GetCurrentControl() != GetUnitCore())
            return;
        ReloadEventData evt = (ReloadEventData)arg0;// 将事件数据转换为 FireEventData 类型
        if (evt != null)
        {
            WeaponBodyPartBase weapon = m_UnitCore.GetSlotWeaponSystem().GetBodyWeaponBySlot(GameConstants.BodyPartIndex.PrimarySlot);
            if (weapon)
            {
                WeaponData weaponData = weapon.GetWeaponCommon().m_WeaponData;
                float totalHeat = weapon.GetUnitCore().GetBasicSystem().GetHeatCapacity(weaponData.m_CommonWeaponData, weapon.m_CalculateWeaponType);
                LevelUIManager.Instance.m_CombatUI.m_ControlStatusPanel.WeaponReload(weapon.GetWeaponCommon().GetOverheatValue(), totalHeat);
            }
        }
    }
    */
    public void UpdateInteraction(PlayerInteractionSystem.InteractState interactState, EntityBase curInteracting, EntityBase focusInteractable)
    {
        if (LevelUnitManager.Instance.GetCurrentControl() != GetUnitCore())
            return;
        // 驱动提示 UI
        if (interactState == PlayerInteractionSystem.InteractState.Interacting && curInteracting != null)
        {
            LevelUIManager.Instance.m_CombatUI.m_InteractionPanel.ShowPrompt(curInteracting, m_UnitCore.GetPlayerInteractionSystem());
        }
        else
        {
            if (focusInteractable != null)
            {
                LevelUIManager.Instance.m_CombatUI.m_InteractionPanel.ShowPrompt(focusInteractable, m_UnitCore.GetPlayerInteractionSystem());
            }
            else
            {
                LevelUIManager.Instance.m_CombatUI.m_InteractionPanel.HidePrompt();
            }
        }
    }

    public void StartInteractionProgress()
    {
        if (LevelUnitManager.Instance.GetCurrentControl() != GetUnitCore())
            return;
        LevelUIManager.Instance.m_CombatUI.m_InteractionPanel.StartProgress("", 1.0f);
    }

    public void StopInteractionProgress()
    {
        if (LevelUnitManager.Instance.GetCurrentControl() != GetUnitCore())
            return;
        LevelUIManager.Instance.m_CombatUI.m_InteractionPanel.StopProgress();
    }

    public void UpdateInteractionProgress(float rate)
    {
        if (LevelUnitManager.Instance.GetCurrentControl() != GetUnitCore())
            return;
        LevelUIManager.Instance.m_CombatUI.m_InteractionPanel.UpdateProgress(rate, 1.0f);
    }
    private WeaponBodyPartBase GetNotCurrentFireWeaponBody()
    {
        SlotWeaponSystem slotSys = m_UnitCore.GetSlotWeaponSystem();
        if (slotSys == null)
            return null;

        GameConstants.BodyPartIndex slot = slotSys.GetCurrentFireWeapon();
        if(slot == GameConstants.BodyPartIndex.PrimarySlot)
            slot = GameConstants.BodyPartIndex.SecondarySlot;
        else if(slot == GameConstants.BodyPartIndex.SecondarySlot)
            slot = GameConstants.BodyPartIndex.PrimarySlot;
        return slotSys.GetBodyWeaponBySlot(slot);
    }
    private WeaponBodyPartBase GetCurrentFireWeaponBody()
    {
        SlotWeaponSystem slotSys = m_UnitCore.GetSlotWeaponSystem();
        if (slotSys == null)
            return null;

        GameConstants.BodyPartIndex slot = slotSys.GetCurrentFireWeapon();
        return slotSys.GetBodyWeaponBySlot(slot);
    }

    private void OnSwitchWeapon(CustomEventData arg)
    {
        if (LevelUnitManager.Instance.GetCurrentControl() != GetUnitCore())
            return;

        ChangeWeaponEventData evt = (ChangeWeaponEventData)arg;
        if (evt == null)
            return;

        WeaponBodyPartBase weapon = m_UnitCore.GetSlotWeaponSystem().GetBodyWeaponBySlot(evt.m_Slot);
        if (weapon == null)
            return;

        // ✅ 重新绑定“当前武器”到 UI（图标/名称/参数/准心等）
        ControlStatusPanel.InitializeWeaponParam cswParam = new ControlStatusPanel.InitializeWeaponParam();
        cswParam.m_WeaponBodyPart = weapon;
        LevelUIManager.Instance.m_CombatUI.m_ControlStatusPanel.InitializeWeapon(cswParam);

        CrosshairPanel.InitializeParam chParam = new CrosshairPanel.InitializeParam();
        chParam.m_WeaponBodyPart = weapon;
        LevelUIManager.Instance.m_CombatUI.m_CrosshairPanel.Initialize(chParam);

        // ✅ 立刻刷新一次热量（避免等下一帧）
        WeaponCommon wc = weapon.GetWeaponCommon();
        if (wc != null && wc.m_WeaponData != null && wc.m_WeaponData.m_CommonWeaponData != null)
        {
            if (wc.m_WeaponData.m_CommonWeaponData.m_OverheatMax > 0.0f)
            {
                WeaponData weaponData = wc.m_WeaponData;
                float totalHeat = weapon.GetUnitCore().GetBasicSystem().GetHeatCapacity(weaponData.m_CommonWeaponData);
                if (weapon.GetSlotIndex() == GameConstants.BodyPartIndex.PrimarySlot)
                    LevelUIManager.Instance.m_CombatUI.m_ControlStatusPanel.WeaponApplyInstant(0, wc.GetOverheatValue(), totalHeat);
                else if (weapon.GetSlotIndex() == GameConstants.BodyPartIndex.SecondarySlot)
                    LevelUIManager.Instance.m_CombatUI.m_ControlStatusPanel.WeaponApplyInstant(1, wc.GetOverheatValue(), totalHeat);
            }
        }
    }
    private void OnCombatFeed(CustomEventData arg)
    {
        CombatFeedEventData evt = (CombatFeedEventData)arg;
        if (evt == null)
            return;
        if(evt.m_FeedType == CombatFeedType.Hit)
        {
            LevelUIManager.Instance.m_CommonUI.m_CombatFeedPanel.PushHit(evt.m_TargetUnit, evt.m_Amount);
        }
        else if (evt.m_FeedType == CombatFeedType.Kill)
        {
            LevelUIManager.Instance.m_CommonUI.m_CombatFeedPanel.PushKill(evt.m_TargetUnit, evt.m_Amount);
        }
        else if (evt.m_FeedType == CombatFeedType.Coverage)
        {
            LevelUIManager.Instance.m_CommonUI.m_CombatFeedPanel.PushCoverage(evt.m_TargetUnit, evt.m_Amount);
        }
        else if (evt.m_FeedType == CombatFeedType.HitShield)
        {
            LevelUIManager.Instance.m_CommonUI.m_CombatFeedPanel.PushHitShield(evt.m_TargetUnit, evt.m_Amount);
        }
    }
}
