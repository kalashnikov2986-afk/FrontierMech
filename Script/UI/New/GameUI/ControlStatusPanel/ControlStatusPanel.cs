using FluffyUnderware.DevTools;
using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Analytics.IAnalytic;

//-----------------------------------
// ControlStatusPanel
// - 订阅 MechState 的事件（技能/武器/机甲切换）
// - 把事件翻译为对 ControlSkillUI / ControlWeaponUI 的局部刷新
// - 保留“持续开火节流反馈”逻辑
//-----------------------------------
public class ControlStatusPanel : GenericPanelBase
{
    public class InitializeWeaponParam
    {
        public WeaponBodyPartBase m_WeaponBodyPart;
    }
    public class InitializeSkillParam
    {
        public List<SkillRuntime> m_Skills;
    }


    [SerializeField]
    private GenericProgressUI[] m_Weapons;
    
    [SerializeField]
    private List<GenericItemUI> m_Skills;
    [SerializeField]
    private GenericItemUI m_UltimateSkill;
    private List<InitializeWeaponParam> m_InitWeaponParams = new List<InitializeWeaponParam>() { null,null};
    public InitializeSkillParam m_InitSkillParam;

    [SerializeField]
    public Sprite m_AllowFireIcon;
    [SerializeField]
    public Sprite m_ProhibitFireIcon;

    //-----------------------------------
    // 运行时 槽位状态
    //-----------------------------------
    private class SkillSlotState
    {
        public SkillRuntime m_Skill;
        public GenericItemUI m_UI;
        public bool m_LastExecuting;
        public float m_LastRemain;   // 上一帧剩余CD（>=0）
    }
    private readonly List<SkillSlotState> m_SkillSlots = new List<SkillSlotState>();
    private SkillSlotState m_UltSlot;   // 终极技能槽
    public void InitializeWeapon(InitializeWeaponParam param)
    {
        //改武器图标
        if (param.m_WeaponBodyPart.GetSlotIndex() == GameConstants.BodyPartIndex.PrimarySlot)
        {
            m_InitWeaponParams[0] = param;
            UpdateWeaponUI(0, m_InitWeaponParams[0].m_WeaponBodyPart.GetWeaponCommon().m_WeaponData.m_WeaponUI);
            m_Weapons[1].transform.SetAsFirstSibling();
            m_Weapons[0].SetEnlarged(true);
            m_Weapons[1].SetEnlarged(false);
        }
        else if (param.m_WeaponBodyPart.GetSlotIndex() == GameConstants.BodyPartIndex.SecondarySlot)
        {
            m_InitWeaponParams[1] = param;
            UpdateWeaponUI(1, m_InitWeaponParams[1].m_WeaponBodyPart.GetWeaponCommon().m_WeaponData.m_WeaponUI);
            m_Weapons[0].transform.SetAsFirstSibling();
            m_Weapons[0].SetEnlarged(false);
            m_Weapons[1].SetEnlarged(true);
        }
    }
    //-----------------------------------
    // InitializeSkills：构建技能  槽位 的映射，并设置初始图标/热键/冷却可视
    //-----------------------------------
    public void InitializeSkills(InitializeSkillParam param)
    {
        m_InitSkillParam = param;

        // 清理旧状态
        m_SkillSlots.Clear();
        m_UltSlot = null;

        // 先分拣：终极技能（非自动冷却）与普通技能（自动冷却）
        List<SkillRuntime> normalSkills = new List<SkillRuntime>();
        SkillRuntime ult = null;

        for (int i = 0; i < m_InitSkillParam.m_Skills.Count; ++i)
        {
            SkillRuntime sr = m_InitSkillParam.m_Skills[i];
            if (sr == null || sr.GetSkillData() == null)
                continue;

            // 终极：m_bAutomaticCoolDown == false；其余为普通
            if (sr.GetSkillData().m_SkillIndex == SkillData.SkillIndex.UltimateSkill)
            {
                // 若存在多个非自动冷却，取第一个为终极，其余按普通处理
                ult = sr;
            }
            else if(sr.GetSkillData().m_SkillIndex == SkillData.SkillIndex.NormalSkill)
            {
                normalSkills.Add(sr);
            }
        }

        //-----------------------------------
        // 普通技能 m_Skills 槽位（按顺序填充）
        //-----------------------------------
        List<string> hotkeyIndices = new List<string> {"Q","E"}; // UI热键数字：1,2,3...
        string ultimateHotkey = "V";
        int hotkeyIndex = 0;
        for (int uiIdx = 0; uiIdx < m_Skills.Count; ++uiIdx)
        {
            GenericItemUI ui = m_Skills[uiIdx];
            SkillRuntime sr = (uiIdx < normalSkills.Count) ? normalSkills[uiIdx] : null;

            if (ui == null) continue;

            if (sr != null)
            {
                // 图标/热键
                ui.SetIcon(sr.GetSkillData().m_Icon);              // SkillData.m_Icon
                ui.SetHotkey(hotkeyIndices[hotkeyIndex].ToString());              // "1","2","3"...
                hotkeyIndex++;

                ui.SetNameLocale(sr.GetSkillData().m_DisplayName);

                // 初始冷却可视：可用→就绪；不可用→剩余时间启动遮罩
                float remain = Mathf.Clamp(sr.GetCurCooldownTimer(), 0f, sr.GetNextCooldownTime());
                if (remain > 0f) ui.StartCooldown(remain); else ui.ForceReady();

                // 记录槽位状态
                SkillSlotState slot = new SkillSlotState()
                {
                    m_Skill = sr,
                    m_UI = ui,
                    m_LastExecuting = sr.IsExecuting(),
                    m_LastRemain = remain
                };
                m_SkillSlots.Add(slot);
            }
            else
            {
                // 槽位闲置：清空显示
                ui.SetIcon(null);
                ui.SetHotkey(string.Empty);
            }
        }

        //-----------------------------------
        // 终极技能  m_UltimateSkill 槽位（若存在）
        //-----------------------------------
        if (m_UltimateSkill != null)
        {
            if (ult != null)
            {
                m_UltimateSkill.SetIcon(ult.GetSkillData().m_Icon);
                // 终极热键（可按你项目习惯修改，如 "R" / "Q" / "E"）
                m_UltimateSkill.SetHotkey(ultimateHotkey);
                m_UltimateSkill.SetNameLocale(ult.GetSkillData().m_DisplayName);
                float remainUlt = Mathf.Clamp(ult.GetNextCooldownTime(), 0f, ult.GetNextCooldownTime());
                if (remainUlt > 0f) m_UltimateSkill.StartCooldown(remainUlt); else m_UltimateSkill.ForceReady();

                m_UltSlot = new SkillSlotState()
                {
                    m_Skill = ult,
                    m_UI = m_UltimateSkill,
                    m_LastExecuting = ult.IsExecuting(),
                    m_LastRemain = remainUlt
                };
            }
            else
            {
                // 没有终极技能
                m_UltimateSkill.SetIcon(null);
                m_UltimateSkill.SetHotkey(string.Empty);
                m_UltSlot = null;
            }
        }
    }
    //-----------------------------------
    // UpdateSkillUI：逐槽同步执行态与CD态（仅 UI 表现，不改逻辑）
    //-----------------------------------
    private void UpdateSkillUI()
    {
        // 普通技能槽
        for (int i = 0; i < m_SkillSlots.Count; ++i)
        {
            SkillSlotState s = m_SkillSlots[i];
            if (s == null || s.m_Skill == null || s.m_UI == null) continue;

            bool executing = s.m_Skill.IsExecuting();
            float remain = Mathf.Clamp(s.m_Skill.GetCurCooldownTimer(), 0f, s.m_Skill.GetNextCooldownTime());

            // 执行高亮：执行中高亮，停止后还原
            if (executing != s.m_LastExecuting)
            {
                s.m_UI.SetHighlight(executing);

                // 执行 → 停止：若进入冷却（remain>0），启动遮罩倒计时；否则就绪闪光
                if (!executing)
                {
                    if (remain > 0f) s.m_UI.StartCooldown(remain);
                    else s.m_UI.ForceReady();
                }
            }

            // 冷却边沿：冷却刚开始（0→>0）或刚结束（>0→0）
            if (s.m_LastRemain <= 0f && remain > 0f)
            {
                s.m_UI.StartCooldown(remain);
            }
            else if (s.m_LastRemain > 0f && remain <= 0f)
            {
                s.m_UI.ForceReady();
            }

            s.m_LastExecuting = executing;
            s.m_LastRemain = remain;
        }

        // 终极技能槽
        if (m_UltSlot != null)
        {
            bool executing = m_UltSlot.m_Skill.IsExecuting();
            float remain = Mathf.Clamp(m_UltSlot.m_Skill.GetCurCooldownTimer(), 0f, m_UltSlot.m_Skill.GetNextCooldownTime());

            if (executing != m_UltSlot.m_LastExecuting)
            {
                m_UltSlot.m_UI.SetHighlight(executing);
                if (!executing)
                {
                    if (remain > 0f) m_UltSlot.m_UI.StartCooldown(remain);
                    else m_UltSlot.m_UI.ForceReady();
                }
            }

            if (m_UltSlot.m_LastRemain <= 0f && remain > 0f)
            {
                m_UltSlot.m_UI.StartCooldown(remain);
            }
            else if (m_UltSlot.m_LastRemain > 0f && remain <= 0f)
            {
                m_UltSlot.m_UI.ForceReady();
            }

            m_UltSlot.m_LastExecuting = executing;
            m_UltSlot.m_LastRemain = remain;
        }
    }

    //-----------------------------------
    // 自更新：不依赖外部驱动，每帧同步技能执行/冷却的 UI 表现
    //-----------------------------------
    private void Update()
    {
        if (m_InitSkillParam == null) return;
        UpdateSkillUI();
    }

    private void UpdateWeaponUI(int index, Sprite weaponUI)
    {
        m_Weapons[index].SetIconImage(weaponUI);


        UnitCore uc = LevelUnitManager.Instance.GetCurrentControl();
        if(uc != null)
        {
            LootBindSystem lbs = uc.GetLootBindSystem();
            InventoryDataInstance inv = lbs.GetInventory();
            LootAmmoType ammo = m_InitWeaponParams[index].m_WeaponBodyPart.GetWeaponCommon().m_WeaponData.m_CommonWeaponData.m_AmmoType;
            if (inv == null) return;
            LootDataInstance data = inv.GetItemAt(0);
            if (data == null) return;
            InventoryDataInstance interinv = data.GetInnerInventory();
            if (interinv != null)
            {
                int count = interinv.GetTotalAmmoCount(ammo, false);
                m_Weapons[index].SetTextOverride(count);
            }
                
        }
    }
        

    public void WeaponFire(int index, float currentAmmo, float totalAmmo)
    {

        UnitCore uc = LevelUnitManager.Instance.GetCurrentControl();
        if (uc != null)
        {
            LootBindSystem lbs = uc.GetLootBindSystem();
            InventoryDataInstance inv = lbs.GetInventory();
            LootAmmoType ammo = m_InitWeaponParams[index].m_WeaponBodyPart.GetWeaponCommon().m_WeaponData.m_CommonWeaponData.m_AmmoType;
            if (inv == null) return;
            LootDataInstance data = inv.GetItemAt(0);
            if (data == null) return;
            InventoryDataInstance interinv = data.GetInnerInventory();
            if (interinv != null)
            {
                int count = interinv.GetTotalAmmoCount(ammo, false);
                
                m_Weapons[index].SetValue(currentAmmo, totalAmmo, false, true);
                m_Weapons[index].SetTextOverride(count);
            }

        }

        //m_Weapons[index].SetValue(currentAmmo, totalAmmo, false, true);
    }
    public void WeaponReload(int index, float currentAmmo, float totalAmmo)
    {
        m_Weapons[index].SetValue(currentAmmo, totalAmmo, currentAmmo >= totalAmmo, currentAmmo >= totalAmmo);
    }

    public void WeaponApplyInstant(int index, float currentAmmo, float totalAmmo)
    {
        /*
        UnitCore uc = LevelUnitManager.Instance.GetCurrentControl();
        if (uc != null)
        {
            LootBindSystem lbs = uc.GetLootBindSystem();
            InventoryDataInstance inv = lbs.GetInventory();
            LootAmmoType ammo = m_InitWeaponParams[index].m_WeaponBodyPart.GetWeaponCommon().m_WeaponData.m_CommonWeaponData.m_AmmoType;
            if (inv == null) return;
            LootDataInstance data = inv.GetItemAt(0);
            if (data == null) return;
            InventoryDataInstance interinv = data.GetInnerInventory();
            if (interinv != null)
            {
                int count = interinv.GetTotalAmmoCount(ammo, false);

                m_Weapons[index].ApplyInstant(currentAmmo, totalAmmo);
                m_Weapons[index].SetTextOverride(count);
            }

        }
        */
        m_Weapons[index].ApplyInstant(currentAmmo, totalAmmo);
    }
    /*
    public void UpdateTrainAmmo()
    {
        HoverTrainSubSystem train = LevelUnitManager.Instance.GetHoverTrain().GetHoverTrainSubSystem();
        if (train == null)
            return;

        //float curLoad = train.GetCurrentAmmoLoad();
        //float maxLoad = train.GetMaxAmmoLoad();
        m_TrainAmmo.SetValue(curLoad, maxLoad, false, curLoad >= maxLoad);
    }
    */
}