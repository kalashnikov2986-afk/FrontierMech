using System;
using System.Collections.Generic;
using UnityEngine;

public static class SkillDecision
{
    public static SkillRuntime DetermineSkillToUse(PawnAISystem AI, int skillUsageMask, out UnitCore skillTarget, out DamageTarget dt)
    {
        if(AI.GetPawnAIScript() != null)
        {
            SkillRuntime skill = AI.GetPawnAIScript().DetermineSkillToUse(AI, skillUsageMask, out skillTarget, out dt);
            return skill;
        }
        else
        {
            SkillRuntime skill = DetermineSkillToUseFallback(AI, skillUsageMask, out skillTarget, out dt);
            return skill;
        }
    }

    //挑选BUFF类技能
    private static SkillRuntime DetermineBuff(PawnAISystem AI, out UnitCore skillTarget, out DamageTarget dt)
    {
        skillTarget = null;
        dt = null;
        List<SkillRuntime> skills = AI.GetUnitCore().GetSkillSystem().GetAvailableAttackSkillsByUsage((int)AttackSkillUsage.SkillBuff, true);
        for (int i = 0; i < skills.Count; i++)
        {
            if (!skills[i].GetSkillBuffData())
                continue;
            //防御类的BUFF，受攻击一定时间内使用
            if (AI.GetBlackboard().GetLastFireTimeLess(GameConstants.DefendBuffUseTime))
            {
                if (skills[i].GetSkillBuffData().m_BuffType == GameConstants.BuffType.BindShield 
                    || skills[i].GetSkillBuffData().m_BuffType == GameConstants.BuffType.RemoteShield
                    || skills[i].GetSkillBuffData().m_BuffType == GameConstants.BuffType.StatusModifier)
                    //|| buffs[i].GetSkillData().m_BuffData.m_BuffType == BuffType.Stealth)
                {
                    skillTarget = AI.GetUnitCore();
                    dt = AI.GetUnitCore().GetCombatSystem().GetDefaultDamageTarget();
                    return skills[i];
                }
            }
            // 血量恢复BUFF
            if (AI.GetUnitCore().GetBasicSystem().GetDynamicData().m_CurHealth.Rate < 0.5f)
            {
                if (skills[i].GetSkillBuffData().m_BuffType == GameConstants.BuffType.HealHP)
                {
                    skillTarget = AI.GetUnitCore();
                    dt = skillTarget.GetCombatSystem().GetDefaultDamageTarget();
                    return skills[i];
                }
            }
            UnitCore target = AI.GetCurTarget();
            if (target != null)
            {
                float r = UnityEngine.Random.Range(0.0f, 1.0f);
                //Roar
                if (skills[i].GetSkillBuffData().m_BuffType == GameConstants.BuffType.Roar && !AI.HasRoared())
                {
                    bool bRoar = (AI.IsLeader()|| AI.GetAIData().m_bRoarFirst);
                    if (bRoar)//.GetUnitCore().GetBasicSystem().GetDynamicData().m_CurHealth.Rate < 0.75f)
                    {
                        if (Utility.PlaneDistance(target.transform.position, AI.GetUnitCore().transform.position) < AI.GetAIData().m_CombatPreferedDist * 1.2f)
                        {
                            skillTarget = target;
                            dt = target.GetCombatSystem().GetDefaultDamageTarget();
                            return skills[i];
                        }
                    }
                  
                }
                if (skills[i].GetSkillBuffData().m_BuffType == GameConstants.BuffType.Stealth)
                {
                    if (Utility.PlaneDistance(target.transform.position, AI.GetUnitCore().transform.position) < AI.GetAIData().m_CombatPreferedDist)
                    {
                        skillTarget = AI.GetUnitCore();
                        dt = skillTarget.GetCombatSystem().GetDefaultDamageTarget();
                        return skills[i];
                    }
                }
            }
        }
        return null;
    }
    //挑选主动攻击远程类技能,技能释放距离合适且当前冷却时间最小的技能
    private static SkillRuntime DetermineDefend(PawnAISystem AI)
    {
        DamageTarget dt = AI.GetCurDamageTarget();
        if(dt == null)
        {
            return null;
        }
        float dist = Utility.PlaneDistance(AI.GetUnitCore().transform.position, dt.transform.position);
        List<SkillRuntime> skills = AI.GetUnitCore().GetSkillSystem().GetAvailableAttackSkillsByUsage((int)AttackSkillUsage.SkillDefend, true);
        SkillRuntime smallestAvailableTimeSkill = null;
        float smallestAvailableTime = float.MaxValue;
        foreach (SkillRuntime skill in skills)
        {
            float rangeMin = skill.GetSkillData().m_CommonWeaponData.m_RangeMin;
            float rangeMax = AI.GetUnitCore().GetBasicSystem().GetWeaponRange(skill.GetSkillData().m_CommonWeaponData);
            if (dist >= rangeMin && dist <= rangeMax)
            {
                float availableTime = skill.AvailableTime();
                if (availableTime < smallestAvailableTime)
                {
                    smallestAvailableTime = availableTime;
                    smallestAvailableTimeSkill = skill;
                }
            }
        }
        return smallestAvailableTimeSkill;
    }

    //挑选主动攻击近战类技能,技能选择距离最合适且当前冷却时间最小。
    private static SkillRuntime DetermineEngage(PawnAISystem AI)
    {
        DamageTarget dt = AI.GetCurDamageTarget();
        if (dt == null)
        {
            return null;
        }
        Collider collider = dt.GetCollider();
        Vector3 closetPointToTarget = collider.ClosestPoint(AI.GetUnitCore().transform.position);
        float closetDist = Utility.PlaneDistance(AI.GetUnitCore().transform.position, closetPointToTarget);
        List<SkillRuntime> skills = AI.GetUnitCore().GetSkillSystem().GetAvailableAttackSkillsByUsage((int)AttackSkillUsage.SkillEngage, true);
        SkillRuntime smallestAvailableTimeSkill = null;
        float smallestAvailableTime = float.MaxValue; // Start with a large value
        float smallDist = 9999.0f;
        foreach (SkillRuntime skill in skills)
        {
            float useRangeMin = skill.GetSkillData().m_CommonWeaponData.m_RangeMin;
            float useRangeMax = AI.GetUnitCore().GetBasicSystem().GetWeaponRange(skill.GetSkillData().m_CommonWeaponData);

            float averageDist = (useRangeMin + useRangeMax) / 2.0f;
            if (closetDist >= useRangeMin && closetDist <= useRangeMax)
            {
                float curDist = MathF.Abs(closetDist - averageDist);
                if (smallDist > curDist)
                {
                    smallDist = curDist;
                    smallestAvailableTimeSkill = skill;
                }
            }

        }
        if (smallestAvailableTimeSkill == null)
        {
            foreach (SkillRuntime skill in skills)
            {
                float selectRangeMin = skill.GetSkillData().m_SelectRangeMin;
                float selectRangeMax = skill.GetSkillData().m_SelectRangeMax;
                float useRangeMin = skill.GetSkillData().m_CommonWeaponData.m_RangeMin;
                float useRangeMax = AI.GetUnitCore().GetBasicSystem().GetWeaponRange(skill.GetSkillData().m_CommonWeaponData);

                if (closetDist >= selectRangeMin && closetDist <= selectRangeMax)
                {
                    float availableTime = skill.AvailableTime();
                    if (availableTime < smallestAvailableTime)
                    {
                        smallestAvailableTime = availableTime;
                        smallestAvailableTimeSkill = skill;
                    }
                }
            }
        }

        
        return smallestAvailableTimeSkill;
    }

    //挑选移动类攻击技能
    private static SkillRuntime DetermineMovement(PawnAISystem AI)
    {
        DamageTarget dt = AI.GetCurDamageTarget();
        if (dt == null)
        {
            return null;
        }
        float dist = Utility.PlaneDistance(AI.GetUnitCore().transform.position, dt.transform.position);
        List<SkillRuntime> skills = AI.GetUnitCore().GetSkillSystem().GetAvailableAttackSkillsByUsage((int)AttackSkillUsage.SkillMovement, true);
        SkillRuntime smallestAvailableTimeSkill = null;
        float smallestAvailableTime = float.MaxValue; // Start with a large value

        foreach (SkillRuntime skill in skills)
        {
            float rangeMin = skill.GetSkillData().m_CommonWeaponData.m_RangeMin;
            float rangeMax = AI.GetUnitCore().GetBasicSystem().GetWeaponRange(skill.GetSkillData().m_CommonWeaponData);

            if (dist >= rangeMin && dist <= rangeMax)
            {
                // Compare the skill's AvailableTime and select the one with the smallest value
                float availableTime = skill.AvailableTime();
                if (availableTime < smallestAvailableTime)
                {
                    smallestAvailableTime = availableTime;
                    smallestAvailableTimeSkill = skill;
                }
            }
        }
        return smallestAvailableTimeSkill;
    }

    //挑选紧急防御类攻击技能
    private static SkillRuntime DetermineEmergency(PawnAISystem AI)
    {
        DamageTarget dt = AI.GetCurDamageTarget();
        if (dt == null)
        {
            return null;
        }
        Collider collider = dt.GetCollider();
        Vector3 closetPointToTarget = collider.ClosestPoint(AI.GetUnitCore().transform.position);
        float closetDist = Utility.PlaneDistance(AI.GetUnitCore().transform.position, closetPointToTarget);


        //float dist = Utility.PlaneDistance(AI.GetUnitCore().transform.position, dt.transform.position);
        List<SkillRuntime> skills = AI.GetUnitCore().GetSkillSystem().GetAvailableAttackSkillsByUsage((int)AttackSkillUsage.SkillEmergency, true);
        SkillRuntime smallestAvailableTimeSkill = null;
        float smallestAvailableTime = float.MaxValue; // Start with a large value

        foreach (SkillRuntime skill in skills)
        {
            float rangeMin = skill.GetSkillData().m_CommonWeaponData.m_RangeMin;
            float rangeMax = AI.GetUnitCore().GetBasicSystem().GetWeaponRange(skill.GetSkillData().m_CommonWeaponData);

            if (closetDist >= rangeMin && closetDist <= rangeMax)
            {
                float availableTime = skill.AvailableTime();
                if (availableTime < smallestAvailableTime)
                {
                    smallestAvailableTime = availableTime;
                    smallestAvailableTimeSkill = skill;
                }
            }
        }
        return smallestAvailableTimeSkill;
    }

    public static SkillRuntime DetermineSkillToUseFallback(PawnAISystem AI, int skillUsageMask, out UnitCore skillTarget, out DamageTarget dt)
    {
        skillTarget = null;
        dt = null;
        //先判断BUFF 类技能
        if ((skillUsageMask & (int)AttackSkillUsage.SkillBuff) != 0)
        {
            SkillRuntime skillBuff = DetermineBuff(AI, out skillTarget, out dt);
            if (skillBuff != null)
            {
                return skillBuff;
            }
            
        }
        skillTarget = AI.GetCurTarget();
        dt = AI.GetCurDamageTarget();
        if (skillTarget == null)
        {
            return null;
        }
        //判断防御攻击类技能
        if ((skillUsageMask & (int)AttackSkillUsage.SkillDefend) != 0)
        {
            SkillRuntime skillBuff = DetermineDefend(AI);
            if (skillBuff != null)
            {
                return skillBuff;
            }
        }
        //判断主动攻击类技能
        if ((skillUsageMask & (int)AttackSkillUsage.SkillEngage) != 0)
        {
            SkillRuntime skillBuff = DetermineEngage(AI);
            if (skillBuff != null)
            {
                return skillBuff;
            }
        }
        //判断运动中攻击类技能
        if ((skillUsageMask & (int)AttackSkillUsage.SkillMovement) != 0)
        {
            SkillRuntime skillBuff = DetermineMovement(AI);
            if (skillBuff != null)
            {
                return skillBuff;
            }
        }
        //判断紧急攻击类技能
        if ((skillUsageMask & (int)AttackSkillUsage.SkillEmergency) != 0)
        {
            SkillRuntime skillBuff = DetermineEmergency(AI);
            if (skillBuff != null)
            {
                return skillBuff;
            }
        }
        return null;
    }
}