using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.UI.Image;
public class AIBehaviorEngageUseSkill : AIBehaviorBase
{
    public enum SkillPhase
    {
        SelectSkill,
        PreSkill,
        MainSkill,
        PostSkill,
        Finish
    }
    private SkillRuntime m_MainSkill;
    private SkillRuntime m_PostSkill;
    private UnitCore m_SkillTarget;
    private DamageTarget m_DamageTarget;
    private SkillPhase m_Phase;
    private SkillRuntime m_AssignedSkill;
    private float m_MaxStateTime = 1.5f;
    private float m_ConsiderChangeSkillTime = 0.5f;
    private float m_CurConsiderChangeSkillTime = 0;
    private float m_PreSkillTimer = 0;

    public AIBehaviorEngageUseSkill(PawnAISystem ai, AIRoleBase roleState) : base(ai, roleState) 
    {
        m_MoveSys = ai.GetUnitCore().GetAIMovementSystem();
    }
    public override BehaviorType GetBehaviorType()
    {
        return BehaviorType.EngageUseSkill;
    }
    public override void Start(AIRoleBase roleState)
    {
        //Debug.Log("Start");
        base.Start(roleState);
        m_MainSkill = null;
        m_PostSkill = null;
        m_SkillTarget = null;
        m_Phase = SkillPhase.SelectSkill;
    }
    public override bool Execute()
    {
        base.Execute();
        if (m_CurStateTimer > m_MaxStateTime && 
            m_Phase == SkillPhase.SelectSkill 
            || (m_Phase == SkillPhase.MainSkill && (m_MainSkill == null || !m_MainSkill.IsExecuting()))
            || (m_Phase == SkillPhase.PostSkill && (m_PostSkill == null || !m_PostSkill.IsExecuting())))
        {
            //Debug.Log("m_CurStateTimer > m_MaxStateTime" + m_CurStateTimer + " / " + m_MaxStateTime);
            return true;
        }
        if(m_Phase == SkillPhase.SelectSkill)
        {
            UpdateSelectSkill();
        }
        else if(m_Phase == SkillPhase.PreSkill)
        {
            UpdatePreSkill();
        }
        else if (m_Phase == SkillPhase.MainSkill)
        {
            UpdateMainSkill();
        }
        else if (m_Phase == SkillPhase.PostSkill)
        {
            UpdatePostSkill();
        }
        else if (m_Phase == SkillPhase.Finish)
        {
            //Debug.Log("Finish");
            return true;
        }
        return false;
    }
    //等待更新主技能选择
    private void UpdateSelectSkill()
    {
        //Debug.Log("UpdateSelectSkill");
        UnitCore curTarget = m_AI.GetCurTarget();
        //没有目标退出
        if(CheckExit(curTarget))
            return;
        //等待有可用的技能
        if (!m_AI.CanUseSkill())
            return;
        if (m_AssignedSkill != null)
        {
            m_MainSkill = m_AssignedSkill;
        }
        else
        {
            int skillBitMask = (int)AttackSkillUsage.SkillEngage | (int)AttackSkillUsage.SkillEmergency;

            m_MainSkill = SkillDecision.DetermineSkillToUse(m_AI, skillBitMask, out m_SkillTarget, out m_DamageTarget);
            m_CurConsiderChangeSkillTime = 0;
        }
        if (m_MainSkill != null)
        {
            GoToPreSkill();
        }
        //else
        //{
        //    Exit();
        //}
    }
    //技能前的准备阶段
    private void GoToPreSkill()
    {
        //Debug.Log("GoToPreSkill");
        m_PreSkillTimer = 0;
        //没有目标退出
        if (CheckExit(m_SkillTarget))
            return;

        
        m_Phase = SkillPhase.PreSkill;
       
        if (m_MainSkill != null)
        {
            m_AI.GuardObtainToken();
        }
    }
    private void UpdatePreSkill()
    {
        //Debug.Log("UpdatePreSkill");
        //技能准备中(预警)
        m_PreSkillTimer -= Time.deltaTime;

        //没有目标退出
        if (CheckExit(m_SkillTarget) || m_MainSkill == null)
        {
            m_Phase = SkillPhase.Finish;
            return;
        }
        Collider collider = m_DamageTarget.GetCollider();
        Vector3 closetPointToTarget = collider.ClosestPoint(m_AI.GetUnitCore().transform.position);
        //float distToTarget = Utility.PlaneDistance(m_AI.GetUnitCore().transform.position, m_DamageTarget.transform.position);
        float closetDistToTarget = Utility.PlaneDistance(m_AI.GetUnitCore().transform.position, closetPointToTarget);
        float rangeMax = m_AI.GetUnitCore().GetBasicSystem().GetWeaponRange(m_MainSkill.GetSkillData().m_CommonWeaponData);
       
        //如果在技能范围内 进入主技能释放阶段
        if (closetDistToTarget >= m_MainSkill.GetSkillData().m_CommonWeaponData.m_RangeMin && closetDistToTarget <= rangeMax)
        {
            bool bReadyToUseSkill = true;
            if (m_MainSkill.GetSkillData().m_bStartOnlyFacingTarget)
            {
                m_MoveSys.Stop();
                Vector3 currentForward = new Vector3(m_AI.GetUnitCore().transform.forward.x, 0f, m_AI.GetUnitCore().transform.forward.z);
                Vector3 targetDirection = Utility.PlaneDirectionAtoB3D(m_AI.GetUnitCore().transform.position, m_DamageTarget.transform.position);
                if (targetDirection != Vector3.zero)
                {
                    float angleDelta = Vector3.SignedAngle(currentForward, targetDirection, Vector3.up);
                    //m_MoveSys.SetDesiredRotation(angleDelta);
                    //Debug.Log("From engage:" + angleDelta);
                }
                m_MoveSys.SetLookAt(m_DamageTarget.transform.position);
                Transform attackNode = m_AI.GetUnitCore().transform;
                if (m_MainSkill.GetWeaponMuzzle() && m_AI.GetUnitCore().GetAttachment().m_BodyRotateYawNode)
                    attackNode = m_MainSkill.GetWeaponMuzzle();
                bReadyToUseSkill = Utility.IsFacingTarget(attackNode, m_DamageTarget, m_AI.GetAIData().m_AllowAttackAngle);
            }
            if (bReadyToUseSkill && m_PreSkillTimer <= 0)
            {
                m_MoveSys.Stop();
                GoToMainSkill();
            }
        }
        else
        {
            Vector3 dirTargetToAttacker = Utility.PlaneDirectionAtoB3D(m_DamageTarget.transform.position, m_AI.GetUnitCore().transform.position);
            Vector3 skillPt = closetPointToTarget;
            if (closetDistToTarget > rangeMax)
            {
                skillPt = closetPointToTarget;
            }
            else if(closetDistToTarget < m_MainSkill.GetSkillData().m_CommonWeaponData.m_RangeMin)
            {
                skillPt = closetPointToTarget + dirTargetToAttacker * (rangeMax + m_AI.GetUnitCore().GetUnitData().m_StopDistance);
            }
            //Vector3 skillPt = m_SkillTarget.GetBeAttackPos() + dirTargetToAttacker * attackRange;
            skillPt = Utility.GetGroundPosCompound(skillPt, skillPt);
            m_MoveSys.PlanMove(skillPt, null);
            m_CurConsiderChangeSkillTime += Time.deltaTime;
            if(m_CurConsiderChangeSkillTime > m_ConsiderChangeSkillTime)
            {
                m_CurConsiderChangeSkillTime = 0;
                UpdateSelectSkill();
            }
            TryMovementSkill();
            //考虑使用瞬移技能
        }
    }

    private void GoToMainSkill()
    {
        //Debug.Log("GoToMainSkill");
        //没有目标退出
        if (CheckExit(m_SkillTarget))
            return;
        m_Phase = SkillPhase.MainSkill;
        m_AI.AIUseSkill(m_MainSkill, () =>
        {
            m_AI.ReturnToken();
            if (m_AI == null || m_AI.GetUnitCore() == null || !m_AI.GetUnitCore().GetBasicSystem().CanAttack())
                return;
            float r = Random.value;
            float dist = float.PositiveInfinity;
            if (m_SkillTarget != null)
            {
                dist = Utility.PlaneDistance(m_AI.GetUnitCore().transform.position, m_SkillTarget.transform.position);
            }
            float evadeDist = m_AI.GetAIData().m_EvadeDistance;
            float t = Mathf.Clamp01(1f - dist / evadeDist);   // 0~1，越近越大
            bool usePostSkill = m_MainSkill.GetSkillData().m_bAllowEvade && r < t;
            if (m_AI.GetUnitCore().GetUnitData().m_MovementType == UnitMovementType.Fly)
            {
                m_MoveSys.ResetFlyHeight();

            }
            if (dist < m_AI.GetAIData().m_EvadeDistance && usePostSkill)
            {
                GotoPostSkill();
            }
            else
            {
                m_Phase = SkillPhase.Finish;
            }
        }, m_SkillTarget, m_DamageTarget);
    }
    private void UpdateMainSkill() 
    {
        //Debug.Log("UpdateMainSkill"); 
    }
    private void GotoPostSkill()
    {
        //Debug.Log("GotoPostSkill");
        m_CurStateTimer = 0;
        m_Phase = SkillPhase.PostSkill;
        m_PostSkill = m_AI.GetUnitCore().GetSkillSystem().SelectPostSkill();
        if (m_PostSkill != null)
        {
            m_AI.AIUseSkill(m_PostSkill, () =>
            {
                m_Phase = SkillPhase.Finish;
            }, m_AI.GetUnitCore(), m_AI.GetUnitCore().GetCombatSystem().GetDefaultDamageTarget());
        }
        else
        {
            m_Phase = SkillPhase.Finish;
        }
    }
    private void UpdatePostSkill() { }
    private void Reset()
    {
        //Debug.Log("Reset ");
        m_MainSkill = null;
        m_PostSkill = null;
        m_SkillTarget = null;
        m_Phase = SkillPhase.Finish;
    }
    public void SetSkill(SkillRuntime skill)
    {
        m_AssignedSkill = skill;
    }
    private bool CheckExit(UnitCore curTarget)
    {
        if (curTarget == null || !curTarget.GetBasicSystem().CanBeTarget())
        {
            Reset();
            return true;
        }
        return false;
    }
    private void Exit()
    {
        Reset();
        m_Phase = SkillPhase.Finish;
    }
}
/*
SkillBase skillTeleport = m_AI.GetSkillSystem().GetSkillBuff(BuffType.Teleport, true);
if (skillTeleport != null)
{
Debug.Log("FakeExecuting");
skillTeleport.FakeExecuting(null, null);
BuffSystem buffSystem = m_SkillTarget.GetSubSystem<BuffSystem>();
if (buffSystem != null)
{
    BuffTeleport teleport = new BuffTeleport(m_AI.GetUnitCore(), null, skillTeleport.GetSkillData().m_BuffData, skillPt, 200.0f);
    buffSystem.AddBuff(teleport);
    m_PreSkill = null;
}
}
*/

