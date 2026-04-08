using FluffyUnderware.DevToolsEditor;
using System;
using System.Collections.Generic;
using UnityEngine;

[Flags]
public enum AttackSkillUsage
{
    None = 0,
    SkillEngage = 1,
    SkillDefend = 1 << 1,
    SkillMovement = 1 << 2,
    SkillEmergency = 1 << 3,
    SkillBuff = 1 << 4,
    SkillEvade = 1 << 5,
}
public enum SkillWeaponType
{
    None,
    WeaponStraight = 1,
    WeaponArtillery,
    WeaponMissile,
    WeaponTrigger,
    WeaponRay,
    WeaponRayContinuous,
    WeaponExplode,
    WeaponInstant,
    WeaponMultipleMissile,
    WeaponVerticalStrike,
    WeaponTargetSpawn,
}
//----------------------------------------------------------------
// 技能运行时（动画支持“延迟触发”）
// - 改动点：新增动画延迟相关字段与时序，动画从 StartExecuting() 中移至 UpdateExecuting() 到点触发
//----------------------------------------------------------------
public class SkillRuntime
{
    protected SkillSystem m_SkillSys;
    protected SkillData m_SkillData;
    protected float m_Timer;                   // 技能计时器（从开始执行起累计）
    protected bool m_bExecuting;
    protected SkillWeaponBase m_Weapon;        // 技能武器包含节点
    private float m_LastTimeFinish;
    // 冷却
    private float m_NextCooldownTime;
    private float m_CurCooldownTimer;
    public UnitCore m_UnitCore;                // 技能使用者
    public UnitCore m_TargetUnit;
    public DamageTarget m_DamageTarget;
    public Vector3 m_Pos;                      // 对地点使用技能时的位置
    public bool m_bUsePos;

    protected bool m_bEnable = true;

    private List<FiringTime> m_FiringTimes;
    private int m_NextFiringIndex;
    private int m_FiringRandomIndex;
    private int m_FiringRoundRobinIndex;
    private DelayedPositionTracker m_PositionTracker = new DelayedPositionTracker();
    private bool m_AnimPlayed;                 // 是否已触发技能动画
    //private BuffData m_BuffData;                //运行时便捷引用
    //private GameConstants.BuffType m_BuffType;

    // 初始化
    public SkillRuntime(SkillSystem skillSys, SkillData data)
    {
        m_LastTimeFinish = float.NegativeInfinity;
        m_SkillSys = skillSys;
        m_UnitCore = skillSys.GetUnitCore();
        m_SkillData = data;
        m_Timer = 0f;
        m_bExecuting = false;
        m_NextCooldownTime = GetNextCooldownTime();
        m_CurCooldownTimer = 0f;
        m_FiringTimes = m_SkillData.m_FiringTimesRange;
        m_FiringRandomIndex = 0;
        m_FiringRoundRobinIndex = 0;
        m_AnimPlayed = false;

        if(!string.IsNullOrEmpty(GetSkillData().m_BulletName) && GetSkillData().m_BulletName != "None")
        {
            if(GenericPoolingManager.Instance.TryPeekItem(GenericPoolingManager.GenericType.Projectile, GetSkillData().m_BulletName, out GenericObjectHandle handle))
            {
                Debug.Assert(handle, GetSkillData().m_BulletName);
                //ProjectileBase bullet = handle.GetComponent<ProjectileBase>();
                //if (bullet.GetBuffData() != null)
                //    m_BuffData = bullet.GetBuffData();
                //else
                //    m_BuffData = m_SkillData.m_BuffData_Skill;
            }
        }
    }
    // 对目标发起技能
    public virtual void StartExecuting(UnitCore targetUnit, DamageTarget dt)
    {
        m_NextFiringIndex = 0;
        Debug.Assert(targetUnit != null);
        m_CurCooldownTimer = 0f;
        m_TargetUnit = targetUnit;
        m_bUsePos = false;
        m_Pos = Vector3.zero;
        m_DamageTarget = dt;
        m_bExecuting = true;
        m_Timer = 0f;

        // 目标位置跟踪
        m_PositionTracker.Init(dt.transform, 2.0f, 0.1f);

        // 技能发起动态Feedback
        if(m_SkillData.m_SkillStartFeedbackCreater.m_CreaterType == FeedbackPlayerCreater.FeedbackPlayerCreaterType.Open)
            m_SkillData.m_SkillStartFeedbackCreater.PlayFeedbackPlayer(m_UnitCore, m_Weapon.m_WeaponSlot.m_MuzzleTransform, Vector3.zero);
        // 技能发起角色Feedback
        m_UnitCore.GetSkillSystem().PlayUnitSkillFeedback(m_SkillData.m_UnitStartFeedbackName);
        // 技能发起武器Feedback
        m_UnitCore.GetSlotWeaponSystem()?.PlayWeaponSkillFeedback(m_SkillData.m_WeaponStartFeedbackName);
        // 移动/旋转
        m_UnitCore.GetAIMovementSystem().AllowRotate(m_SkillData.m_bAllowRotateWhenUsingSkill);
        TrySnapFacingOnStart();

        // 随机选取一组开火节拍
        //m_FiringRandomIndex = UnityEngine.Random.Range(0, m_FiringTimes.Count);
        SelectFiringTimeGroup();
        // 动画：不立即播，在 UpdateExecuting() 中按 m_AnimDelaySeconds 到点触发
        m_AnimPlayed = false;
        ClearAnimTriggers(m_UnitCore);

        float warningTime = 0;
        if(m_FiringTimes.Count > 0)
            warningTime = m_FiringTimes[0].m_Time[0].m_Time - 0.1f;
        // 瞄准预警
        if (m_SkillData.m_SkillWarning.m_WarningType == SkillWarningCreater.SkillWarningType.Aiming)
        {
            m_SkillData.m_SkillWarning.CreateWarning(m_UnitCore, m_TargetUnit, Vector3.zero, warningTime, GetWeaponMuzzle());
        }
        else if (m_SkillData.m_SkillWarning.m_WarningType == SkillWarningCreater.SkillWarningType.Dest)
        {
            m_SkillData.m_SkillWarning.CreateWarning(m_UnitCore, m_TargetUnit, Vector3.zero, warningTime, GetWeaponMuzzle());
        }
        // 调用武器使用技能（保持原来的“立即开始”语义）
        if (m_FiringTimes.Count > 0)
            m_Weapon.StartExecuting(m_UnitCore, targetUnit, m_FiringTimes[m_FiringRandomIndex]);
        else
            m_Weapon.StartExecuting(m_UnitCore, targetUnit, null);

        if(m_SkillData.m_StopMoveWhenUsingSkill)
        {
            m_UnitCore.GetActionAbilitySystem().Apply((int)(
                ActionAbilitySystem.AbilityAction.Move),
                ActionAbilitySystem.AbilityOp.Block);
        }
        //ApplyPhysicsOverrideOnStart();
        OnSubClassStart();
    }
    // 对地点发起技能
    public Transform GetWeaponMuzzle()
    {
        return m_Weapon.m_WeaponSlot.m_MuzzleTransform;
    }
    private void SelectNextFiringTimeGroup()
    {
        if (m_FiringTimes == null || m_FiringTimes.Count <= 0)
        {
            m_FiringRandomIndex = 0;
            return;
        }
        m_FiringRandomIndex = m_FiringRoundRobinIndex % m_FiringTimes.Count;
        m_FiringRoundRobinIndex = (m_FiringRoundRobinIndex + 1) % m_FiringTimes.Count;
    }
    public virtual void StartExecuting(Vector3 targetPos)
    {
        m_NextFiringIndex = 0;
        m_CurCooldownTimer = 0f;
        m_TargetUnit = null;
        m_DamageTarget = null;
        m_bUsePos = true;
        m_Pos = targetPos;
        m_bExecuting = true;
        m_Timer = 0f;
        m_PositionTracker.Reset();
        // 技能发起 Feedback（其自身已支持延迟）  :contentReference[oaicite:6]{index=6}
        if (m_SkillData.m_SkillStartFeedbackCreater.m_CreaterType == FeedbackPlayerCreater.FeedbackPlayerCreaterType.Open)
            m_SkillData.m_SkillStartFeedbackCreater.PlayFeedbackPlayer(m_UnitCore, m_Weapon.m_WeaponSlot.m_MuzzleTransform, Vector3.zero);
        // 技能发起角色Feedback
        m_UnitCore.GetSkillSystem().PlayUnitSkillFeedback(m_SkillData.m_UnitStartFeedbackName);
        // 技能发起武器Feedback
        m_UnitCore.GetSlotWeaponSystem()?.PlayWeaponSkillFeedback(m_SkillData.m_WeaponStartFeedbackName);
        // 移动/旋转
        m_UnitCore.GetAIMovementSystem().AllowRotate(m_SkillData.m_bAllowRotateWhenUsingSkill);
        TrySnapFacingOnStart();
        // 随机选取一组开火节拍
        //m_FiringRandomIndex = UnityEngine.Random.Range(0, m_FiringTimes.Count);
        SelectFiringTimeGroup();
        // 动画：不立即播，在 UpdateExecuting() 中按 m_AnimDelaySeconds 到点触发
        m_AnimPlayed = false;
        ClearAnimTriggers(m_UnitCore);

        float warningTime = m_FiringTimes[0].m_Time[0].m_Time - 0.1f;

        // 瞄准预警
        if (m_SkillData.m_SkillWarning.m_WarningType == SkillWarningCreater.SkillWarningType.Aiming)
        {
            m_SkillData.m_SkillWarning.CreateWarning(m_UnitCore, null, targetPos, warningTime, GetWeaponMuzzle());
        }
        else if(m_SkillData.m_SkillWarning.m_WarningType == SkillWarningCreater.SkillWarningType.Dest)
        {
            m_SkillData.m_SkillWarning.CreateWarning(m_UnitCore, null, targetPos, warningTime, GetWeaponMuzzle());
        }
        // 调用武器使用技能
        if (m_Weapon != null)
        {
            m_Weapon.StartExecuting(m_UnitCore, null, m_FiringTimes[m_FiringRandomIndex]);
        }
        if (m_SkillData.m_StopMoveWhenUsingSkill)
        {
            m_UnitCore.GetActionAbilitySystem().Apply((int)(
                ActionAbilitySystem.AbilityAction.Move),
                ActionAbilitySystem.AbilityOp.Block);
        }
        //ApplyPhysicsOverrideOnStart();
        OnSubClassStart();
    }
    // 虚拟执行技能
    public virtual void FakeExecuting()
    {
        m_CurCooldownTimer = 0f;
    }
    public virtual bool UpdateExecuting()
    {
        Debug.Assert(m_bExecuting);
        m_Timer += Time.deltaTime;

        if (m_PositionTracker != null)
        {
            m_PositionTracker.Update(Time.deltaTime);
        }
        OnSubClassUpdate(Time.deltaTime);
        //-----------------------------------
        // 新增：按延迟播放技能动画（只播一次）
        //-----------------------------------
        if (!m_AnimPlayed && m_Timer >= m_SkillData.m_AnimDelay && m_SkillData.m_AnimTrigger >= 0)
        {
            //Debug.Log($"UseSkill {m_UnitCore.name} {m_SkillData.name}");
            // 动画触发点（与开始时的清触发分离，避免被提前打断）
            m_UnitCore.GetAnimatorSystem().PlayAnimInt(AnimatorNameID.ParamName.SkillAttack, m_SkillData.m_AnimTrigger);
            m_UnitCore.GetAnimatorSystem().PlayAnimTrigger(AnimatorNameID.ParamName.Skill);
            m_AnimPlayed = true;
        }

        if (!m_AnimPlayed && m_Timer >= m_SkillData.m_AnimDelay && m_FiringTimes[m_FiringRandomIndex].m_AnimTrigger >= 0)
        {
            //Debug.Log($"UseSkill {m_UnitCore.name} {m_SkillData.name}");
            // 动画触发点（与开始时的清触发分离，避免被提前打断）
            m_UnitCore.GetAnimatorSystem().PlayAnimInt(AnimatorNameID.ParamName.SkillAttack, m_FiringTimes[m_FiringRandomIndex].m_AnimTrigger);
            //Debug.Log(m_FiringTimes[m_FiringRandomIndex].m_AnimTrigger);
            m_UnitCore.GetAnimatorSystem().PlayAnimTrigger(AnimatorNameID.ParamName.Skill);
            m_AnimPlayed = true;
        }

        // 升级带来的攻速变化
        //float finalInterval = m_UnitCore.GetBasicSystem().GetWeaponFireInterval(m_SkillData.m_CommonWeaponData);
        //float initialInterval = Mathf.Max(GameConstants.kEps, m_UnitCore.GetUnitData().m_UnitBaseStats.m_WeaponFireInterval.GetFinal());
        float modifyRate = 1.0f;//initialInterval / finalInterval;

        //消耗弹药模式的情况下没有弹药了则停止开火
        if (!m_Weapon.CanWeaponFire())
        {
            OnStop();
            return true;
        }
            
        if(m_FiringRandomIndex < m_FiringTimes.Count)
        {
            // 开火时间表
            for (int i = m_NextFiringIndex; i < m_FiringTimes[m_FiringRandomIndex].m_Time.Count; ++i)
            {
                if (m_Timer >= m_FiringTimes[m_FiringRandomIndex].m_Time[i].m_Time * modifyRate)
                {
                    if (m_Weapon != null)
                    {
                        //消耗弹药模式的情况下没有弹药了则停止开火
                        if (!m_Weapon.CanWeaponFire())
                        {
                            OnStop();
                            return true;
                        }

                        // 技能使用动态Feedback
                        if (m_SkillData.m_SkillFireFeedbackCreater.m_CreaterType == FeedbackPlayerCreater.FeedbackPlayerCreaterType.Open)
                            m_SkillData.m_SkillFireFeedbackCreater.PlayFeedbackPlayer(m_UnitCore, m_Weapon.m_WeaponSlot.m_MuzzleTransform, Vector3.zero);

                        // 技能使用角色Feedback
                        m_UnitCore.GetSkillSystem().PlayUnitSkillFeedback(m_SkillData.m_UnitFireFeedbackName);
                        // 技能使用武器Feedback
                        m_UnitCore.GetSlotWeaponSystem()?.PlayWeaponSkillFeedback(m_SkillData.m_WeaponFireFeedbackName);

                        // 目标位置（含延迟/预测）
                        //Vector3 targetPos = GetTargetPosVariation(GetSkillData().m_TargetDelayTime);
                        Vector3 targetPos;
                        if (m_SkillData.m_bRealtimeAimDuringExecute)
                        {
                            targetPos = ResolveRealtimeAimPoint();
                        }
                        else
                        {
                            targetPos = GetTargetPosVariation(GetSkillData().m_TargetDelayTime);
                        }
                        // 计算发射起点
                        Vector3 spawnPosition;
                        m_Weapon.GetFiringSrcPos(targetPos, i, m_FiringTimes[m_FiringRandomIndex], out spawnPosition);

                        // 发射
                        m_Weapon.FireWeapon(spawnPosition, targetPos, i, m_FiringTimes[m_FiringRandomIndex]);
                    }

                    // 事件
                    m_UnitCore.GetEventSystem().Dispatch(CustomEventData.EventType.UseSkillEvent, new UseSkillEventData() { m_Skill = this, m_SkillState = UseSkillEventData.SkillState.SkillFire });
                    m_NextFiringIndex++;
                }
                else
                {
                    break;
                }
            }
        }
        

        if (m_Weapon != null)
        {
            m_Weapon.Update();
        }

        if (m_Timer >= m_SkillData.m_Duration * modifyRate * GameConstants.SkillDurationModify)
        {
            OnStop();
            return true;
        }
        return false;
    }
    // 所有技能更新（执行中的和非执行中的）
    public virtual void Update()
    {
        if (m_bExecuting)
            return;

        // 技能CD
        if (!m_bExecuting && GetSkillData().m_SkillIndex != SkillData.SkillIndex.UltimateSkill)
        {
            m_CurCooldownTimer -= Time.deltaTime;
        }
    }
    public void Clear()
    {
        m_Timer = 0f;
        m_bExecuting = false;
        m_NextCooldownTime = GetNextCooldownTime();
        m_CurCooldownTimer = 0;

        // 同步复位动画状态
        m_AnimPlayed = false;
    }
    public SkillData GetSkillData()
    {
        return m_SkillData;
    }
    // 计算下一次CD时间
    public float GetNextCooldownTime()
    {
        return UnityEngine.Random.Range(m_SkillData.m_CoolDownRange.x, m_SkillData.m_CoolDownRange.y);
    }
    public AttackSkillUsage GetAttackSkillUsage()
    {
        return m_SkillData.m_AttackSkillUsage;
    }
    public SkillWeaponType GetSkillWeaponType()
    {
        return m_SkillData.m_WeaponType;
    }
    public virtual bool IsAvailable()
    {
        bool canUse = m_bEnable == true
            && m_bExecuting == false
            && m_CurCooldownTimer <= 0f;
        return canUse && m_Weapon.CanWeaponFire();
        
    }
    public float AvailableTime()
    {
        return m_CurCooldownTimer;
    }
    public void EnableSkill(bool v)
    {
        m_bEnable = v;
    }
    public string GetSkillName()
    {
        return m_SkillData.name;
    }
    protected void ClearAnimTriggers(UnitCore src)
    {
        src.GetAnimatorSystem().PlayAnimInt(AnimatorNameID.ParamName.SkillAttack, 0);
        src.GetAnimatorSystem().PlayAnimInt(AnimatorNameID.ParamName.SkillEvade, 0);
        src.GetAnimatorSystem().PlayAnimInt(AnimatorNameID.ParamName.SkillBuff, 0);
        src.GetAnimatorSystem().PlayAnimInt(AnimatorNameID.ParamName.SkillDash, 0);
    }
    public virtual void OnStop()
    {
        m_UnitCore.GetAnimatorSystem()?.PlayAnimTrigger(AnimatorNameID.ParamName.StopSkill);
        //m_UnitCore.GetAIMovementSystem().AllowRotate(!m_SkillData.m_bAllowRotateWhenUsingSkill);
        m_UnitCore.GetAIMovementSystem().AllowRotate(true);
        // 结束动态Feedkback
        if (m_SkillData.m_SkillEndFeedbackCreater.m_CreaterType == FeedbackPlayerCreater.FeedbackPlayerCreaterType.Open)
            m_SkillData.m_SkillEndFeedbackCreater.PlayFeedbackPlayer(m_UnitCore, m_Weapon.m_WeaponSlot.m_MuzzleTransform, Vector3.zero);
        // 技能结束角色Feedback
        m_UnitCore.GetSkillSystem().PlayUnitSkillFeedback(m_SkillData.m_WeaponEndFeedbackName);
        // 技能结束武器Feedback
        m_UnitCore.GetSlotWeaponSystem()?.PlayWeaponSkillFeedback(m_SkillData.m_UnitEndFeedbackName);

        m_LastTimeFinish = Time.time;
        m_CurCooldownTimer = m_NextCooldownTime;
        m_NextCooldownTime = GetNextCooldownTime();
        m_bExecuting = false;
        m_Timer = 0f;

        // 复位动画延迟
        m_AnimPlayed = false;

        m_Weapon.OnStop();

        if (m_SkillData.m_StopMoveWhenUsingSkill)
        {
            m_UnitCore.GetActionAbilitySystem().Apply((int)(
                ActionAbilitySystem.AbilityAction.Move),
                ActionAbilitySystem.AbilityOp.Unblock);
        }
        //RestorePhysicsOverrideOnStop();
        if (m_SkillData.m_bSnapFacingToTargetOnStart)
        {
            m_UnitCore.GetBasicSystem().SetTurretCanRotate(true);
        }
        OnSubClassStop();
    }
    public void SetWeapon(SkillWeaponBase weapon)
    {
        m_Weapon = weapon;
    }
    public virtual bool IsExecuting()
    {
        return m_bExecuting;
    }
    public virtual void ForceStop()
    {
        OnStop();
    }
    public void ClearCD()
    {
        m_LastTimeFinish = float.NegativeInfinity;
        m_CurCooldownTimer = 0f;
    }
    public Vector3 GetTargetPosVariation(float delay)
    {
        // 向目标发射：当下/预测/延迟位置
        if (!m_bUsePos && m_TargetUnit)
        {
            if (delay != 0f && m_PositionTracker != null)
            {
                if (delay > 0f)
                {
                    return m_PositionTracker.GetDelayedPosition(delay);
                }
                else if (delay < 0f)
                {
                    return m_PositionTracker.PredictFuturePosition(-delay);
                }
            }
            return m_DamageTarget.transform.position;
        }
        // 固定地点发射
        else if (m_bUsePos)
        {
            return m_Pos;
        }
        // 向正前方（一般玩家技能）
        else
        {
            return m_Weapon.m_WeaponSlot.m_MuzzleTransform.position + m_Weapon.m_WeaponSlot.m_MuzzleTransform.forward * 5.0f;
        }
    }
    public DataAssetBuff GetSkillBuffData()
    {
        return m_SkillData.m_BuffData_Skill;
    }
    //public GameConstants.BuffType GetBuffType()
    //{
    //    return m_BuffData;
    //}

    public bool IsUltimateSkill()
    {
        return m_SkillData.m_SkillIndex == SkillData.SkillIndex.UltimateSkill;
    }
    public SkillWeaponBase GetWeapon()
    {
        return m_Weapon;
    }
    public void SetWeaponMuzzle(Transform muzzle)
    {
        if (m_Weapon == null)
            return;

        if (muzzle == null)
            return;

        m_Weapon.m_WeaponSlot.m_MuzzleTransform = muzzle;
    }
    public void EnsureWeaponMuzzle(Transform fallback)
    {
        if (m_Weapon == null)
            return;

        if (m_Weapon.m_WeaponSlot.m_MuzzleTransform == null)
        {
            m_Weapon.m_WeaponSlot.m_MuzzleTransform = fallback;
        }
    }

    public float GetCurCooldownTimer() { return m_CurCooldownTimer; }
    public void SetCurCooldownTimer(float t) { m_CurCooldownTimer = t; }

    public static SkillRuntime CreateSkillRuntime(SkillSystem skillSys, SkillData data)
    {
        //if(data.m_SkillType == SkillData.SkillType.ChargerMeleeSkill)
        //{
        //    return new SkillRuntimeChargerMelee(skillSys, data);
        //}
        if(data.m_SkillType == SkillData.SkillType.ChargerChargeSkill)
        {
            return new SkillRuntimeChargerCharge(skillSys, data);
        }
        else if(data.m_SkillType == SkillData.SkillType.ChargerFlameCoreSkill)
        {
            return new SkillRuntimeChargerFlameCore(skillSys, data);
        }
        return new SkillRuntime(skillSys, data);
    }

    protected virtual void OnSubClassStart()
    {

    }
    protected virtual void OnSubClassUpdate(float dt)
    {

    }
    protected virtual void OnSubClassStop()
    {

    }
    //-----------------------------------
    // SkillRuntime - Aim Helper
    //-----------------------------------
    private Vector3 ResolveRealtimeAimPoint()
    {
        Transform muzzle = GetWeaponMuzzle();
        if (muzzle == null)
            return m_UnitCore.GetPosition() + m_UnitCore.transform.forward * 5.0f;

        bool bValid = false;
        Vector3 centerPt = LevelCameraManager.Instance.GetCameraCenterPt(out bValid);
        if (bValid)
            return centerPt;
        return muzzle.position + muzzle.forward * 100.0f;
    }
    //-----------------------------------
    // Combo Helper
    //-----------------------------------
    private void ResetComboIfTimeout()
    {
        if (m_SkillData == null)
            return;

        if (!m_SkillData.m_bUseCombo)
            return;

        if (m_SkillData.m_ComboBreakTime <= 0.0f)
            return;

        float delta = Time.time - m_LastTimeFinish;
        if (delta > m_SkillData.m_ComboBreakTime)
        {
            m_FiringRoundRobinIndex = 0;
        }
    }
    private void SelectFiringTimeGroup()
    {
        if (m_FiringTimes == null || m_FiringTimes.Count <= 0)
        {
            m_FiringRandomIndex = 0;
            return;
        }

        // 关闭连招：纯随机
        if (m_SkillData == null || !m_SkillData.m_bUseCombo)
        {
            m_FiringRandomIndex = UnityEngine.Random.Range(0, m_FiringTimes.Count);
            return;
        }

        // 启用连招：超时则断招重置，然后轮播
        ResetComboIfTimeout();

        m_FiringRandomIndex = m_FiringRoundRobinIndex % m_FiringTimes.Count;
        m_FiringRoundRobinIndex = (m_FiringRoundRobinIndex + 1) % m_FiringTimes.Count;
    }

    //-----------------------------------
    // Facing Helper
    //-----------------------------------
    private void TrySnapFacingOnStart()
    {
        if (m_SkillData == null)
            return;

        MovementSystemBase moveSys = m_UnitCore.GetAIMovementSystem();
        if (moveSys == null)
            return;

        // 1) 优先：转向目标/地点
        if (m_SkillData.m_bSnapFacingToTargetOnStart)
        {
            bool bHasTargetPos = false;
            Vector3 targetPos = Vector3.zero;
            /*
             * DamageTarget dt = m_UnitCore.GetSoftTargetSelectionSystem().GetCurDamageTarget();
            if(dt)
            Vector3 targetPos = m_UnitCore.GetSoftTargetSelectionSystem().GetCurDamageTarget().transform.position;
            
             */
            // 对单位技能：用 DamageTarget 或 TargetUnit
            if (!m_bUsePos && m_TargetUnit != null)
            {
                if (m_DamageTarget != null)
                    targetPos = m_DamageTarget.transform.position;
                else
                    targetPos = m_TargetUnit.GetPosition();

                bHasTargetPos = true;
            }
            // 对地点技能：用 m_Pos
            else if (m_bUsePos)
            {
                targetPos = m_Pos;
                
                SoftTargetSelectionSystem sss = m_UnitCore.GetSoftTargetSelectionSystem();
                if (sss != null)
                {
                    if (LevelUnitManager.Instance.GetCurrentControl() == m_UnitCore)
                    {
                        GameConstants.Side sideMask = GameConstants.GetOppositeSides(m_UnitCore.GetBasicSystem().GetSide());
                        UnitCore t = sss.TickSoftSelect_PlayerCamera(sideMask, true);
                        DamageTarget dt = sss.GetCurDamageTarget();
                        targetPos = m_Pos;
                        if (dt != null)
                        {
                            targetPos = dt.transform.position;
                        }
                    }
                }
                bHasTargetPos = true;
            }

            if (bHasTargetPos)
            {
                m_UnitCore.GetBasicSystem().SetTurretCanRotate(false);
                moveSys.SnapFacingToTargetImmediate(targetPos);
                return; // 成功就结束，避免再Snap到Camera造成抖动
            }

            // 没有可用目标点：如果允许转向镜头，则降级到镜头
            if (m_SkillData.m_bSnapFacingToCameraOnStart)
            {
                moveSys.SnapFacingToCameraYawImmediate();
                return;
            }
            return;
        }

        // 2) 不转向目标：但允许转向镜头
        if (m_SkillData.m_bSnapFacingToCameraOnStart)
        {
            moveSys.SnapFacingToCameraYawImmediate();
            return;
        }
    }
    /*
    private void ApplyPhysicsOverrideOnStart()
    {
        if (m_SkillData.m_PhysicsHz >= 0.19)
            return;
        GlobalSettingsManager.Instance.SetFixedDeltaTime(m_SkillData.m_PhysicsHz);
    }

    private void RestorePhysicsOverrideOnStop()
    {
        if (m_SkillData.m_PhysicsHz >= 0.19)
            return;
        GlobalSettingsManager.Instance.ClearFixedDeltaTime();
    }
    */
}
