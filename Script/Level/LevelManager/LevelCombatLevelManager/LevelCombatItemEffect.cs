using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// LevelCombatItemEffect
// - 根据 LootDataStatic 配置，在关卡中执行道具效果
// - 当前仅支持：HealHP（回复 HP）
//-----------------------------------
public class LevelCombatItemEffect
{
    private readonly LevelCombatLevelManager m_Manager;
    private bool m_IsUsingItem = false;
    private Action m_FinishCB = null;
    public LevelCombatItemEffect(LevelCombatLevelManager manager)
    {
        m_Manager = manager;
    }

    //-----------------------------------
    // 对外：尝试使用一个道具
    // 返回 true 表示效果已成功应用并完成消耗
    //-----------------------------------
    public bool TryUseItem(LootDataInstance item, UnitCore user, Action finishCB)
    {
        m_FinishCB = null;
        if (item == null)
            return false;

        DataAssetLoot stat = item.GetStaticData();
        if (stat == null)
            return false;

        // 1) 检查是否标记为可使用
        if (!stat.GetItemType().Useable())
        {
            // 未标记为 Usable，不允许使用
            return false;
        }

        // 2) 检查是否有配置实际效果
        LootUseEffectType effectType = stat.GetItemType().GetLootUseEffectType();
        if (effectType == LootUseEffectType.None)
        {
            return false;
        }
        float useTime = stat.GetUseTime();
        if (!NeedEffect(effectType, stat, item, user))
            return false;
        m_FinishCB = finishCB;
        if (useTime <= 0.0001f)
        {
            float consumeAmount = ApplyEffect(effectType, stat, item, user);
            if (consumeAmount == 0f)
                return false;

            ApplyConsume(stat, item, consumeAmount);
            m_FinishCB?.Invoke();
            m_FinishCB = null;
            return true;
        }

        // 读条：时间到后才生效并消耗
        if (m_Manager == null)
            return false;

        if (m_IsUsingItem)
            return false;

        m_IsUsingItem = true;
        GameMain.Instance.StartCoroutine(CoUseItemWithProgress(effectType, stat, item, user, useTime));
        return true;
    }

    private IEnumerator CoUseItemWithProgress(
       LootUseEffectType effectType,
       DataAssetLoot stat,
       LootDataInstance item,
       UnitCore user,
       float useTime)
    {
        ItemUsingPanel panel = LevelUIManager.Instance.m_CombatUI.m_ItemUsingPanel;
        if (panel != null)
        {
            // title：不额外引入本地化字段，直接用 stat.name（你若有标题key，替换这里即可）
            panel.StartProgress(stat != null ? stat.name : "Using Item", useTime);
        }

        float t = 0f;
        while (t < useTime)
        {
            t += Time.deltaTime;

            if (panel != null)
            {
                panel.UpdateProgress(t, useTime);
            }

            yield return null;
        }

        float consumeAmount = ApplyEffect(effectType, stat, item, user);
        if (consumeAmount != 0f)
        {
            ApplyConsume(stat, item, consumeAmount);

            if (panel != null)
            {
                panel.UpdateProgress(useTime, useTime);
                panel.StopProgress(true);
            }
        }
        else
        {
            if (panel != null)
            {
                panel.StopProgress(false);
            }
        }
        m_FinishCB?.Invoke();
        m_FinishCB = null;
        m_IsUsingItem = false;
    }

    private bool NeedEffect(LootUseEffectType effectType,
        DataAssetLoot stat,
        LootDataInstance item,
        UnitCore user)
    {
        switch (effectType)
        {
            case LootUseEffectType.HealMech:
                return NeedHealMech(stat, item, user);
            case LootUseEffectType.HealTrain:
                return NeedHealTrain(stat, item, user);
            case LootUseEffectType.Toss:
                return true;
            case LootUseEffectType.Revive:
                return NeedRevive(stat, item, user);

            default:
                // 未实现的效果类型
                return false;
        }
    }

    private bool NeedRevive(DataAssetLoot stat, LootDataInstance item, UnitCore user)
    {
        UnitCore uc = LevelUnitManager.Instance.GetWanderMech();
        if(uc.GetBasicSystem().IsDowned())
        {
            return true;
        }
        return false;
    }
    private float ApplyRevive(DataAssetLoot stat, LootDataInstance item, UnitCore user)
    {
        UnitCore uc = LevelUnitManager.Instance.GetWanderMech();
        if (uc.GetBasicSystem().IsDowned())
        {
            uc.GetBasicSystem().Revive();
            LevelCombatLevelManager.Instance.m_LevelCombatRevive.Cancel();
            return 1.0f;
        }
        return 0;
    }

    //-----------------------------------
    // 内部：分发到具体效果
    //-----------------------------------
    private float ApplyEffect(
        LootUseEffectType effectType,
        DataAssetLoot stat,
        LootDataInstance item,
        UnitCore user)
    {
        switch (effectType)
        {
            case LootUseEffectType.HealMech:
                return ApplyHealMech(stat, item, user);
            case LootUseEffectType.HealTrain:
                return ApplyHealTrain(stat, item, user);
            case LootUseEffectType.Toss:
                return ApplyProjectile(stat, item, user);
            case LootUseEffectType.Revive:
                return ApplyRevive(stat, item, user);
            default:
                // 未实现的效果类型
                return 0;
        }
    }

    private void ApplyConsume(DataAssetLoot stat, LootDataInstance item, float consumeAmount)
    {
        if (item == null || stat == null)
            return;

        InventoryDataInstance inv = item.GetInventoryDataInstance();
        if (inv == null)
            return;

        int slotIndex = item.GetSlotIndex();
        if (slotIndex < 0 || slotIndex >= inv.GetSlotCount())
            return;

        float maxDurability = stat.GetMaxDurability();

        // ==========================
        // 1) 有耐久：按耐久消耗
        // ==========================
        if (maxDurability > 0.0f)
        {
            float oldDurability = item.GetDurability();
            float newDurability = oldDurability - consumeAmount;

            if (newDurability <= 0.01f)
            {
                // 耐久耗尽：直接移除该物品
                inv.TakeOut(slotIndex);
            }
            else
            {
                item.SetDurability(newDurability);
            }

            return;
        }

        // ==========================
        // 2) 无耐久：按数量消耗
        // ==========================
        inv.ConsumeFromSlot(slotIndex, 1);
    }


    //-----------------------------------
    // 内部：恢复 HP
    // - 使用 stat.m_EffectValue 作为恢复量
    // - 具体怎么加血交给你的 Unit / BasicSystem
    //-----------------------------------
    private bool NeedHealMech(DataAssetLoot stat, LootDataInstance item, UnitCore user)
    {
        float rate = stat.GetEffectRate();
        if (rate <= 0f)
            return false;

        UnitCore uc = LevelUnitManager.Instance.GetWanderMech();
        float hpNeed = uc.GetBasicSystem().GetDynamicData().m_CurHealth.Max
                     - uc.GetBasicSystem().GetDynamicData().m_CurHealth.Cur;

        if (hpNeed <= 0f)
            return false;
        return true;
    }
    private float ApplyHealMech(DataAssetLoot stat, LootDataInstance item, UnitCore user)
    {
        float rate = stat.GetEffectRate();
        if (rate <= 0f)
            return 0f;

        UnitCore uc = LevelUnitManager.Instance.GetWanderMech();
        float hpNeed = uc.GetBasicSystem().GetDynamicData().m_CurHealth.Max
                     - uc.GetBasicSystem().GetDynamicData().m_CurHealth.Cur;

        if (hpNeed <= 0f)
            return 0f;

        if (item.GetStaticData().GetMaxDurability() > 0f)
        {
            float has = item.GetDurability();
            float use = Mathf.Min(has, item.GetStaticData().GetDurabilityPerUse());
            float consumeHp = Mathf.Min(hpNeed, use * rate);

            uc.GetCombatSystem().AddHP(consumeHp, true);
            return consumeHp / rate; // 返回消耗的耐久量
        }
        else
        {
            float consumeHp = Mathf.Min(hpNeed, rate);
            uc.GetCombatSystem().AddHP(consumeHp, true);
            return 1.0f; // 返回消耗 1 个
        }
    }
    private bool NeedHealTrain(DataAssetLoot stat, LootDataInstance item, UnitCore user)
    {
        float rate = stat.GetEffectRate();
        if (rate <= 0f)
            return false;

        UnitCore uc = LevelUnitManager.Instance.GetHoverTrain();
        float hpNeed = uc.GetBasicSystem().GetDynamicData().m_CurHealth.Max
                     - uc.GetBasicSystem().GetDynamicData().m_CurHealth.Cur;

        if (hpNeed <= 0f)
            return false;
        return true;
    }
    private float ApplyHealTrain(DataAssetLoot stat, LootDataInstance item, UnitCore user)
    {
        float rate = stat.GetEffectRate();
        if (rate <= 0f)
            return 0f;

        UnitCore uc = LevelUnitManager.Instance.GetHoverTrain();
        float hpNeed = uc.GetBasicSystem().GetDynamicData().m_CurHealth.Max
                     - uc.GetBasicSystem().GetDynamicData().m_CurHealth.Cur;

        if (hpNeed <= 0f)
            return 0f;

        if (item.GetStaticData().GetMaxDurability() > 0f)
        {
            float has = item.GetDurability();
            float use = Mathf.Min(has, item.GetStaticData().GetDurabilityPerUse());
            float consumeHp = Mathf.Min(hpNeed, use * rate);

            uc.GetCombatSystem().AddHP(consumeHp, true);
            return consumeHp / rate;
        }
        else
        {
            float consumeHp = Mathf.Min(hpNeed, rate);
            uc.GetCombatSystem().AddHP(consumeHp, true);
            return 1.0f;
        }
    }
    
    private float ApplyProjectile(DataAssetLoot stat, LootDataInstance item, UnitCore user)
    {
        if (stat == null || item == null || user == null)
            return 0f;

        // 1) 取道具绑定的 SkillData
        SkillData skillData = stat.GetItemSkillData();
        if (skillData == null)
            return 0f;

        if (m_Manager == null)
            return 0f;

        LevelSkillRuntimeManager skillMgr = LevelCombatLevelManager.Instance.m_LevelSkillRuntimeManager;
        if (skillMgr == null)
            return 0f;

        // 3) 选择目标或落点（这里给一个通用方案：从相机中心射线）
        //UnitCore targetUnit;
        //DamageTarget dt;
        //Vector3 pos;
        //bool hasTarget = false;// TryGetItemSkillAim(user, out targetUnit, out dt, out pos);

        Action onSkillEnd = () =>
        {
            // 这里才代表“道具技能”真正结束
            m_FinishCB?.Invoke();
            m_FinishCB = null;
            m_IsUsingItem = false;
        };

        bool started = false;

        WeaponSlotEntryTrans slotEntry = user.GetSlotWeaponSystem().GetSlotEntryTrans(GameConstants.BodyPartIndex.AbilitySlot);
        //started = skillMgr.TryUseItemSkill(skillData, user, LevelCameraManager.Instance.GetCameraCenterPt(out bool bValide), onSkillEnd);
        started = skillMgr.TryUseItemSkill(skillData, user, slotEntry.m_MuzzleTransform.position + slotEntry.m_MuzzleTransform.forward * 100.0f, onSkillEnd);

        if (!started)
        {
            // 启动失败：还原状态，别卡住
            m_IsUsingItem = false;
            return 0f;
        }

        // 5) 返回消耗量（耐久道具按 DurabilityPerUse，否则按 1 个）
        float maxDurability = stat.GetMaxDurability();
        if (maxDurability > 0.0f)
        {
            float use = Mathf.Max(0.0f, stat.GetDurabilityPerUse());
            if (use <= 0.0001f)
                use = 1.0f; // 兜底
            return use;
        }

        return 1.0f;
    }


}
