using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TyranopodeAIScript : IPawnAIScript
{
    protected enum Phase
    {
        Phase_1,
        Phase_2,
        Phase_3,
    }
    public float m_GoToPhase2HP = 0.66f;
    public float m_GoToPhase3HP = 0.33f;
    private PawnAISystem m_AI;
    private BuffSystem m_BuffSys;

    private Phase m_CurPhase = Phase.Phase_1; 
    
    private TyranopodeAttachment m_Attachment;

    SkillRuntime m_TyranopodeMissilePlasma;
    SkillRuntime m_TyranopodeStaightPlasma;
    SkillRuntime m_TyranopodeTrapExplosion;

    SkillRuntime m_TyranopodeAirMultipleRaycastBullet;
    SkillRuntime m_TyranopodeSkyFireball;

    SkillRuntime m_TyranopodeDelayLaserBeam;
    SkillRuntime m_TyranopodeGroundFlame;


    private bool m_bInit = false;
    public TyranopodeAIScript()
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


        m_TyranopodeMissilePlasma = m_AI.GetUnitCore().GetSkillSystem().GetSkill("TyranopodeMissilePlasma");
        m_TyranopodeMissilePlasma.EnableSkill(false);
        m_TyranopodeStaightPlasma = m_AI.GetUnitCore().GetSkillSystem().GetSkill("TyranopodeStaightPlasma");
        m_TyranopodeStaightPlasma.EnableSkill(false);
        m_TyranopodeTrapExplosion = m_AI.GetUnitCore().GetSkillSystem().GetSkill("TyranopodeTrapExplosion");
        m_TyranopodeTrapExplosion.EnableSkill(false);

        m_TyranopodeAirMultipleRaycastBullet = m_AI.GetUnitCore().GetSkillSystem().GetSkill("TyranopodeAirMultipleRaycastBullet");
        m_TyranopodeAirMultipleRaycastBullet.EnableSkill(false);
        m_TyranopodeSkyFireball = m_AI.GetUnitCore().GetSkillSystem().GetSkill("TyranopodeSkyFireball");
        m_TyranopodeSkyFireball.EnableSkill(false);

        m_TyranopodeDelayLaserBeam = m_AI.GetUnitCore().GetSkillSystem().GetSkill("TyranopodeDelayLaserBeam");
        m_TyranopodeDelayLaserBeam.EnableSkill(false);
        m_TyranopodeGroundFlame = m_AI.GetUnitCore().GetSkillSystem().GetSkill("TyranopodeGroundFlame");
        m_TyranopodeGroundFlame.EnableSkill(false);
       
        GoToPhase1();
    }

    public void InitScript(PawnAISystem pawnAI)
    {
        m_AI = pawnAI;
        m_Attachment = m_AI.GetUnitCore().GetComponent<TyranopodeAttachment>();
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
        if (m_CurPhase == Phase.Phase_1)
        {
            UpdatePhase1();
            if (hpRate < m_GoToPhase2HP && m_AI.GetUnitCore().GetSkillSystem().SkillSystemCanUseAnySkill())
            {
                GoToPhase2();
            }
        }
        else if (m_CurPhase == Phase.Phase_2)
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
        m_CurPhase = Phase.Phase_1;
        m_TyranopodeMissilePlasma.EnableSkill(true);
        m_TyranopodeStaightPlasma.EnableSkill(true);
        m_TyranopodeTrapExplosion.EnableSkill(true);
    }
    private void UpdatePhase1()
    {

    }
    private void GoToPhase2()
    {
        m_CurPhase = Phase.Phase_2;
        m_TyranopodeTrapExplosion.EnableSkill(true);
        m_TyranopodeAirMultipleRaycastBullet.EnableSkill(true);
        m_TyranopodeSkyFireball.EnableSkill(true);
    }
  
    private void UpdatePhase2()
    {

    }
    private void GoToPhase3()
    {
        m_CurPhase = Phase.Phase_3;
        m_TyranopodeTrapExplosion.EnableSkill(true);
        m_TyranopodeDelayLaserBeam.EnableSkill(true);
        m_TyranopodeGroundFlame.EnableSkill(true);
    }

    private void UpdatePhase3()
    {

    }
}
