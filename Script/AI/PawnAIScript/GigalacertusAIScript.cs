using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public class GigalacertusAIScript : IPawnAIScript
{
    protected enum GigaPhase
    {
        Phase_1,
        Phase_2,
        Phase_3,
    }
    public float m_GoToPhase2HP = 0.66f;
    public float m_GoToPhase3HP = 0.33f;
    private PawnAISystem m_AI;
    private BuffSystem m_BuffSys;

    private float m_CurShieldTimer = 0;
    private float m_ShieldTimerMax = 25.0f;

    private GigaPhase m_CurPhase = GigaPhase.Phase_1; 
    private AITeam m_GuardianTeam;

    private GigalacertusAttachment m_Attachment;

    SkillRuntime m_GigalacertusStraightBullet;
    SkillRuntime m_GigalacertusTimerExplosion;
    SkillRuntime m_GigalacertusSheildBuff_Infinity;
    SkillRuntime m_GigalacertusPhase3Roar;

    SkillRuntime m_GigalacertusAirMultipleStraightBullet;
    SkillRuntime m_GigalacertusStampGroundBeam;

    private bool m_bInit = false;
    public GigalacertusAIScript()
    {

    }

    public SkillRuntime DetermineSkillToUse(PawnAISystem ai, int skillTypeMask, out UnitCore skillTarget, out DamageTarget dt)
    {
        if (!m_bInit)
        {
            m_bInit = true;
            DelayInit();
        }
        SkillRuntime skill = SkillDecision.DetermineSkillToUseFallback(ai, skillTypeMask, out skillTarget, out dt);
        if (skill != null)
        {
            return skill;
        }
        return null;
    }

    protected void DelayInit()
    {
        m_BuffSys = m_AI.GetUnitCore().GetBuffSystem();
        m_GigalacertusStraightBullet = m_AI.GetUnitCore().GetSkillSystem().GetSkill("GigalacertusStraightBullet");
        m_GigalacertusStraightBullet.EnableSkill(false);
        
        m_GigalacertusTimerExplosion = m_AI.GetUnitCore().GetSkillSystem().GetSkill("GigalacertusTimerExplosion");
        m_GigalacertusTimerExplosion.EnableSkill(false);

        m_GigalacertusSheildBuff_Infinity = m_AI.GetUnitCore().GetSkillSystem().GetSkill("GigalacertusSheildBuff_Infinity");

        m_GigalacertusPhase3Roar = m_AI.GetUnitCore().GetSkillSystem().GetSkill("GigalacertusPhase3Roar");

        m_GigalacertusAirMultipleStraightBullet = m_AI.GetUnitCore().GetSkillSystem().GetSkill("GigalacertusAirMultipleStraightBullet");
        m_GigalacertusAirMultipleStraightBullet.EnableSkill(false);

        m_GigalacertusStampGroundBeam = m_AI.GetUnitCore().GetSkillSystem().GetSkill("GigalacertusStampGroundBeam");
        m_GigalacertusStampGroundBeam.EnableSkill(false);
        GoToPhase1();
    }

    public void InitScript(PawnAISystem pawnAI)
    {
        m_AI = pawnAI;
        m_Attachment = m_AI.GetUnitCore().GetComponent<GigalacertusAttachment>();
    }

    public void OnSkillEnd(SkillRuntime skill, UnitCore target)
    {
    }

    public void OnSkillStart(SkillRuntime skill, UnitCore target)
    {
    }

    public void UpdateAIScript(PawnAISystem pawnAISystem)
    {
    }

    public void UpdateScript(PawnAISystem pawnAISystem)
    {
        float hpRate = m_AI.GetUnitCore().GetBasicSystem().GetDynamicData().m_CurHealth.Rate;
        if (m_CurPhase == GigaPhase.Phase_1)
        {
            UpdatePhase1();
            if (hpRate < m_GoToPhase2HP && m_AI.GetUnitCore().GetSkillSystem().SkillSystemCanUseAnySkill())
            {
                GoToPhase2();
            }
        }
        else if (m_CurPhase == GigaPhase.Phase_2)
        {
            UpdatePhase2();
            if (hpRate < m_GoToPhase3HP && m_AI.GetUnitCore().GetSkillSystem().SkillSystemCanUseAnySkill())
            {
                GoToPhase3();
            }
        }
        else
        {
            UpdatePhase3();
        }
    }
    private void GoToPhase1()
    {
        m_CurPhase = GigaPhase.Phase_1;
        m_GigalacertusStraightBullet.EnableSkill(true);
        m_GigalacertusTimerExplosion.EnableSkill(true);
    }
    private void UpdatePhase1()
    {

    }
    private void GoToPhase2()
    {
        m_CurPhase = GigaPhase.Phase_2;
        TryShield();
    }
    private void TryShield()
    {
        if(m_AI.GetUnitCore().GetSkillSystem().GetCurSkill() != m_GigalacertusSheildBuff_Infinity)
        {
            m_CurShieldTimer -= Time.deltaTime;
            if (m_CurShieldTimer < 0)
            {
                if (m_AI.GetUnitCore().GetSkillSystem().SkillSystemCanUseAnySkill())
                {
                    m_CurShieldTimer = m_ShieldTimerMax;
                    //m_AI.GetUnitCore().Invincible(true, m_AI.GetUnitCore());
                    m_AI.GetUnitCore().GetSkillSystem().UseSkill(m_GigalacertusSheildBuff_Infinity, () =>
                    {
                        //m_AI.GetUnitCore().Invincible(false, m_AI.GetUnitCore());
                        m_CurShieldTimer = m_ShieldTimerMax;
                    }, m_AI.GetUnitCore(), m_AI.GetUnitCore().GetCombatSystem().GetDefaultDamageTarget());
                    SpawnGuardians();
                }
            }
        }
    }

    private void UpdatePhase2()
    {
        if (m_GuardianTeam != null && m_GuardianTeam.IsAllDead())
        {
            m_GuardianTeam = null;
            if(m_AI.GetUnitCore().GetSkillSystem().GetCurSkill() == m_GigalacertusSheildBuff_Infinity)
            {
                m_AI.GetUnitCore().GetSkillSystem().StopCurSkill(true);
                m_BuffSys.RemoveBuffOfType(GameConstants.BuffType.BindShield);
            }
        }
        TryShield();
    }
    private void GoToPhase3()
    {
        m_CurPhase = GigaPhase.Phase_3;
        m_GigalacertusStraightBullet.EnableSkill(false);
        m_GigalacertusTimerExplosion.EnableSkill(false);

        m_GigalacertusAirMultipleStraightBullet.EnableSkill(true);
        m_GigalacertusStampGroundBeam.EnableSkill(true);
        //m_AI.GetUnitCore().Invincible(true, m_AI.GetUnitCore());
        m_AI.GetUnitCore().GetSkillSystem().UseSkill(m_GigalacertusPhase3Roar, () =>
        {
            //m_AI.GetUnitCore().Invincible(false, m_AI.GetUnitCore());
        }, m_AI.GetUnitCore(), m_AI.GetUnitCore().GetCombatSystem().GetDefaultDamageTarget());
    }

    private void UpdatePhase3()
    {

    }
    private void SpawnGuardians()
    {
        //m_Attachment.m_Phase2_SpawnInfo.m_SpawnCenterPt = m_AI.GetUnitCore().transform;
        ITeamLongTermTaskParam iTask = TeamLongTermTaskBase.CreateTeamLongTermTaskWithParams(m_Attachment.m_Phase2_SpawnTask);
        AITeam team = LevelTeamManager.Instance.SpawnTeamInst(m_Attachment.m_Phase2_TeamData, m_AI.GetUnitCore().transform.position.normalized, m_AI.GetUnitCore().transform.forward, null, (AITeam team) =>
        {
            team.RequestAssignTeamTask(iTask);
        });
        m_GuardianTeam = team;
    }
}
