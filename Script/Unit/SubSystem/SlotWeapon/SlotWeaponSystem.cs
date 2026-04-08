using System;
using System.Collections.Generic;
using UnityEngine;
public class SlotWeaponSystem : UnitSystemBase
{
    protected Dictionary<GameConstants.BodyPartIndex, WeaponBodyPartSelector> m_AllSlots = new Dictionary<GameConstants.BodyPartIndex, WeaponBodyPartSelector>();
    protected RadarDetector m_RadarDetector;
    protected GameConstants.BodyPartIndex m_CurrentFireWeapon = GameConstants.BodyPartIndex.PrimarySlot;
    protected override void OnInitialize()
    {
        SyncLoadout();
    }
    protected override void OnUninitialize()
    {

    }
    protected override void OnUnitSystemAwake()
    {
        base.OnUnitSystemAwake();
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.EnterVehicleEvent, OnEnterVehicle);
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.ControllerInputEvent, OnControllerInput);
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.DownedEvent, OnDowned);
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.ReviveEvent, OnRevive);

    }
    protected override void OnUnitSystemDestroy()
    {
        base.OnUnitSystemDestroy();
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.EnterVehicleEvent, OnEnterVehicle);
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.ControllerInputEvent, OnControllerInput);
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.DownedEvent, OnDowned);
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.ReviveEvent, OnRevive);
    }
    public void LoadExistingWeapon()
    {
        PreloadWeaponToUnit editorLoader = m_UnitCore.GetComponent<PreloadWeaponToUnit>();
        if (editorLoader != null && editorLoader.m_Weapons != null)
        {
            foreach (PreloadWeaponToUnit.WeaponSlot slot in editorLoader.m_Weapons)
            {
                if (slot.weapon != null)
                {
                    slot.weapon.SetBodyPartIndex(slot.slot);
                    slot.weapon.SetUnitCore(m_UnitCore);
                    ClearSlot(slot.slot);
                    m_AllSlots[slot.slot] = slot.weapon;
                }
            }
        }
    }
    public WeaponBodyPartSelector LoadWeapon(GameConstants.BodyPartIndex index, GameObject prefab)
    {
        Transform parentNode = null;
        for (int i = 0; i < m_UnitCore.GetAttachment().m_WeaponSlots.Count; ++i)
        {
            if (m_UnitCore.GetAttachment().m_WeaponSlots[i].m_Slot == index)
            {
                parentNode = m_UnitCore.GetAttachment().m_WeaponSlots[i].m_SlotParent;
                break;
            }
        }

        WeaponBodyPartSelector weaponBodyPartSelector = null;
        if (parentNode != null)
        {
            GameObject item = GameObject.Instantiate(prefab, parentNode.position, parentNode.rotation, parentNode);
            weaponBodyPartSelector = item.GetComponent<WeaponBodyPartSelector>();
            weaponBodyPartSelector.SetBodyPartIndex(index);
            weaponBodyPartSelector.SetUnitCore(m_UnitCore);
            item.transform.localPosition = Vector3.zero;
            item.transform.localRotation = Quaternion.identity;
            ClearSlot(index);
            m_AllSlots[index] = weaponBodyPartSelector;
        }
        return weaponBodyPartSelector;
    }
    private void OnEnterVehicle(CustomEventData arg)
    {
        EnterVehicleEventData evt = (EnterVehicleEventData)arg;
        EnableSubSystem(evt.m_Enter);
        m_UnitCore.GetSlotWeaponSystem()?.EnableSubSystem(evt.m_Enter);
        m_UnitCore.GetSlotWeaponSystem()?.SetRadarDetector(evt.m_Enter ? LevelCameraManager.Instance.m_RadarDetector : null);
        m_UnitCore.GetSlotWeaponSystem()?.OnEnterPilot(evt.m_Pilot.GetPilotSystem(), evt.m_Enter);

        foreach (KeyValuePair<GameConstants.BodyPartIndex, WeaponBodyPartSelector> kv in m_AllSlots)
        {
            kv.Value.OnEnterVehicle(evt.m_Enter);
        }
    }
    private void OnControllerInput(CustomEventData arg)
    {
        ControllerInputEventData evt = (ControllerInputEventData)arg;

        //LevelCombatLevelManager.Instance.m_LevelCombatPlayerControl.IsEnableControl(out bool bRotate, out bool bFireAndMovement);
        if(!GameMain.Instance.IsInputEnable())
        {
            return;
        }
        if (!m_UnitCore.GetActionAbilitySystem().IsAllowed((int)
            (ActionAbilitySystem.AbilityAction.Fire
            | ActionAbilitySystem.AbilityAction.UseSkill)
            ))
            return;
        if (evt.primaryButton == GlobalInputManager.CtrlButton.KEY_1)
        {
            SetCurrentFireWeapon(GameConstants.BodyPartIndex.PrimarySlot);
        }
        else if (evt.primaryButton == GlobalInputManager.CtrlButton.KEY_2)
        {
            SetCurrentFireWeapon(GameConstants.BodyPartIndex.SecondarySlot);
        }
        else if(evt.primaryButton == GlobalInputManager.CtrlButton.LMB)
        {
            if(LevelCombatLevelManager.Instance.m_LevelCombatPlayerControl.GetCurrentControlMode() == LevelCombatPlayerControl.ControlMode.UnitNormal)
            {
                if (m_AllSlots.TryGetValue(m_CurrentFireWeapon, out WeaponBodyPartSelector weapon))
                {
                    weapon.GetCurSelectWeapon().OnControllerInput(evt.bDown);
                }
            }
        }
        /*
        else if (evt.primaryButton == GlobalInputManager.CtrlButton.SPACE_KEY)
        {
            if (m_AllSlots.TryGetValue(GameConstants.BodyPartIndex.SecondarySlot, out WeaponBodyPartSelector weapon))
            {
                weapon.GetCurSelectWeapon().OnControllerInput(evt.bDown);
            }
        }
        */

    }
  
    public WeaponBodyPartBase GetBodyWeaponBySlot(GameConstants.BodyPartIndex slot)
    {
        if (m_AllSlots.TryGetValue(slot, out WeaponBodyPartSelector weapon))
        {
            return weapon.GetCurSelectWeapon();
        }
        return null;
    }
   
    public void SetRadarDetector(RadarDetector radar)
    {
        m_RadarDetector = radar;
        if(m_RadarDetector)
        {
            m_RadarDetector.m_UnitCore = m_UnitCore;
            foreach (KeyValuePair<GameConstants.BodyPartIndex, WeaponBodyPartSelector> kvp in m_AllSlots)
            {
                kvp.Value.SetRadar(m_RadarDetector);
            }
        }
    }

    protected override void OnUnitSystemEnable(bool bEnable)
    {
        base.OnUnitSystemEnable(bEnable);
    }
    public void LoadWeaponToSlot(GameConstants.BodyPartIndex index, GameObject gameObject)
    {
        ClearSlot(index);
        WeaponBodyPartSelector weapon = LoadWeapon(index, gameObject);
        weapon.GetCurSelectWeapon().GetWeaponCommon().ActiveWeapon(true);
    }
    public void ClearSlot(GameConstants.BodyPartIndex index)
    {
        if(m_AllSlots.TryGetValue(index, out WeaponBodyPartSelector weapon))
        {
            GameObject.Destroy(weapon.gameObject);
            m_AllSlots.Remove(index);
        }
    }
    public void SyncLoadout()
    {
        LootBindSystem lbs = m_UnitCore.GetLootBindSystem();
        if(lbs == null || lbs.GetMechDataInstance() == null)
        {
            return;
        }
        WeaponChannel weaponChannelPrimary = lbs.GetChannel(GameConstants.BodyPartIndex.PrimarySlot);
        WeaponChannel weaponChannelSecondary = lbs.GetChannel(GameConstants.BodyPartIndex.SecondarySlot);
        if(weaponChannelPrimary.m_PlayerWeaponData != null)
            LoadWeaponToSlot(GameConstants.BodyPartIndex.PrimarySlot, weaponChannelPrimary.m_PlayerWeaponData.m_ModelPrefab);
        else
            ClearSlot(GameConstants.BodyPartIndex.PrimarySlot);
        if (weaponChannelSecondary.m_PlayerWeaponData != null)
            LoadWeaponToSlot(GameConstants.BodyPartIndex.SecondarySlot, weaponChannelSecondary.m_PlayerWeaponData.m_ModelPrefab);
        else
            ClearSlot(GameConstants.BodyPartIndex.SecondarySlot);
    }
    public void OnEnterPilot(PilotSystem pilotSubSystem, bool bEnter)
    {
        foreach (KeyValuePair<GameConstants.BodyPartIndex, WeaponBodyPartSelector> kvp in m_AllSlots)
        {
            for(int i = 0; i < kvp.Value.m_Weapons.Count; ++i)
            {
                kvp.Value.m_Weapons[i].ResetState();
                if (bEnter)
                {
                    kvp.Value.m_Weapons[i].m_PitchNode?.SetSyncSource(LevelCameraManager.Instance.m_Camera.transform);
                }
                else
                {
                    
                    if (kvp.Value.m_Weapons[i].m_PitchNode)
                    {
                        kvp.Value.m_Weapons[i].m_PitchNode?.SetSyncSource(null);
                        kvp.Value.m_Weapons[i].m_PitchNode.transform.localRotation = Quaternion.identity;
                    }
                }
            }
        }
    }
    public void OnDowned(CustomEventData eventData)
    {
        DownedEventData evt = (DownedEventData)eventData;
        foreach (KeyValuePair<GameConstants.BodyPartIndex, WeaponBodyPartSelector> kvp in m_AllSlots)
        {
            for (int i = 0; i < kvp.Value.m_Weapons.Count; ++i)
            {
                if (kvp.Value.m_Weapons[i].m_PitchNode)
                {
                    kvp.Value.m_Weapons[i].m_PitchNode?.SetSyncSource(null);
                    kvp.Value.m_Weapons[i].m_PitchNode.transform.localRotation = Quaternion.identity;
                }
            }
        }
    }
    public void OnRevive(CustomEventData eventData)
    {
        ReviveEventData evt = (ReviveEventData)eventData;
        foreach (KeyValuePair<GameConstants.BodyPartIndex, WeaponBodyPartSelector> kvp in m_AllSlots)
        {
            for (int i = 0; i < kvp.Value.m_Weapons.Count; ++i)
            {
                if (LevelUnitManager.Instance.GetCurrentControl() == m_UnitCore)
                {
                    kvp.Value.m_Weapons[i].m_PitchNode?.SetSyncSource(LevelCameraManager.Instance.m_Camera.transform);
                }
            }
        }
    }
    public void SetCurrentFireWeapon(GameConstants.BodyPartIndex slot)
    {
        m_CurrentFireWeapon = slot;

        // 通知 UI / 其他系统：当前武器槽位变化
        ChangeWeaponEventData evt = new ChangeWeaponEventData();
        evt.m_Slot = slot;
        m_UnitCore.GetEventSystem().Dispatch(CustomEventData.EventType.ChangeWeaponEvent, evt);
    }
    public GameConstants.BodyPartIndex GetCurrentFireWeapon()
    {
        return m_CurrentFireWeapon;
    }
    public void SelectWeapon(GameConstants.BodyPartIndex slot, int index, bool bPlayFeedback)
    {
        m_AllSlots[slot].SetWeaponIndex(index, bPlayFeedback);
    }
    public int GetSelectWeapon(GameConstants.BodyPartIndex slot)
    {
        return m_AllSlots[slot].GetWeaponIndex();
    }
    public void EnableFire(GameConstants.BodyPartIndex index, bool v)
    {
        if(m_AllSlots.TryGetValue(index, out WeaponBodyPartSelector weapon))
        {
            weapon.EnableFire(v);
        }
    }
    public void PlayWeaponSkillFeedback(string feedbackName)
    {
        if (string.IsNullOrEmpty(feedbackName))
            return;
        if (m_AllSlots.TryGetValue(GameConstants.BodyPartIndex.PrimarySlot, out WeaponBodyPartSelector weapon))
        {
            FeedbackPlayer feedback = weapon.GetCurSelectWeapon().m_FeedbackDictionary.GetGenericFeedbackPlayer(feedbackName);
            bool controlledByPlayer = m_UnitCore.GetBasicSystem().IsControlledByPlayer();
            feedback?.PlayFeedback(new FeedbackParam() { m_bIsPlayerControl = controlledByPlayer });
        }
    }
    public WeaponSlotEntryTrans GetSlotEntryTrans(GameConstants.BodyPartIndex slot)
    {
        for (int i = 0; i < m_UnitCore.GetAttachment().m_WeaponSlots.Count; i++)
        {
            if (m_UnitCore.GetAttachment().m_WeaponSlots[i].m_Slot == slot)
            {
                return m_UnitCore.GetAttachment().m_WeaponSlots[i];
            }
        }
        return null;
    }
}
