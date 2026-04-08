using System.Collections.Generic;
using UnityEngine;
public class AIBehaviorDefendUseSkill : AIBehaviorBase
{
    public enum SkillPhase
    {
        StayCover,
        OutCover,
        PreSkill,
        MainSkill,
        InCover,
        Finish
    }
    private SkillRuntime m_MainSkill;
    private SkillPhase m_Phase;
    private Vector3 m_OutDest;
    private UnitCore m_SkillTarget;
    private DamageTarget m_DamageTarget = null;

    public bool m_SkillUsed = false;
    public SkillRuntime m_CurSkill = null;
    public Vector3 m_DefendDir;
    public Vector3 m_DefendCenter;
    public float m_DefendRadius;
    public float m_MaxStateTime = 0;
    private bool m_bForceRepos;
    private float m_PreSkillTimer = 0;
    //private const float m_CantSeeWaitTime = 5.0f;
    //private float m_CurCantSeeWaitTime = 0;
    public AIBehaviorDefendUseSkill(PawnAISystem ai, AIRoleBase roleState) : base(ai, roleState)
    {
        m_MoveSys = ai.GetUnitCore().GetAIMovementSystem();
    }
    public override BehaviorType GetBehaviorType()
    {
        return BehaviorType.DefendUseSkill;
    }
    public override void Start(AIRoleBase roleState)
    {
        base.Start(roleState);
        m_SkillTarget = null;
        m_MainSkill = null;
        m_Phase = SkillPhase.StayCover;
        m_MaxStateTime = Random.Range(m_AI.GetAIData().m_DefendUseSkillTimeMin, m_AI.GetAIData().m_DefendUseSkillTimeMax);
        m_bForceRepos = false;
        //m_CantSeeWaitTime = Random.Range(0.5f, 1.5f);
        //m_CurCantSeeWaitTime = 0;
    }
    public override bool Execute()
    {
        base.Execute();
        if (m_DbgSys != null && GameConstants.Instance.m_UnitDebugUI)
        {
            m_DbgSys.AddText("Rs:<color=#cd6155>" + m_Phase.ToString() + "</color>\n");
        }
        if (m_CurStateTimer > m_MaxStateTime)
        {
            return true;
        }
        //if (m_CurCantSeeWaitTime > m_CantSeeWaitTime)
        //{//
        //    return true;
        ///}
        if (m_Phase == SkillPhase.StayCover)
        {
            UpdateStayCover();
        }
        else if (m_Phase == SkillPhase.OutCover)
        {
            UpdateOutCover();
        }
        else if (m_Phase == SkillPhase.PreSkill)
        {
            UpdatePreSkill();
        }
        else if (m_Phase == SkillPhase.MainSkill)
        {
            UpdateMainSkill();
        }
        else if (m_Phase == SkillPhase.InCover)
        {
            UpdateInCover();
        }
        else if (m_Phase == SkillPhase.Finish)
        {
            return true;
        }
        return false;
    }

    //掩体等待状态
    private void UpdateStayCover()
    {
        UnitCore curTarget = m_AI.GetCurTarget();
        //没有目标等待
        if (CheckTarget(curTarget))
        {
            return;
        }
        bool bCanSee = LevelAIManager.Instance.IsTargetVisible(m_AI.GetUnitCore(), curTarget, 0, Vector3.forward, 0);
        //等待有可用的技能
        if (!m_AI.CanUseSkill() || (!bCanSee && !m_AI.GetUnitCore().GetBasicSystem().CanMove()))
        {
            return;
        }

        //没有技能可用，继续掩体等待
        int skillBitMask = (int)AttackSkillUsage.SkillDefend | (int)AttackSkillUsage.SkillBuff;
        
        m_MainSkill = SkillDecision.DetermineSkillToUse(m_AI, skillBitMask, out m_SkillTarget, out m_DamageTarget);
        if (m_MainSkill == null)
        {
            TryEmergencySkill();
            return;
        }
        //if (m_SkillTarget)
            //Debug.Log(m_SkillTarget.name);
        //出掩体，没有掩体或者炮塔直接进入预技能释放阶段
        CoverSpot coverSpot = m_AI.GetCurSpot();
        if (coverSpot != null && m_AI.GetUnitCore().GetBasicSystem().CanMove())
        {
            GoToOutCover();
        }
        else
        {
            GoToPreSkill();
        }
    }
    private void GoToOutCover()
    {
        CoverSpot coverSpot = m_AI.GetCurSpot();
        int count = coverSpot.GetAttackOptionCount();
        //没有技能目标退出
        if (CheckTarget(m_SkillTarget))
        {
            GoToInCover();
            return;
        }
        for (int i = 0; i < count; ++i)

        m_OutDest = m_AI.GetCurSpot().GetAttackPos(m_AI.GetCoverSpotOptionIndex());
        m_Phase = SkillPhase.OutCover;
        m_MoveSys.PlanMove(m_OutDest, (bool success) =>
        {
            GoToPreSkill();
        });
    }

    private void UpdateOutCover() { }
    private void GoToPreSkill()
    {
        m_Phase = SkillPhase.PreSkill;
        m_PreSkillTimer = 0;
        
        if (m_MainSkill != null)
        {
            m_AI.GuardObtainToken();
        }
    }

    private void UpdatePreSkill()
    {
        m_PreSkillTimer -= Time.deltaTime;

        //没有技能目标退出
        if (CheckTarget(m_SkillTarget))
        {
            GoToInCover();
            return;
        }
        Collider collider = m_DamageTarget.GetCollider();
        Vector3 closetPointToTarget = collider.ClosestPoint(m_AI.GetUnitCore().transform.position);
        //float distToTarget = Utility.PlaneDistance(m_AI.GetUnitCore().transform.position, m_DamageTarget.transform.position);
        float closetDistToTarget = Utility.PlaneDistance(m_AI.GetUnitCore().transform.position, closetPointToTarget);
        float rangeMax = m_AI.GetUnitCore().GetBasicSystem().GetWeaponRange(m_MainSkill.GetSkillData().m_CommonWeaponData);
        //bool bCanSee = LevelAIManager.Instance.IsTargetVisible(m_AI.GetUnitCore(), m_SkillTarget, 0, Vector3.forward, 0);
        //if(!bCanSee)
        //{
        //    m_bForceRepos = true;
        //    GoToInCover();
        //}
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
                }
                Debug.Log($"SetLookAt {m_MoveSys.GetUnitCore().name} {m_DamageTarget.transform.position}");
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
            TryEmergencySkill();
        }
    }
    private void GoToMainSkill()
    {
        //没有技能目标退出
        if (CheckTarget(m_SkillTarget))
        {
            GoToInCover();
            return;
        }
        m_Phase = SkillPhase.MainSkill;
        
        m_AI.AIUseSkill(m_MainSkill, () =>
        {
            m_AI.ReturnToken();
            if (m_AI == null || m_AI.GetUnitCore() == null || !m_AI.GetUnitCore().GetBasicSystem().CanAttack())
                return;

            GoToInCover();
        }, m_SkillTarget, m_DamageTarget);
    }
    private void UpdateMainSkill(){}
    //回掩体
    private void GoToInCover()
    {
        CoverSpot coverSpot = m_AI.GetCurSpot();

        //回掩体，没有掩体或者塔类型直接进入掩体阶段
        if (coverSpot != null && m_AI.GetUnitCore().GetBasicSystem().CanMove())
        {
            m_Phase = SkillPhase.InCover;
            Vector3 coverDest = m_AI.GetCurSpot().GetCoverPos();
            coverDest = Utility.GetGroundPosCompound(coverDest, coverDest);
            m_MoveSys.PlanMove(coverDest, (bool success) =>
            {
                m_Phase = SkillPhase.Finish;// SkillPhase.StayCover;
            });
        }
        else
        {
            m_Phase = SkillPhase.Finish;// SkillPhase.StayCover;
        }
    }
    private void UpdateInCover(){}

    private bool CheckTarget(UnitCore curTarget)
    {
        if (curTarget == null || !curTarget.GetBasicSystem().CanBeTarget())
        {
            return true;
        }
        return false;
    }

    public bool GetForceRepos()
    {
        return m_bForceRepos;
    }
}
