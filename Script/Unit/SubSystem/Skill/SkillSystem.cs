using System;
using System.Collections.Generic;
using UnityEngine;
public class SkillSystem : UnitSystemBase
{
    protected SkillListData m_SkillListData;
    private readonly Dictionary<string, GameConstants.BodyPartIndex> m_Desired = new Dictionary<string, GameConstants.BodyPartIndex>();
    private readonly Dictionary<GlobalInputManager.CtrlButton, SkillRuntime> m_HotkeyToSkill = new Dictionary<GlobalInputManager.CtrlButton, SkillRuntime>();
    //skills
    protected Dictionary<string, SkillRuntime> m_Skills = new Dictionary<string, SkillRuntime>();
    protected SkillRuntime m_CurSkill;
    protected Action m_SkillEndCB;
    protected Action<SkillRuntime> m_UpdateCB;
    protected List<SkillRuntime> m_RetList = new List<SkillRuntime>();

    protected List<SkillRuntime> m_PlayerUseSkills = new List<SkillRuntime>();
    private float m_SkillAimAdjustmentAngle = 0;


    private readonly List<SkillGrantEntry> m_GrantedSkillsFromLoot = new List<SkillGrantEntry>();
    private readonly List<WeaponSlotEntrySkill> m_BaseSkillEntries = new List<WeaponSlotEntrySkill>();

    private bool m_bEnableSkill = true;

    //-----------------------------------
    // Hotkey Input Buffer (One-slot)
    //-----------------------------------
    [Header("Input Buffer (Hotkey)")]
    // 典型 0.10 ~ 0.20 秒；太长会“黏手”，太短没意义
    private float m_HotkeyBufferWindow = 0.15f;
    private bool m_bHasBufferedHotkey = false;
    private GlobalInputManager.CtrlButton m_BufferedHotkey = GlobalInputManager.CtrlButton.KEY_MAX;
    private Action m_BufferedCallback = null;
    private float m_BufferedHotkeyTime = -9999.0f;
    protected override void OnInitialize()
    {
        m_CurSkill = null;
        m_SkillEndCB = null;
        foreach (KeyValuePair<string, SkillRuntime> kv in m_Skills)
        {
            kv.Value.Clear();
        }
    }
    protected override void OnUninitialize()
    {
        StopCurSkill();
    }
    protected override void OnUnitSystemAwake()
    {
        base.OnUnitSystemAwake();
        m_SkillListData = GetUnitCore().GetUnitData().m_SkillListData;
        m_BaseSkillEntries.Clear();
        foreach (WeaponSlotEntrySkill skillData in m_SkillListData.m_Skills)
        {
            if (!skillData.m_Enable)
                continue;
            m_BaseSkillEntries.Add(skillData);
        }
        // 初次构建
        RebuildSkillOwnership();
        /*
        SkillRuntime skill = new SkillRuntime(this, skillData.m_Skill);
            m_Skills.Add(skill.GetSkillName(), skill);

            if(((int)skill.GetSkillData().m_UserType & (int)SkillData.SkillUserType.Player) != 0)
            {
                m_PlayerUseSkills.Add(skill);
            }
        }
        */
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.UseSkillEvent, OnUseSkill);
        
    }
    protected override void OnUnitSystemDestroy()
    {
        base.OnUnitSystemDestroy();
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.UseSkillEvent, OnUseSkill);
        
    }
  
    protected override void OnUnitSystemStart()
    {
        base.OnUnitSystemStart();
        // Initialize skills
        foreach (WeaponSlotEntrySkill skillData in m_SkillListData.m_Skills)
        {
            if (!skillData.m_Enable)
                continue;
            SkillRuntime skill = m_Skills[skillData.m_Skill.name];
            bool bFound = false;
            for (int i = 0; i < m_UnitCore.GetAttachment().m_WeaponSlots.Count; i++)
            {
                if (m_UnitCore.GetAttachment().m_WeaponSlots[i].m_Slot == skillData.m_Slot)
                {
                    AssignWeaponToSkill(skill, m_UnitCore.GetAttachment().m_WeaponSlots[i]);
                    bFound = true;
                    break;
                }
            }
            if (!bFound)
            {
                Debug.LogError("Slot Not Found." + skillData.m_Slot + " / " + skillData.m_Slot.ToString() + " / " + GetUnitCore().name);
            }
        }
    }
    public SkillRuntime GetUltimateSkill()
    {
        for (int i = 0; i < m_PlayerUseSkills.Count; ++i)
        {
            if (m_PlayerUseSkills[i] != null && m_PlayerUseSkills[i].GetSkillData().m_SkillIndex == SkillData.SkillIndex.UltimateSkill)
            {
                return m_PlayerUseSkills[i];
            }
        }
        return null;
    }
    public void AddUltimateCooldown(float dv)
    {
        SkillRuntime skill = GetUltimateSkill();
        if(skill != null)
        {
            skill.SetCurCooldownTimer(Mathf.Clamp(skill.GetCurCooldownTimer() + dv, 0, skill.GetNextCooldownTime()));
        }
    }
    public void SetSkillListData(SkillListData skillListData)
    {
        m_SkillListData = skillListData;
    }
    public SkillListData GetSkillListData()
    {
        return m_SkillListData;
    }
    public WeaponSlotEntrySkill GetWeaponSlotEntrySkill(SkillRuntime skill)
    {
        for (int i = 0; i < m_SkillListData.m_Skills.Count; ++i)
        {
            if (m_SkillListData.m_Skills[i].m_Skill == skill.GetSkillData())
            {
                return m_SkillListData.m_Skills[i];
            }
        }
        return null;
    }
    protected void AssignWeaponToSkill(SkillRuntime skill, WeaponSlotEntryTrans weaponSlot)
    {
        SkillWeaponBase weapon = skill.GetSkillWeaponType() switch
        {
            SkillWeaponType.WeaponStraight => new SkillWeaponStraight(this, skill, weaponSlot),
            SkillWeaponType.WeaponArtillery => new SkillWeaponArtillery(this, skill, weaponSlot),
            SkillWeaponType.WeaponMissile => new SkillWeaponMissile(this, skill, weaponSlot),
            SkillWeaponType.WeaponTrigger => new SkillWeaponTrigger(this, skill, weaponSlot),
            SkillWeaponType.WeaponRay => new SkillWeaponRay(this, skill, weaponSlot),
            SkillWeaponType.WeaponRayContinuous => new SkillWeaponRayContinuous(this, skill, weaponSlot),
            SkillWeaponType.WeaponExplode => new SkillWeaponExplode(this, skill, weaponSlot),
            SkillWeaponType.WeaponInstant => new SkillWeaponInstant(this, skill, weaponSlot),
            SkillWeaponType.WeaponMultipleMissile => new SkillWeaponMultipleMissile(this, skill, weaponSlot),
            SkillWeaponType.WeaponVerticalStrike => new SkillWeaponVerticalStrike(this, skill, weaponSlot),
            SkillWeaponType.WeaponTargetSpawn => new SkillWeaponTargetSpawn(this, skill, weaponSlot),
            _ => null
        };
        skill.SetWeapon(weapon);
    }

    public SkillRuntime GetSkill(string name)
    {
        return name == null ? null : m_Skills.GetValueOrDefault(name);
    }
    public Dictionary<string, SkillRuntime> GetSkills()
    {
        return m_Skills;
    }
    public List<SkillRuntime> GetAttackSkillsByUsage(int usageMask, bool bOnlyForAI)
    {
        m_RetList.Clear();
        if (!IsEnableSkill())
            return m_RetList;
        foreach (SkillRuntime skill in m_Skills.Values)
        {
            if ((usageMask & (int)skill.GetAttackSkillUsage()) != 0)
            {
                if (!bOnlyForAI || ((int)skill.GetSkillData().m_UserType & (int)SkillData.SkillUserType.AI) != 0)
                {
                    m_RetList.Add(skill);
                }
            }
        }
        return m_RetList;
    }
    public List<SkillRuntime> GetAvailableAttackSkillsByUsage(int usageMask, bool bOnlyForAI)
    {
        m_RetList.Clear();
        if (!IsEnableSkill())
            return m_RetList;
        foreach (SkillRuntime skill in m_Skills.Values)
        {
            if (!bOnlyForAI || ((int)skill.GetSkillData().m_UserType & (int)SkillData.SkillUserType.AI) != 0)
            {
                if (((usageMask & (int)skill.GetAttackSkillUsage()) != 0) && skill.IsAvailable())
                {
                    m_RetList.Add(skill);
                }
            }

        }
        return m_RetList;
    }

    public SkillRuntime SelectPostSkill()
    {
        List<SkillRuntime> evades = GetAvailableAttackSkillsByUsage((int)(AttackSkillUsage.SkillEvade), true);

        if(evades.Count > 0)
        {
            int rnd = UnityEngine.Random.Range(0, evades.Count);
            return evades[rnd];
        }

        return null;
    }
    public bool SkillSystemCanUseAnySkill()
    {
        return m_CurSkill == null;
    }
    public bool SkillSystemCanUseSkill(SkillRuntime skill)
    {
        return SkillSystemCanUseAnySkill() && skill.IsAvailable();
    }
    public bool UseSkill(SkillRuntime skill, Action finishCB, UnitCore target, DamageTarget dt)
    {
        Debug.Assert(skill != null);
        Debug.Assert(!skill.IsExecuting());
        if(m_CurSkill != null)
        {
            Debug.Log("UseSkill error: current skill not finish : next " + skill.GetSkillName() + " cur: " + m_CurSkill.GetSkillName());
        }
        Debug.Assert(m_CurSkill == null);
        if (skill.IsAvailable())
        {
            if (skill != null && !skill.IsExecuting() && m_CurSkill == null)
            {
                skill.StartExecuting(target, dt);

                UseSkillEventData data = new UseSkillEventData();
                data.m_Skill = skill;
                data.m_SkillState = UseSkillEventData.SkillState.SkillStart;
                m_UnitCore.GetEventSystem().Dispatch(CustomEventData.EventType.UseSkillEvent, data);

                m_SkillEndCB = finishCB;
                m_CurSkill = skill;
                return true;
            }
        }
        //NotifyCombat(target);
        //Debug.Log("m_CurSkill.IsAvailable()==false" + " / " + GetUnitCore().name + " / " + skill.GetSkillName());
        return false;
    }

    /*
    private void NotifyCombat(UnitCore target)
    {
        if (!target) return;
        if (m_UnitCore.GetBasicSystem().GetSide() != target.GetBasicSystem().GetSide())
        {
            LevelSpawnManager.Instance.GetPerception().NotifyCombatHot();
        }
    }
    */

    public bool UseSkill(SkillRuntime skill, Action func, Action<SkillRuntime> updateFunc, Vector3 pos)
    {
        Debug.Assert(skill != null);
        Debug.Assert(!skill.IsExecuting());
        Debug.Assert(m_CurSkill == null);
        if (skill.IsAvailable())
        {
            if (skill != null && !skill.IsExecuting() && m_CurSkill == null)
            {
                skill.StartExecuting(pos);

                UseSkillEventData data = new UseSkillEventData();
                data.m_Skill = skill;
                data.m_SkillState = UseSkillEventData.SkillState.SkillStart;
                m_UnitCore.GetEventSystem().Dispatch(CustomEventData.EventType.UseSkillEvent, data);

                m_SkillEndCB = func;
                m_UpdateCB = updateFunc;
                m_CurSkill = skill;
                return true;
            }
        }
        //Debug.Log("m_CurSkill.IsAvailable()==false" + " / " + GetUnitCore().name + " / " + skill.GetSkillName());
        return false;
    }
    public void StopCurSkill(bool bInvokeCB = false)
    {
        if (m_CurSkill != null)
        {
            if (m_CurSkill.IsExecuting())
            {
                m_CurSkill.ForceStop();
                if (bInvokeCB && m_SkillEndCB != null)
                {
                    Action action = m_SkillEndCB;
                    m_SkillEndCB = null;
                    m_UpdateCB = null;
                    action?.Invoke();
                }
                else
                {
                    m_SkillEndCB = null;
                    m_UpdateCB = null;
                }
            }
            m_CurSkill = null;
        }
    }
    public SkillRuntime GetCurSkill()
    {
        return m_CurSkill;
    }
    public void UpdateSkills()
    {
        if (m_CurSkill != null)
        {
            SkillRuntime curSkill = m_CurSkill;
            bool bFinish = m_CurSkill.UpdateExecuting();
            DebugSystem dbgSys = m_UnitCore.GetDebugSystem();
            if (bFinish)
            {
                UseSkillEventData data = new UseSkillEventData();
                data.m_Skill = curSkill;
                data.m_SkillState = UseSkillEventData.SkillState.SkillEnd;
                m_UnitCore.GetEventSystem().Dispatch(CustomEventData.EventType.UseSkillEvent, data);

                m_CurSkill = null;
                Action action = m_SkillEndCB;
                m_SkillEndCB = null;
                m_UpdateCB = null;
                action?.Invoke();
            }
            else
            {
                if (m_UpdateCB != null)
                {
                    m_UpdateCB.Invoke(curSkill);
                }
            }
        }
        foreach (KeyValuePair<string, SkillRuntime> kv in m_Skills)
        {
            if (kv.Value != null)
            {
                kv.Value.Update();
            }
        }
        
        /*
        for (int i = 0; i < m_IconSkills.Count; i++)
        {
            if (m_IconSkills[i] != null)
            {
                float curCooldown = Mathf.Clamp(m_IconSkills[i].m_CurCooldownTime, 0, m_IconSkills[i].m_CooldownTime);
                bool bUsing = false;
                if (m_IconSkills[i].IsExecuting())
                {
                    bUsing = true;
                }
                //LevelUIManager.Instance.m_CombatUI.m_CombatSkillUI.m_SkillUIs[i].UpdateCooldownDisplay(curCooldown, m_IconSkills[i].m_CooldownTime, bUsing, m_IconSkills[i].GetSkillData().m_bAutomaticCoolDown);
            }
        }
        */
    }
    protected override void OnUnitSystemUpdate()
    {
        base.OnUnitSystemUpdate();
        //if (GetUnitCore().m_UnitAttachment.m_bDummy) return;

        //if (!GetUnitCore().GetBasicSystem().CanAttack())
        //    return;

        UpdateSkills();
        TryConsumeBufferedHotkey();

        //skill
        if (m_CurSkill != null)
        {
            DebugSystem ds = m_UnitCore.GetDebugSystem();
            if (ds != null && GameConstants.Instance.m_UnitDebugUI)
            {
                ds.AddText("<color=\"red\">CurSkill: " + m_CurSkill.GetSkillName() + "</color>\n");
            }
        }
    }
    /*
    public SkillRuntime GetSkillBuff(GameConstants.BuffType buffType, bool bOnlyForAI)
    {
        List<SkillRuntime> skills = GetAttackSkillsByUsage((int)AttackSkillUsage.SkillBuff, bOnlyForAI);
        for (int i = 0; i < skills.Count; i++)
        {
            if (skills[i].GetSkillBuffData() != null && skills[i].GetSkillBuffData().m_BuffType == buffType)
            {
                return skills[i];
            }
        }
        return null;
    }
    */

    public SkillRuntime GetAvailableSkillBuff(GameConstants.BuffType buffType, bool bOnlyForAI)
    {
        List<SkillRuntime> skills = GetAvailableAttackSkillsByUsage((int)AttackSkillUsage.SkillBuff, bOnlyForAI);
        for (int i = 0; i < skills.Count; i++)
        {
            if (skills[i].GetSkillBuffData().m_BuffType == buffType)
            {
                return skills[i];
            }
        }
        return null;
    }

    public void SetAimAdjustmentAngle(float angle)
    {
        m_SkillAimAdjustmentAngle = angle;
    }
    public float GetAimAdjustmentAngle()
    {
        return m_SkillAimAdjustmentAngle;
    }
    private void OnUseSkill(CustomEventData arg)
    {
        UseSkillEventData evt = (UseSkillEventData)arg;
        /*
        bool controlledByPlayer = m_UnitCore.GetBasicSystem().IsControlledByPlayer();
        string name = "";
        if(evt.m_SkillState == UseSkillEventData.SkillState.SkillStart)
            name = evt.m_Skill.GetSkillData().m_UnitStartFeedbackName;
        else if (evt.m_SkillState == UseSkillEventData.SkillState.SkillFire)
            name = evt.m_Skill.GetSkillData().m_UnitFireFeedbackName;
        else if (evt.m_SkillState == UseSkillEventData.SkillState.SkillEnd)
            name = evt.m_Skill.GetSkillData().m_UnitEndFeedbackName;
        if (string.IsNullOrEmpty(name))
            return;
        FeedbackPlayer feedback = m_UnitCore.GetAttachment().m_FeedbackDictionary.GetGenericFeedbackPlayer(name);
        feedback?.PlayFeedback(new FeedbackParam() { m_bIsPlayerControl = controlledByPlayer });
        */
    }
    public List<SkillRuntime> GetPlayerSkills()
    {
        return m_PlayerUseSkills;
    }

    public void PlayUnitSkillFeedback(string feedbackName)
    {
        if (string.IsNullOrEmpty(feedbackName))
            return;
        FeedbackPlayer feedback = m_UnitCore.GetAttachment().m_FeedbackDictionary.GetGenericFeedbackPlayer(feedbackName);
        bool controlledByPlayer = m_UnitCore.GetBasicSystem().IsControlledByPlayer();
        feedback?.PlayFeedback(new FeedbackParam() { m_bIsPlayerControl = controlledByPlayer });
    }

    public void SetEnableSkill(bool b)
    {
        m_bEnableSkill = b;
    }
    public bool IsEnableSkill()
    {
        return m_bEnableSkill;
    }

    public void AddIconSkill(string v)
    {
    }
    //-----------------------------------
    // TryRequestUseSkill
    // - 新流程入口：按 SkillData.m_CastPrepareType 决定立即执行或进入准备态
    //-----------------------------------
    public SkillRequestResult TryRequestUseSkill(SkillRuntime skill, Action onFinish, out SkillRequestData req)
    {
        req = new SkillRequestData();
        req.m_Skill = skill;
        req.m_User = GetUnitCore();
        req.m_OnFinish = onFinish;
        req.m_LineArcSync = skill.GetWeaponMuzzle();
        req.m_GravityY = skill.GetSkillData().m_TargetModeArcGravityY;
        req.m_SkillData = skill.GetSkillData();
        req.m_MaxTime = skill.GetSkillData().m_TargetModeArcMaxTime;
        req.m_Speed = skill.GetSkillData().m_TargetModeArcSpeed;
        req.m_Offset = skill.GetSkillData().m_TargetModeArcOffset;
        if (skill == null)
        {
            return SkillRequestResult.Failed;
        }

        if (!SkillSystemCanUseSkill(skill))
        {
            return SkillRequestResult.Failed;
        }

        SkillData sd = skill.GetSkillData();
        SkillCastPrepareType prepare = sd != null ? sd.m_CastPrepareType : SkillCastPrepareType.Instant;

        if (prepare == SkillCastPrepareType.Instant)
        {
            Vector3 pos = ResolveDefaultForwardPos(skill);
            bool ok = UseSkill(skill, onFinish, null, pos);
            if (!ok)
                return SkillRequestResult.Failed;

            req.Clear(); // Instant 已经执行，不需要外部继续持有请求
            return SkillRequestResult.Started;
        }
        if (prepare == SkillCastPrepareType.SelfInstant)
        {
            bool ok = UseSkill(skill, onFinish, m_UnitCore, m_UnitCore.GetCombatSystem().GetDefaultDamageTarget());
            if (!ok)
                return SkillRequestResult.Failed;

            req.Clear(); // Instant 已经执行，不需要外部继续持有请求
            return SkillRequestResult.Started;
        }
        if (prepare == SkillCastPrepareType.SelectPosition)
        {
            return SkillRequestResult.NeedSelectPosition;
        }

        if (prepare == SkillCastPrepareType.SelectTarget)
        {
            return SkillRequestResult.NeedSelectTarget;
        }

        return SkillRequestResult.Failed;
    }

    //-----------------------------------
    // CommitPreparedPosition
    // - 准备态确认“落点”后调用（目前留给 LevelCombatSkillPrepareManager 调）
    //-----------------------------------
    public bool CommitPreparedPosition(SkillRequestData req, Vector3 pos)
    {
        if (req.m_Skill == null)
            return false;

        if (!SkillSystemCanUseSkill(req.m_Skill))
            return false;

        return UseSkill(req.m_Skill, req.m_OnFinish, null, pos);
    }

    //-----------------------------------
    // CommitPreparedTarget
    // - 准备态确认“目标”后调用（目前留给 LevelCombatSkillPrepareManager 调）
    //-----------------------------------
    public bool CommitPreparedTarget(SkillRequestData req, UnitCore target, DamageTarget dt)
    {
        if (req.m_Skill == null)
            return false;

        if (target == null || dt == null)
            return false;

        if (!SkillSystemCanUseSkill(req.m_Skill))
            return false;

        return UseSkill(req.m_Skill, req.m_OnFinish, target, dt);
    }

    //-----------------------------------
    // ResolveDefaultForwardPos
    // - Instant 技能的默认落点：相机 forward 投影到水平面，再推一个距离
    //-----------------------------------
    private Vector3 ResolveDefaultForwardPos(SkillRuntime skill)
    {
        UnitCore uc = GetUnitCore();
        if (uc == null)
            return Vector3.zero;

        Camera cam = LevelCameraManager.Instance != null ? LevelCameraManager.Instance.GetCamera() : null;

        Vector3 camForward = cam != null ? cam.transform.forward : uc.transform.forward;

        Vector3 dir = Vector3.ProjectOnPlane(camForward, Vector3.up);
        if (dir.sqrMagnitude < 1e-6f)
        {
            dir = Vector3.ProjectOnPlane(uc.transform.forward, Vector3.up);
        }

        if (dir.sqrMagnitude < 1e-6f)
        {
            dir = Vector3.forward;
        }

        dir.Normalize();

        float d = 20.0f; // 兜底
        SkillData sd = skill != null ? skill.GetSkillData() : null;
        if (sd != null)
        {
            float minD = Mathf.Max(0.0f, sd.m_SelectRangeMin);
            float maxD = Mathf.Max(minD, sd.m_SelectRangeMax);

            if (maxD > 0.01f)
            {
                d = (minD + maxD) * 0.5f; // 默认用中间值
            }
        }

        return uc.GetPosition() + dir * d;
    }

    public void SetGrantedSkillsFromLoot(List<SkillGrantEntry> granted)
    {
        m_GrantedSkillsFromLoot.Clear();

        if (granted != null)
        {
            for (int i = 0; i < granted.Count; i++)
            {
                SkillGrantEntry e = granted[i];
                if (e != null && e.m_Skill != null)
                    m_GrantedSkillsFromLoot.Add(e);
            }
        }

        RebuildSkillOwnership();
    }
    private void RebuildSkillOwnership()
    {
        m_Desired.Clear();

        // 1) 基础技能
        for (int i = 0; i < m_BaseSkillEntries.Count; i++)
        {
            WeaponSlotEntrySkill e = m_BaseSkillEntries[i];
            if (e == null || !e.m_Enable || e.m_Skill == null)
                continue;

            string key = e.m_Skill.name;
            if (!m_Desired.ContainsKey(key))
                m_Desired.Add(key, e.m_Slot);
        }

        // 2) Loot 授予技能
        for (int i = 0; i < m_GrantedSkillsFromLoot.Count; i++)
        {
            SkillGrantEntry g = m_GrantedSkillsFromLoot[i];
            if (g == null || g.m_Skill == null)
                continue;

            string key = g.m_Skill.name;
            if (!m_Desired.ContainsKey(key))
                m_Desired.Add(key, g.m_BindWeaponSlot);
            // 如果你希望“芯片覆盖基础技能槽位绑定”，可以改成覆盖写入
        }

        // 3) 删除不再需要的技能
        List<string> toRemove = new List<string>();
        foreach (KeyValuePair<string, SkillRuntime> kv in m_Skills)
        {
            if (!m_Desired.ContainsKey(kv.Key))
                toRemove.Add(kv.Key);
        }

        for (int i = 0; i < toRemove.Count; i++)
        {
            RemoveSkillRuntime(toRemove[i]);
        }

        // 4) 添加缺失技能 + 确保武器绑定
        foreach (KeyValuePair<string, GameConstants.BodyPartIndex> kv in m_Desired)
        {
            if (!m_Skills.ContainsKey(kv.Key))
            {
                SkillData data = FindSkillDataByName(kv.Key);
                if (data != null)
                {
                    SkillRuntime rt = SkillRuntime.CreateSkillRuntime(this, data);
                    m_Skills.Add(kv.Key, rt);
                }
            }

            SkillRuntime runtime = m_Skills[kv.Key];
            EnsureSkillWeaponBinding(runtime, kv.Value);
        }

        // 5) 重建玩家可用技能列表（UI/输入）
        m_PlayerUseSkills.Clear();
        foreach (SkillRuntime rt in m_Skills.Values)
        {
            if (rt == null)
                continue;

            if (((int)rt.GetSkillData().m_UserType & (int)SkillData.SkillUserType.Player) != 0)
                m_PlayerUseSkills.Add(rt);
        }
        RebuildHotkeyMap();
        // 6) 通知 UI（可选，但很推荐）
        // m_UnitCore.GetEventSystem().Dispatch(CustomEventData.EventType.SkillListChangedEvent, new SkillListChangedEventData());
    }

    private SkillData FindSkillDataByName(string name)
    {
        // 基础表里找
        for (int i = 0; i < m_BaseSkillEntries.Count; i++)
        {
            WeaponSlotEntrySkill e = m_BaseSkillEntries[i];
            if (e != null && e.m_Skill != null && e.m_Skill.name == name)
                return e.m_Skill;
        }
        // loot 授予表里找
        for (int i = 0; i < m_GrantedSkillsFromLoot.Count; i++)
        {
            SkillGrantEntry g = m_GrantedSkillsFromLoot[i];
            if (g != null && g.m_Skill != null && g.m_Skill.name == name)
                return g.m_Skill;
        }
        return null;
    }

    private void RemoveSkillRuntime(string name)
    {
        if (string.IsNullOrEmpty(name))
            return;

        SkillRuntime rt;
        if (!m_Skills.TryGetValue(name, out rt))
            return;

        if (m_CurSkill == rt)
        {
            StopCurSkill(false);
        }

        if (rt != null)
            rt.Clear();

        m_Skills.Remove(name);
    }

    private void EnsureSkillWeaponBinding(SkillRuntime skill, GameConstants.BodyPartIndex slot)
    {
        if (skill == null)
            return;

        WeaponSlotEntryTrans trans = null;

        for (int i = 0; i < m_UnitCore.GetAttachment().m_WeaponSlots.Count; i++)
        {
            WeaponSlotEntryTrans t = m_UnitCore.GetAttachment().m_WeaponSlots[i];
            if (t != null && t.m_Slot == slot)
            {
                trans = t;
                break;
            }
        }

        if (trans == null)
            return;

        // 你已有 AssignWeaponToSkill(skill, trans)
        AssignWeaponToSkill(skill, trans);

        // muzzle 兜底（有些技能/武器可能没设置）
        skill.EnsureWeaponMuzzle(trans.m_MuzzleTransform != null ? trans.m_MuzzleTransform : trans.m_SlotParent);
    }
    public SkillRuntime GetSkillByHotkey(GlobalInputManager.CtrlButton hotkey)
    {
        SkillRuntime s;
        if (m_HotkeyToSkill.TryGetValue(hotkey, out s))
            return s;
        return null;
    }
    // 在你“重建技能拥有/授予”之后调用（基础+芯片）
    private void RebuildHotkeyMap()
    {
        m_HotkeyToSkill.Clear();

        // 1) 基础技能（SkillListData）
        for (int i = 0; i < m_SkillListData.m_Skills.Count; i++)
        {
            WeaponSlotEntrySkill e = m_SkillListData.m_Skills[i];
            if (e == null || !e.m_Enable || e.m_Skill == null)
                continue;

            SkillRuntime rt;
            if (m_Skills.TryGetValue(e.m_Skill.name, out rt) && rt != null)
            {
                // 基础技能先占位（如需“芯片覆盖基础”，就把这里改成：只有空位才填）
                m_HotkeyToSkill[e.m_Hotkey] = rt;
            }
        }

        // 2) 芯片/loot 授予技能（如果你按我之前方案做了 m_GrantedSkillsFromLoot）
        //    这里示例：让芯片覆盖基础（更像“装备决定你按 Q 放什么”）
        for (int i = 0; i < m_GrantedSkillsFromLoot.Count; i++)
        {
            SkillGrantEntry g = m_GrantedSkillsFromLoot[i];
            if (g == null || g.m_Skill == null)
                continue;

            SkillRuntime rt;
            if (m_Skills.TryGetValue(g.m_Skill.name, out rt) && rt != null)
            {
                m_HotkeyToSkill[g.m_Hotkey] = rt;
            }
        }
    }
    public void TryCastHotkey(GlobalInputManager.CtrlButton hotkey, Action callback)
    {
        // 先尝试立即释放
        bool executed = TryCastHotkey_Internal(hotkey, callback, false);
        if (executed)
            return;

        // 你现在 UnitAbilityCharger 只会传 Q/E/V 进来，这里再兜底一下也行
        if (hotkey != GlobalInputManager.CtrlButton.Q_KEY
            && hotkey != GlobalInputManager.CtrlButton.E_KEY
            && hotkey != GlobalInputManager.CtrlButton.V_KEY)
        {
            return;
        }

        SkillRuntime s = GetSkillByHotkey(hotkey);
        if (s == null)
            return;

        SkillData sd = s.GetSkillData();
        SkillCastPrepareType prepare = sd != null ? sd.m_CastPrepareType : SkillCastPrepareType.Instant;
        if (prepare != SkillCastPrepareType.Instant && prepare != SkillCastPrepareType.SelfInstant)
            return;

        m_bHasBufferedHotkey = true;
        m_BufferedHotkey = hotkey;
        m_BufferedCallback = callback;
        m_BufferedHotkeyTime = Time.time;
    }

    private bool TryCastHotkey_Internal(GlobalInputManager.CtrlButton hotkey, Action callback, bool bFromBuffer)
    {
        SkillRuntime skill = GetSkillByHotkey(hotkey);
        if (skill == null)
            return false;

        // 注意：这里的失败原因可能是：当前技能未结束、冷却没好、技能被禁用等
        if (!SkillSystemCanUseSkill(skill))
            return false;

        SkillRequestData req;
        SkillRequestResult r = TryRequestUseSkill(skill, callback, out req);

        if (r == SkillRequestResult.Started)
            return true;

        if (r == SkillRequestResult.NeedSelectPosition || r == SkillRequestResult.NeedSelectTarget)
        {
            // 如果是从 buffer 触发的，你可能不希望自动进入选点/选目标
            // 这里给你一个保守策略：buffer 触发时直接不进 Prepare（防“突然锁 UI”）
            if (bFromBuffer)
                return false;

            LevelCombatLevelManager.Instance.m_LevelSkillRuntimeManager.BeginPrepare(r, req);
            return true;
        }

        return false;
    }
    private void TryConsumeBufferedHotkey()
    {
        if (!m_bHasBufferedHotkey)
            return;

        // buffer 过期就丢弃
        float dt = Time.time - m_BufferedHotkeyTime;
        if (dt > m_HotkeyBufferWindow)
        {
            ClearBufferedHotkey();
            return;
        }

        // 只有系统空闲时才放行（你要的“当前技能没完毕则缓存”）
        if (!SkillSystemCanUseAnySkill())
            return;

        // 再试一次释放（注意 bFromBuffer=true）
        bool ok = TryCastHotkey_Internal(m_BufferedHotkey, m_BufferedCallback, true);
        if (ok)
        {
            ClearBufferedHotkey();
        }
        else
        {
            // 不 ok 可能是冷却还没好：继续等待直到过期
            // 也可能是技能表重建导致 hotkey 对应技能变了：会在 Internal 里返回 false，最终过期清掉
        }
    }

    private void ClearBufferedHotkey()
    {
        m_bHasBufferedHotkey = false;
        m_BufferedHotkey = GlobalInputManager.CtrlButton.KEY_MAX;
        m_BufferedCallback = null;
        m_BufferedHotkeyTime = -9999.0f;
    }
}
