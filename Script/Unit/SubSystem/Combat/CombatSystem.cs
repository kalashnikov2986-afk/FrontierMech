using System;
using System.Collections.Generic;
using UnityEngine;


//-----------------------------------------------
// CombatSystem
//-----------------------------------------------
public class CombatSystem : UnitSystemBase
{
    //-----------------------------------
    // Hit Reaction (micro knockback + anim)
    //-----------------------------------
    [Serializable]
    public class HitReaction
    {
        public float m_HitReactCooldown = 0.12f;     // 受击反应最小间隔（秒）
        public float m_HitDistance = 1.0f;     // 平面后退距离（米）
        public float m_HitReactUp = 0.0f;            // 一般不需要抬升
        public float m_HitReactMinDamage = 0.5f;     // 太小的伤害不反应（按你伤害量级调）
        public bool m_HitReactOnMeleeOnly = false;  // 是否只近战触发
        public bool m_HitReactPlayAnim = true;
    }
    //-----------------------------------
    // 攻击/控制状态
    //-----------------------------------
    protected float m_LastTimeAttackedByPlayer = float.NegativeInfinity;
    private float m_LastHitTime = 0.0f;
    protected float m_CurHitCooldown = 0.0f;
    private float m_LastHitReactTime = float.NegativeInfinity;

    protected List<DamageTarget> m_AdditionalDamageTargets = new List<DamageTarget>();
    protected override void OnInitialize()
    {
        for (int i = 0; i < m_UnitCore.GetAttachment().m_BuildinDamageTargets.Count; ++i)
        {
            if (m_UnitCore.GetAttachment().m_BuildinDamageTargets[i] == null || m_UnitCore.GetAttachment().m_BuildinDamageTargets[i].GetCollider() == null)
                Debug.LogError($"{ m_UnitCore.name} BuildinDamageTargets is null");
            m_UnitCore.GetAttachment().m_BuildinDamageTargets[i].GetCollider().gameObject.layer = GameConstants.GetDamageTargetLayerBySide(m_UnitCore.GetBasicSystem().GetSide());
            m_UnitCore.GetAttachment().m_BuildinDamageTargets[i].OnInitialize();
        }

        DamageTargetLink[] dtls = m_UnitCore.GetComponentsInChildren<DamageTargetLink>();
        for (int i = 0; i < dtls.Length; ++i)
        {
            dtls[i].gameObject.layer = GameConstants.GetDamageTargetLayerBySide(m_UnitCore.GetBasicSystem().GetSide());
        }
        
    }
    protected override void OnUninitialize()
    {
        for (int i = 0; i < m_UnitCore.GetAttachment().m_BuildinDamageTargets.Count; ++i)
        {
            m_UnitCore.GetAttachment().m_BuildinDamageTargets[i].OnUninitialize();
        }
    }
    protected override void OnUnitSystemAwake()
    {
        base.OnUnitSystemAwake();
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.FireEvent, OnFire);
    }
    protected override void OnUnitSystemDestroy()
    {
        base.OnUnitSystemDestroy();
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.FireEvent, OnFire);
    }
    protected override void OnUnitSystemStart()
    {
        for (int i = 0; i < m_UnitCore.GetAttachment().m_BuildinDamageTargets.Count; ++i)
        {
            m_UnitCore.GetAttachment().m_BuildinDamageTargets[i].SetUnitCore(m_UnitCore);
        }
    }
    protected override void OnUnitSystemUpdate()
    {
        m_CurHitCooldown += Time.deltaTime;
        
    }
    //-----------------------------------
    // 目标选择
    //-----------------------------------
    public List<DamageTarget> GetDamageTargets()
    {
        List<DamageTarget> targets = m_UnitCore.GetAttachment().m_BuildinDamageTargets;
        List<DamageTarget> curTargets = new List<DamageTarget>();
        for (int i = 0; i < targets.Count; ++i)
        {
            if (targets[i] != null)
            {
                curTargets.Add(targets[i]);
            }
        }
        return curTargets;
    }

    public DamageTarget FindClosestDamagePart(UnitCore enemy)
    {
        DamageTarget target = GetBestDamageTarget(enemy.transform.position, false);
        return target;
    }
    public DamageTarget GetDefaultDamageTarget()
    {
        return m_UnitCore.GetAttachment().m_BuildinDamageTargets[0];
    }

    public DamageTarget GetBestDamageTarget(Vector3 position, bool bVisible)
    {
        float minDistance = float.MaxValue;
        DamageTarget bestTarget = GetDefaultDamageTarget();

        for (int i = 0; i < m_UnitCore.GetAttachment().m_BuildinDamageTargets.Count; ++i)
        {
            DamageTarget target = m_UnitCore.GetAttachment().m_BuildinDamageTargets[i];
            if (target == null || target.IsDestroyed())
            {
                continue;
            }
            Collider collider = target.GetCollider();
            Vector3 closetPointToTarget = collider.ClosestPoint(position);
            float dist = Utility.PlaneDistance(position, closetPointToTarget);
            if(!bVisible || Utility.IsTargetVisible(position, closetPointToTarget))
            {
                if (dist < minDistance)
                {
                    minDistance = dist;
                    bestTarget = target;
                }
            }
        }
        return bestTarget;
    }

    public void UpdateRecoverHP(float dt)
    {
        if (m_UnitCore.GetBasicSystem().GetDynamicData().m_CurHealth.Rate >= m_UnitCore.GetBasicSystem().GetHealthRegenCapRatio())
            return;
        // 处理 HP 自动恢复逻辑
        if (m_UnitCore.GetBasicSystem().GetHealthRegenRate() > 0 && Time.time - m_LastHitTime > m_UnitCore.GetBasicSystem().GetHealthRegenDelay())
        {
            float add = m_UnitCore.GetBasicSystem().GetHealthRegenRate() * dt;
            // 按指定恢复速率增加生命值
            AddHP(add, true);
        }
    }
    public void AddHP(float hpAmount, bool bDispatchEvt)
    {
        float max = m_UnitCore.GetBasicSystem().GetDynamicData().m_CurHealth.Max;
        m_UnitCore.GetBasicSystem().GetDynamicData().m_CurHealth.Cur += hpAmount;
        m_UnitCore.GetBasicSystem().GetDynamicData().m_CurHealth.Cur = Math.Clamp(m_UnitCore.GetBasicSystem().GetDynamicData().m_CurHealth.Cur, 0, max);
        if(bDispatchEvt)
            m_UnitCore.GetEventSystem().Dispatch(CustomEventData.EventType.DamageEvent, new DamageEventData() { m_DmgInfo = null, m_DmgToHP = hpAmount });
    }
    public void UpdateRecoverShield(float dt)
    {
        if (m_UnitCore.GetBasicSystem().GetDynamicData().m_CurShield.Rate >= m_UnitCore.GetBasicSystem().GetShieldRegenCapRatio())
            return;
        // 处理 Shield 自动恢复逻辑
        if (m_UnitCore.GetBasicSystem().GetShieldRegenRate() > 0 && Time.time - m_LastHitTime > m_UnitCore.GetBasicSystem().GetShieldRegenDelay())
        {
            float add = m_UnitCore.GetBasicSystem().GetShieldRegenRate() * dt;

            AddShield(add, true);
        }
    }
    public void AddShield(float shieldAmount, bool bDispatchEvt)
    {
        float max = m_UnitCore.GetBasicSystem().GetDynamicData().m_CurShield.Max;
        m_UnitCore.GetBasicSystem().GetDynamicData().m_CurShield.Cur += shieldAmount;
        m_UnitCore.GetBasicSystem().GetDynamicData().m_CurShield.Cur = Math.Clamp(m_UnitCore.GetBasicSystem().GetDynamicData().m_CurShield.Cur, 0, max);
        if (bDispatchEvt)
            m_UnitCore.GetEventSystem().Dispatch(CustomEventData.EventType.DamageEvent, new DamageEventData() { m_DmgInfo = null, m_DmgToShield = shieldAmount });
    }
    public void AddDamageTargetCoverage(DamageTarget coverage)
    {
        if (m_AdditionalDamageTargets.Contains(coverage))
            return;
        m_AdditionalDamageTargets.Add(coverage);
    }
    public void RemoveDamageTargetCoverage(DamageTarget coverage)
    {
        if (!m_AdditionalDamageTargets.Contains(coverage))
            return;
        m_AdditionalDamageTargets.Remove(coverage);
    }
    public float DamageTargetCoverage(float damage, DamageInfo dmg)
    {
        List<DamageTarget> allTargets = new List<DamageTarget>();
        allTargets.AddRange(m_AdditionalDamageTargets);
        allTargets.AddRange(m_UnitCore.GetAttachment().m_BuildinDamageTargets);
        for (int i = 0; i < allTargets.Count; ++i)
        {
            if(allTargets[i].m_TargetVolumeType == GameConstants.DamageTargetVolume.ShieldCoverage)
            {
                float curHP = allTargets[i].m_CurDamageTargetHP;
                if(curHP > 0)
                {
                    allTargets[i].TakeDamage(damage, dmg);
                    if (allTargets[i].m_CurDamageTargetHP > 0.0f)
                    {
                        return 0;
                    }
                }
            }
        }
        return damage;
    }

    //======================================================================
    // 受击/伤害/击破
    //======================================================================
    public void TakeDamage(DamageInfo dmg)
    {
        Debug.Assert(dmg.m_DamageTarget != null);
        //if (!m_UnitCore.GetBasicSystem().CanBeDamage())
        //    return;
        float damage = dmg.m_DamageValue;
        float dmgToShield = 0;
        bool bHit = false;
        bool bBreak = false;
        bool bFireToCoverage = false;
        bool bFireToShield = false;
        bool bFireToDamage = false;
        bool bFireToDead = false;

        if (damage > 0.0f && dmg.m_DamageDealer != null && dmg.m_DamageDealer.GetBasicSystem().IsControlledByPlayer())
        {
            MarkAttackedByPlayer();
            
            //m_LastHitByPlayer = true;
        }

        damage = m_UnitCore.GetCombatSystem().DamageTargetCoverage(damage, dmg);
        if (damage > 0.0f)
        {
            m_LastHitTime = Time.time;
            m_UnitCore.GetUnitVisualSystem().PlayHitFlash();
        }
        else
        {
            bFireToCoverage = true;

            //CombatFeedEvent
            if (dmg.m_DamageDealer != null && dmg.m_DamageDealer == LevelUnitManager.Instance.GetCurrentControl())
            {
                CombatFeedEventData evt = new CombatFeedEventData();
                evt.m_FeedType = CombatFeedType.Coverage;
                evt.m_TargetUnit = m_UnitCore;
                evt.m_Amount = (int)damage;
                dmg.m_DamageDealer.GetEventSystem().Dispatch(CustomEventData.EventType.CombatFeedEvent, evt);
            }
        }
        if (m_UnitCore.GetBasicSystem().GetDynamicData().m_CurShield.Cur > 0.0f)
        {
            float restDamage = damage - m_UnitCore.GetBasicSystem().GetDynamicData().m_CurShield.Cur;
            if (restDamage <= 0.0f)
            {
                dmgToShield = damage;
                AddShield(-damage, false);
                damage = 0.0f;
                dmg.m_DamageValue = 0.0f;

                if (dmg.m_DamageDealer != null && dmg.m_DamageDealer == LevelUnitManager.Instance.GetCurrentControl())
                {
                    CombatFeedEventData evt = new CombatFeedEventData();
                    evt.m_FeedType = CombatFeedType.HitShield;
                    evt.m_TargetUnit = m_UnitCore;
                    evt.m_Amount = (int)(damage);
                    dmg.m_DamageDealer.GetEventSystem().Dispatch(CustomEventData.EventType.CombatFeedEvent, evt);
                }
            }
            else
            {
                dmgToShield = m_UnitCore.GetBasicSystem().GetDynamicData().m_CurShield.Cur;
                AddShield(-dmgToShield, false);
                damage = restDamage;
                dmg.m_DamageValue = damage;
                bFireToShield = true;

                if (dmg.m_DamageDealer != null && dmg.m_DamageDealer == LevelUnitManager.Instance.GetCurrentControl())
                {
                    CombatFeedEventData evt = new CombatFeedEventData();
                    evt.m_FeedType = CombatFeedType.HitShield;
                    evt.m_TargetUnit = m_UnitCore;
                    evt.m_Amount = (int)(damage);
                    dmg.m_DamageDealer.GetEventSystem().Dispatch(CustomEventData.EventType.CombatFeedEvent, evt);
                }
            }
        }
        if (dmg.m_DamageValue > 0.0f)
        {
            bHit = ProcessHit(damage, dmg);
            bBreak = ProcessBreak(damage, dmg);
            bFireToDamage = true;
        }
        
        if (!m_UnitCore.GetBasicSystem().IsDead())
        {
            TryHitReaction(dmg, damage);
        }
        if (!m_UnitCore.GetBasicSystem().CanBeDamage())
            return;
        AddHP(-damage, false);

        if(bFireToDamage)
        {
            if (dmg.m_DamageDealer != null && dmg.m_DamageDealer == LevelUnitManager.Instance.GetCurrentControl())
            {
                CombatFeedEventData evt = new CombatFeedEventData();
                evt.m_FeedType = CombatFeedType.Hit;
                evt.m_TargetUnit = m_UnitCore;
                evt.m_Amount = (int)(damage);
                dmg.m_DamageDealer.GetEventSystem().Dispatch(CustomEventData.EventType.CombatFeedEvent, evt);
            }
        }

        m_UnitCore.GetBasicSystem().CheckDead(dmg.m_DamageDealer);
        if(m_UnitCore.GetBasicSystem().IsDead())
        {
            bFireToDead = true;

            if (dmg.m_DamageDealer != null && dmg.m_DamageDealer == LevelUnitManager.Instance.GetCurrentControl())
            {
                CombatFeedEventData evt = new CombatFeedEventData();
                evt.m_FeedType = CombatFeedType.Kill;
                evt.m_TargetUnit = m_UnitCore;
                evt.m_Amount = 0;
                dmg.m_DamageDealer.GetEventSystem().Dispatch(CustomEventData.EventType.CombatFeedEvent, evt);
            }
        }
        DamageEventData data = new DamageEventData();
        data.m_DmgInfo = dmg;
        data.m_DmgToShield = -dmgToShield;
        data.m_DmgToHP = -damage;
        data.m_bHit = bHit;
        data.m_bBreak = bBreak;
        m_UnitCore.GetEventSystem().Dispatch(CustomEventData.EventType.DamageEvent, data);

        FireEventData fireEventData = new FireEventData();
        fireEventData.m_TargetUnit = m_UnitCore;
        fireEventData.m_bFireToCoverage = bFireToCoverage;
        fireEventData.m_bFireToShield = bFireToShield;
        fireEventData.m_bFireToDamage = bFireToDamage;
        fireEventData.m_bFireToDead = bFireToDead;
        if(dmg.m_DamageDealer)
            dmg.m_DamageDealer.GetEventSystem().Dispatch(CustomEventData.EventType.FireEvent, fireEventData);

        //if (!m_UnitCore.GetBasicSystem().IsDead())
        //{
        //    TryHitReaction(dmg, damage);
        //}
    }

    private bool ProcessHit(float damage, DamageInfo dmg)
    {
        if(m_UnitCore.GetBasicSystem().IsControlledByPlayer())
            return false;
        if (m_UnitCore.GetUnitData().m_MaxHitValue > 0.0f || (dmg.m_BulletDamageType & GameConstants.BulletDamageType.Melee) != 0)
        {
            if (m_CurHitCooldown > GameConstants.HitCooldown)
            {
                m_UnitCore.GetBasicSystem().GetDynamicData().m_CurHitValue += dmg.m_DamageValue;

                if (m_UnitCore.GetBasicSystem().GetDynamicData().m_CurHitValue >= m_UnitCore.GetUnitData().m_MaxHitValue || (dmg.m_BulletDamageType & GameConstants.BulletDamageType.Melee) != 0)
                {
                    m_UnitCore.GetBasicSystem().GetDynamicData().m_CurHitValue = 0.0f;
                    m_CurHitCooldown = 0.0f;
                    return true;
                }
            }
        }
        return false;
    }

    private bool ProcessBreak(float damage, DamageInfo dmg)
    {
        if (m_UnitCore.GetBasicSystem().IsControlledByPlayer())
            return false;
        if (!m_UnitCore.GetBasicSystem().CanBeDamage())
            return false;
        if (m_UnitCore.GetBasicSystem().GetCurrentStatus().GetStatus() == GameConstants.UnitStatus.Healthy)
        {
            if (m_UnitCore.GetUnitData().m_MaxBreakHPRate > 0.0f)
            {
                m_UnitCore.GetBasicSystem().GetDynamicData().m_CurBreakValue += dmg.m_BreakRate * dmg.m_DamageValue;
                if (m_UnitCore.GetBasicSystem().GetDynamicData().m_CurBreakValue >= m_UnitCore.GetUnitData().m_MaxBreakHPRate * m_UnitCore.GetBasicSystem().GetHealthMax())
                {
                    m_UnitCore.GetBasicSystem().ChangeStatus(GameConstants.UnitStatus.Break);
                    return true;
                }
            }
        }
        return false;
    }
    public void BuffDamage(int HP, UnitCore dealer)
    {
        DamageInfo dmg = new DamageInfo();
        dmg.m_DamageDealer = dealer;
        AddHP(HP, false);
        m_UnitCore.GetBasicSystem().CheckDead(dmg.m_DamageDealer);

        DamageEventData data = new DamageEventData();
        data.m_DmgInfo = dmg;
        data.m_DmgToHP = HP;
        m_UnitCore.GetEventSystem().Dispatch(CustomEventData.EventType.DamageEvent, data);
    }
    public float GetLastTimeAttackedByPlayer()
    {
        return m_LastTimeAttackedByPlayer;
    }
    public void MarkAttackedByPlayer()
    {
        m_LastTimeAttackedByPlayer = Time.time;
    }

    public List<DamageTarget> GetCritcalTargets()
    {
        List<DamageTarget> targets = new List<DamageTarget>();
        for (int i = 0; i < m_UnitCore.GetAttachment().m_BuildinDamageTargets.Count; ++i)
        {
            if(m_UnitCore.GetAttachment().m_BuildinDamageTargets[i].m_TargetType == GameConstants.DamageTargetType.CriticalBodyPart)
                targets.Add(m_UnitCore.GetAttachment().m_BuildinDamageTargets[i]);
        }
        return targets;
    }
    private void OnFire(CustomEventData arg)
    {
        FireEventData evt = (FireEventData)arg;// 将事件数据转换为 KillUnitEventData 类型
        if (evt != null && evt.m_bFireToDead)
        {
            if (evt.m_TargetUnit != null && evt.m_TargetUnit.GetBasicSystem().GetSide() != GameConstants.Side.SideA
                 && GetUnitCore().GetBasicSystem().GetSide() == GameConstants.Side.SideA)
            {
                //UnitCore unit = LevelUnitManager.Instance.GetCurrentControl();

                GlobalGameRewardManager rewardMgr = GlobalGameManager.Instance.m_GlobalGameRewardManager;
                int mailId;
                TransferBundle grantedReward;
                bool ok = rewardMgr.TryGrantRewardGroupByGuid(
                    evt.m_TargetUnit.GetUnitData().m_RewardGroupGuid,
                    false,
                    out mailId,
                    out grantedReward);

                if (!ok)
                {
                    Debug.LogWarning("[KillReward] Grant failed. guid=" + evt.m_TargetUnit.GetUnitData().m_RewardGroupGuid);
                    return;
                }
                //else if(unit == m_UnitCore)
                {
                    if (grantedReward.m_Items.Count > 0)
                    {
                        LevelUIManager.Instance.m_CommonUI.m_CombatFeedPanel.PushItem();
                    }
                    else if (grantedReward.m_Currency.m_RareCredits != 0)
                    {
                        LevelUIManager.Instance.m_CommonUI.m_CombatFeedPanel.PushRareCredits(grantedReward.m_Currency.m_RareCredits);
                    }
                    else if (grantedReward.m_Currency.m_Credits != 0)
                    {
                        LevelUIManager.Instance.m_CommonUI.m_CombatFeedPanel.PushCredits(grantedReward.m_Currency.m_Credits);
                    }

                    Debug.Log("[KillReward] Grant success. guid=" + evt.m_TargetUnit.GetUnitData().m_RewardGroupGuid);
                }
                //if (unit == GetUnitCore())
                //{
                //float value = evt.m_TargetUnit.GetUnitData().m_KillAddUltimateValue;
                //AddUltimateCooldown(value);
                //}
                //else if (unit != null)
                //{
                //unit.GetEventSystem().Dispatch(CustomEventData.EventType.FireEvent, arg);
                //}
            }
        }
        if (evt != null && evt.m_TargetUnit != null)
        {
            if (evt != null && evt.m_TargetUnit != null)
            {
                NotifyCombat(evt.m_TargetUnit);
            }
        }
    }
    private void NotifyCombat(UnitCore target)
    {
        if (!target) return;
        if (m_UnitCore.GetBasicSystem().GetSide() != target.GetBasicSystem().GetSide())
        {
            LevelSpawnManager.Instance.GetPerception().NotifyCombatHot();
        }
    }
    private void TryHitReaction(DamageInfo dmg, float finalDamageToHP)
    {
        // 1) 只处理 NPC（你需求是 NPC）
        if (m_UnitCore.GetBasicSystem().IsControlledByPlayer())
            return;
        if (!m_UnitCore.GetUnitData().m_bHitBack)
            return;

        // 2) 节流
        if (Time.time < m_LastHitReactTime + m_UnitCore.GetUnitData().m_HitReaction.m_HitReactCooldown)
            return;

        // 3) 必要条件
        if (finalDamageToHP < m_UnitCore.GetUnitData().m_HitReaction.m_HitReactMinDamage)
            return;

        if (m_UnitCore.GetUnitData().m_HitReaction.m_HitReactOnMeleeOnly && (dmg.m_BulletDamageType & GameConstants.BulletDamageType.Melee) == 0)
            return;

        // 4) 是否允许移动（被 Freeze / Downed / Dead / 不能移动时不退）
        if (!m_UnitCore.GetBasicSystem().CanMove())
            return;

        // 5) 计算“击退方向”
        Vector3 dir = Vector3.zero;

        // 有攻击者：从攻击者指向我 -> 我向后退（远离攻击者）
        if (dmg.m_DamageDealer != null)
        {
            dir = (m_UnitCore.GetPosition() - dmg.m_DamageDealer.GetPosition());
            dir.y = 0f;
        }
        else
        {
            // 没有攻击者：退向自身后方
            dir = m_UnitCore.transform.forward;
            dir.y = 0f;
            dir = -dir;
        }

        if (dir.sqrMagnitude < 0.0001f)
            return;

        dir.Normalize();

        // 6) 微后退位移（用 MovementSystemBase 的“帧累积移动”最不打架）
        Vector3 dMove = dir * m_UnitCore.GetUnitData().m_HitReaction.m_HitDistance;
        dMove.y += m_UnitCore.GetUnitData().m_HitReaction.m_HitReactUp;

        AIMovementSystem aiMov = m_UnitCore.GetAIMovementSystem();
        if (aiMov != null)
        {
            aiMov.AddFrameAccumulatedMove(dMove);
            // 若你发现 nav agent 会“拉回去”，可以在这里短暂 Stop 一下（可选）
            // aiMov.Stop();
        }
        else
        {
            PlayerMovementSystem pm = m_UnitCore.GetPlayerMoveSystem();
            if (pm != null)
            {
                pm.AddFrameAccumulatedMove(dMove);
            }
        }

        // 7) 动画（两种做法：A. 强制 PlayHit；B. 只靠 DamageEvent 的 evt.m_bHit）
        if (m_UnitCore.GetUnitData().m_HitReaction.m_HitReactPlayAnim)
        {
            AnimatorSystemBase animSys = m_UnitCore.GetAnimatorSystem();
            if (animSys != null)
            {
                animSys.PlayHit(); // 内部自带 m_PlayHitInterval 节流
            }
        }

        m_LastHitReactTime = Time.time;
    }
}
