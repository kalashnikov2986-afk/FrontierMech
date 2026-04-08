using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------------
// 与玩家拾取绑定的载具系统
// (武器 + 内部武器背包 + 弹夹逻辑)
//-----------------------------------------
public partial class LootBindSystem : UnitSystemBase
{
    // 绑定对象 & 背包引用
    protected LootDataInstance m_MechDataInstance;              // 机甲Loot
    //protected InventoryDataInstance m_MechInventoryDataInstance; // 机甲Loot背包（武器内置容器）
    protected InventoryDataInstance m_PlayerInventory;          // 玩家背包（退弹兜底）
    private readonly List<SkillGrantEntry> m_TempGrantedSkills = new List<SkillGrantEntry>();

    protected override void OnInitialize() { }
    protected override void OnUninitialize() { }

    protected override void OnUnitSystemAwake()
    {
        base.OnUnitSystemAwake();
        LevelEventManager.Instance.Subscribe(m_UnitCore, CustomEventData.EventType.InventroyChangeEvent, OnLootEquipChange);
    }

    protected override void OnUnitSystemDestroy()
    {
        LevelEventManager.Instance?.Unsubscribe(m_UnitCore, CustomEventData.EventType.InventroyChangeEvent, OnLootEquipChange);
        base.OnUnitSystemDestroy();
    }
    private void OnLootEquipChange(CustomEventData data)
    {
        InventroyChangeEventData evt = (InventroyChangeEventData)data;
        if (m_MechDataInstance == null)
            return;
        if (evt.m_DestLootInstance == m_MechDataInstance.GetInnerInventory() ||
           evt.m_SrcLootInstance == m_MechDataInstance.GetInnerInventory())
        {
            BasicSystem basicSystem = m_UnitCore.GetBasicSystem();
            if (basicSystem != null)
                basicSystem.RecalculateStats();

            SkillSystem skillSystem = m_UnitCore.GetSkillSystem();
            if (skillSystem != null)
            {
                CollectGrantedSkills(m_TempGrantedSkills);
                skillSystem.SetGrantedSkillsFromLoot(m_TempGrantedSkills);
            }
        }
    }

    // 统一给 BasicSystem 收集装备 modifiers
    public void CollectLootModifiers(List<StatModifier> outList)
    {
        if (outList == null || m_MechDataInstance == null)
            return;

        DataAssetLoot mechStatic = m_MechDataInstance.GetStaticData();
        if (mechStatic != null)
        {
            List<StatModifier> mechMods = mechStatic.GetStatModifiers();
            if (mechMods != null && mechMods.Count > 0)
                outList.AddRange(mechMods);
        }

        // 主/副武器也可能有属性加成
        if (m_MechDataInstance.GetInnerInventory() != null)
        {
            LootDataInstance primaryWeapon = m_MechDataInstance.GetInnerInventory().GetItemAt(GameConstants.m_MechPrimaryWeaponSlot);
            LootDataInstance secondaryWeapon = m_MechDataInstance.GetInnerInventory().GetItemAt(GameConstants.m_MechSecondaryWeaponSlot);
            LootDataInstance armorWeapon = m_MechDataInstance.GetInnerInventory().GetItemAt(GameConstants.m_MechArmorSlot);
            LootDataInstance baseWeapon = m_MechDataInstance.GetInnerInventory().GetItemAt(GameConstants.m_MechBaseSlot);
            LootDataInstance weaponWeapon = m_MechDataInstance.GetInnerInventory().GetItemAt(GameConstants.m_MechWeaponSlot);
       
            AppendLootInstanceModifiers(primaryWeapon, outList);
            AppendLootInstanceModifiers(secondaryWeapon, outList);
            AppendLootInstanceModifiers(armorWeapon, outList);
            AppendLootInstanceModifiers(baseWeapon, outList);
            AppendLootInstanceModifiers(weaponWeapon, outList);
        }
    }
    private void AppendLootInstanceModifiers(LootDataInstance inst, List<StatModifier> outList)
    {
        if (inst == null || outList == null)
            return;

        DataAssetLoot st = inst.GetStaticData();
        if (st == null)
            return;

        List<StatModifier> mods = st.GetStatModifiers();
        if (mods != null && mods.Count > 0)
            outList.AddRange(mods);
    }
    // 绑定武器:从机甲武器背包中读取武器
    public void SetBindLoot(LootDataInstance lootDataInstance)
    {
        m_MechDataInstance = lootDataInstance;
        m_PlayerInventory = m_MechDataInstance.GetInventoryDataInstance();
        LootDataInstance primaryWeapon = m_MechDataInstance.GetInnerInventory().GetItemAt(GameConstants.m_MechPrimaryWeaponSlot);
        LootDataInstance secondaryWeapon = m_MechDataInstance.GetInnerInventory().GetItemAt(GameConstants.m_MechSecondaryWeaponSlot);

        if (primaryWeapon != null)
            BindWeapon(GameConstants.BodyPartIndex.PrimarySlot, primaryWeapon);

        if (secondaryWeapon != null)
            BindWeapon(GameConstants.BodyPartIndex.SecondarySlot, secondaryWeapon);
        
        BasicSystem basicSystem = m_UnitCore.GetBasicSystem();
        if (basicSystem != null)
            basicSystem.RecalculateStats();

        SkillSystem skillSystem = m_UnitCore.GetSkillSystem();
        if (skillSystem != null)
        {
            CollectGrantedSkills(m_TempGrantedSkills);
            skillSystem.SetGrantedSkillsFromLoot(m_TempGrantedSkills);
        }
        
    }
    
    public LootDataInstance GetMechDataInstance()
    {
        return m_MechDataInstance;
    }
    public void CollectGrantedSkills(List<SkillGrantEntry> outList)
    {
        if (outList == null)
            return;

        outList.Clear();

        if (m_MechDataInstance == null)
            return;

        InventoryDataInstance inner = m_MechDataInstance.GetInnerInventory();
        if (inner == null)
            return;

        LootDataInstance chip0 = inner.GetItemAt(GameConstants.m_TrainSkillSlot_0);
        AppendGrantedSkillsFromItem(chip0, outList, GameConstants.m_TrainSkillSlot_0, GlobalInputManager.CtrlButton.Q_KEY);

        LootDataInstance chip1 = inner.GetItemAt(GameConstants.m_TrainSkillSlot_1);
        AppendGrantedSkillsFromItem(chip1, outList, GameConstants.m_TrainSkillSlot_1, GlobalInputManager.CtrlButton.E_KEY);
    }

    private void AppendGrantedSkillsFromItem(LootDataInstance inst, List<SkillGrantEntry> outList, int slotIndex, GlobalInputManager.CtrlButton overrideHotkey = GlobalInputManager.CtrlButton.KEY_MAX)
    {
        if (inst == null)
            return;

        DataAssetLoot st = inst.GetStaticData();
        if (st == null)
            return;

        List<SkillGrantEntry> grants = st.GetGrantedSkills();
        if (grants == null || grants.Count == 0)
            return;

        float durability = inst.GetDurability();

        for (int i = 0; i < grants.Count; i++)
        {
            SkillGrantEntry g = grants[i];
            if(overrideHotkey != GlobalInputManager.CtrlButton.KEY_MAX)
            {
                g.m_Hotkey = overrideHotkey;
            }
            if (g == null || g.m_Skill == null)
                continue;
            outList.Add(g);
        }
    }

    public InventoryDataInstance GetInventory() { return m_PlayerInventory; }
}
