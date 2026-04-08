using System;
using UnityEngine;
public abstract class AIBehaviorBase
{
    public enum BehaviorType
    {
        CloseToTarget,
        DefendUseSkill,
        EngageUseSkill,
        Idle,
        EngageReposition,
        DefendReposition,
        MoveTo,
        TurretIdle,
        Wander,
    }
    protected PawnAISystem m_AI;
    protected AIRoleBase m_RoleState;
    protected float m_CurStateTimer;
    protected SkillRuntime m_CurUseSkill = null;
    protected AIMovementSystem m_MoveSys;
    protected SkillSystem m_SkillSystem;
    public DebugSystem m_DbgSys;
    public AIBehaviorBase(PawnAISystem ai, AIRoleBase roleState)
    {
        m_AI = ai;
        m_MoveSys = ai.GetUnitCore().GetAIMovementSystem();
        
        m_RoleState = roleState;
    }

    public abstract BehaviorType GetBehaviorType();

    public virtual void Start(AIRoleBase roleState)
    {
        //Debug.Log($"{m_AI.GetUnitCore().name} Start {this.GetType().Name}");
        m_DbgSys = m_AI.GetUnitCore().GetDebugSystem();
        m_SkillSystem = m_AI.GetUnitCore().GetSkillSystem();

        //Debug.Log($"AIBeh [{ m_SkillSystem.GetUnitCore().name }] Start:<color=#f39c12>" + this.GetType().Name + "</color>");
        m_RoleState = roleState;
        m_CurStateTimer = 0;
    }
    public virtual bool Execute()
    {
        PrintDebug();
        m_CurStateTimer += Time.deltaTime;
        
        return true;
    }
    public virtual void End() 
    {
        //Debug.Log("AIBeh End:<color=#b9770e>" + this.GetType().Name + ":" + m_CurStateTimer.ToString("F2") + "</color>");
    }
    protected void PrintDebug()
    {
        if (m_DbgSys != null && GameConstants.Instance.m_UnitDebugUI)
        {
            if (m_RoleState != null)
            {
                m_DbgSys.AddText("Rs:<color=#cd6155>" + m_RoleState.ToString() + "</color>  /   Bh:<color=#922b21>" + ToString() + "</color>\n");
            }
            else
            {
                m_DbgSys.AddText("Rs:null   /   Bh:" + ToString() + "\n");
            }
        }
    }
    //Common behave
    public virtual void OnRoleEvt(CustomEventData eventData)
    {

    }
    //尝试使用移动中可使用的技能
    protected bool TryMovementSkill()
    {
        if (m_AI.CanUseSkill())
        {
            int skillBitMask = (int)AttackSkillUsage.SkillBuff | (int)AttackSkillUsage.SkillMovement;

            SkillRuntime skill = SkillDecision.DetermineSkillToUse(m_AI, skillBitMask, out UnitCore skillTarget, out DamageTarget dt);
            if (skill != null)
            {
                bool bReadyToUseSkill = true;
                if (skill.GetSkillData().m_bStartOnlyFacingTarget)
                {
                    //m_MoveSys.Stop();
                    Vector3 currentForward = new Vector3(m_AI.GetUnitCore().transform.forward.x, 0f, m_AI.GetUnitCore().transform.forward.z);
                    Vector3 targetDirection = Utility.PlaneDirectionAtoB3D(m_AI.GetUnitCore().transform.position, dt.transform.position);
                    if (targetDirection != Vector3.zero)
                    {
                        float angleDelta = Vector3.SignedAngle(currentForward, targetDirection, Vector3.up);
                        //m_MoveSys.SetDesiredRotation(angleDelta);
                        //Debug.Log("From TryMovementSkill:" + angleDelta);
                    }
                    
                    m_MoveSys.SetLookAt(dt.transform.position);
                    Transform attackNode = m_AI.GetUnitCore().transform;
                    if (skill.GetWeaponMuzzle() && m_AI.GetUnitCore().GetAttachment().m_BodyRotateYawNode)
                        attackNode = skill.GetWeaponMuzzle();
                    bReadyToUseSkill = Utility.IsFacingTarget(attackNode, dt, m_AI.GetAIData().m_AllowAttackAngle);
                }
                if (bReadyToUseSkill)
                {
                    bool success = m_AI.AIUseSkill(skill, () =>
                    {
                        m_CurUseSkill = null;
                    }, skillTarget, dt);
                    if (success)
                    {
                        m_CurUseSkill = skill;
                    }
                }
                return true;
            }
        }
        return false;
    }
    //尝试使用敌人距离很近时的紧急技能
    protected bool TryEmergencySkill()
    {
        if (m_AI.CanUseSkill())
        {
            int skillBitMask = (int)AttackSkillUsage.SkillEmergency;

            SkillRuntime skill = SkillDecision.DetermineSkillToUse(m_AI, skillBitMask, out UnitCore skillTarget, out DamageTarget dt);
            if (skill != null)
            {
                bool bReadyToUseSkill = true;
                if (skill.GetSkillData().m_bStartOnlyFacingTarget)
                {
                    m_MoveSys.Stop();
                    Vector3 currentForward = new Vector3(m_AI.GetUnitCore().transform.forward.x, 0f, m_AI.GetUnitCore().transform.forward.z);
                    Vector3 targetDirection = Utility.PlaneDirectionAtoB3D(m_AI.GetUnitCore().transform.position, dt.transform.position);
                    if (targetDirection != Vector3.zero)
                    {
                        float angleDelta = Vector3.SignedAngle(currentForward, targetDirection, Vector3.up);
                    }

                    m_MoveSys.SetLookAt(dt.transform.position);
                    Transform attackNode = m_AI.GetUnitCore().transform;
                    bReadyToUseSkill = Utility.IsFacingTarget(attackNode, dt, m_AI.GetAIData().m_AllowAttackAngle);
                }
                if (bReadyToUseSkill)
                {
                    bool success = m_AI.AIUseSkill(skill, () =>
                    {
                        m_CurUseSkill = null;
                    }, skillTarget, dt);
                    if(success)
                    {
                        m_CurUseSkill = skill;
                    }
                }
                return true;
            }
        }
        return false;
    }

    public virtual bool CanExit()
    {
        SkillRuntime skill = m_AI.GetUnitCore().GetSkillSystem().GetCurSkill();
        if (skill != null && skill.IsExecuting())
        {
            return false;
        }
        return true;
    }
}