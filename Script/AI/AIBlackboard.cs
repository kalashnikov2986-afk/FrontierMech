using System;
using System.Collections.Generic;
using UnityEngine;
public class TargetInfo
{
    public UnitCore m_Target { get; private set; }
    public Vector3 m_LastKnownPosition { get; set; }
    public float m_LastDetectedTime { get; set; }

    public TargetInfo(UnitCore target, Vector3 lastKnownPosition, float lastDetectedTime)
    {
        m_Target = target;
        m_LastKnownPosition = lastKnownPosition;
        m_LastDetectedTime = lastDetectedTime;
    }
}
public class TeamAIBlackboard
{
    public AITeam m_AITeam;
    public float m_LastBeHitTime;
    public float m_LastAttackTime;

    public List<TargetInfo> m_DetectedTargets { get; private set; }
    public TeamAIBlackboard(AITeam team)
    {
        m_AITeam = team;
        m_DetectedTargets = new List<TargetInfo>();
    }
    public List<TargetInfo> GetTargets()
    {
        return m_DetectedTargets;
    }
    public TargetInfo GetTarget(UnitCore target, out int index)
    {
        for (int i = 0; i < m_DetectedTargets.Count; i++)
        {
            if (m_DetectedTargets[i].m_Target == target)
            {
                index = i;
                return m_DetectedTargets[i];
            }
                
        }
        index = -1;
        return null;
    }
    public void AddDetectedTarget(UnitCore target, Vector3 position, float detectedTime, Vector3 spotterPos)
    {
        LevelCombatLevelManager.Instance.m_LevelCombatPhaseSwitcher.GetGamePlayPhase().ReportCombat();
        int index = 0;
        TargetInfo info = GetTarget(target, out index);
        int preCount = m_DetectedTargets.Count;
        if (info == null)
        {
            m_DetectedTargets.Add(new TargetInfo(target, position, detectedTime));
            if(preCount == 0 )
            {
                TeamMessage tm = new TeamMessage();
                tm.m_MessageType = TeamMessageEnum.FirstTargetDetected;
                tm.m_Target = target; // No specific target, just a firing area encounter
                tm.m_SpotterPos = spotterPos;
                tm.m_FireDirection = Utility.PlaneDirectionAtoB3D(spotterPos, position);
                tm.m_TargetPos = target.GetPosition();
                m_AITeam.PostTeamMessage(tm, true);
            }
        }
        else
        {
            info.m_LastKnownPosition = position;
            info.m_LastDetectedTime = detectedTime;
        }

    }

    public void RemoveDetectedTarget(UnitCore target)
    {
        int index = 0;
        TargetInfo info = GetTarget(target, out index);
        if (info != null)
        {
            m_DetectedTargets.RemoveAt(index);
        }
    }

    public void ClearDetectedTargets()
    {
        m_DetectedTargets.Clear();
    }

    public void ForgetOldTargets()
    {
        List<int> targetsToForget = new List<int>();

        float forgetTime = 10.0f;
        if(m_AITeam.GetTeamData())
            forgetTime = m_AITeam.GetTeamData().BlackboardTargetForgetTime;
        for (int i = 0; i < m_DetectedTargets.Count; i++)
        {
            if (m_DetectedTargets[i] == null || Time.time - m_DetectedTargets[i].m_LastDetectedTime > forgetTime || m_DetectedTargets[i].m_Target == null || !m_DetectedTargets[i].m_Target.GetBasicSystem().CanBeTarget())
            {
                targetsToForget.Add(i);
            }
        }
        int num = m_DetectedTargets.Count;
        for (int j = targetsToForget.Count - 1; j >= 0; j--)
        {
            m_DetectedTargets.RemoveAt(targetsToForget[j]);
        }
        if(num > 0 && m_DetectedTargets.Count == 0)
        {
            TeamMessage tm = new TeamMessage();
            tm.m_MessageType = TeamMessageEnum.NoTarget;
            m_AITeam.PostTeamMessage(tm);
        }
    }

    public void Update()
    {


    }
}
public class PawnAIBlackboard
{
    public PawnAISystem m_PawnAISys;
    public UnitCore m_CurTarget;
    public DamageTarget m_CurDamageTarget;
    public float m_ThreatScore;
    public float m_LastBeHitTime = float.NegativeInfinity;

    public UnitCore m_CurCommanderFocusTarget;
    public DamageTarget m_CurCommanderFocusDamageTarget;
    public float m_LastAttackTime = float.NegativeInfinity;

    public PawnAIBlackboard(PawnAISystem aiSys)
    {
        m_PawnAISys = aiSys;
    }

    public void SetCurTarget(UnitCore curTarget, float score)
    {
        //if(curTarget != null)
            //Debug.Log(curTarget.name);
        m_CurTarget = curTarget;
        if(curTarget != null) 
        {
            m_ThreatScore = score;
        }
        else
        {
            m_ThreatScore = 0;
        }
        
    }
    public void SetCurDamageTarget(DamageTarget curDamageTarget)
    {
        m_CurDamageTarget = curDamageTarget;
    }
    public float GetCurTargetThreat()
    {
        return m_ThreatScore;
    }
    public UnitCore GetCurTarget()
    {
        if(m_CurTarget != null)
        {
            if(!m_CurTarget.GetBasicSystem().CanBeTarget())
            {
                m_CurTarget = null;
            }
        }
        return m_CurTarget;
    }
    public DamageTarget GetCurDamageTarget()
    {
        if (m_CurDamageTarget != null)
        {
            if (m_CurDamageTarget.GetUnitCore() == null || m_CurDamageTarget.GetUnitCore().GetBasicSystem().IsDead())
            {
                m_CurDamageTarget = null;
            }
        }
        return m_CurDamageTarget;
    }

    public void Update()
    {

    }
    public bool GetLastFireTimeLess(float DTime)
    {
        return m_LastBeHitTime + DTime > Time.time;
    }

    public void OnInitialize()
    {
        m_CurTarget = null;
        m_ThreatScore = 0;
        m_LastBeHitTime = float.NegativeInfinity;
    }

    public void OnUninitialize()
    {
        m_CurTarget = null;
        m_ThreatScore = 0;
        m_LastBeHitTime = float.NegativeInfinity;
    }

    public void SetCommanderFocusTarget(UnitCore unitCore)
    {
        m_CurCommanderFocusTarget = unitCore;
    }

    public void SetCommanderFocusDamageTarget(DamageTarget dt)
    {
        m_CurCommanderFocusDamageTarget = dt;
    }

    public UnitCore GetCommanderFocusTarget()
    {
        return m_CurCommanderFocusTarget;
    }

    public DamageTarget GetCommanderFocusDamageTarget()
    {
        return m_CurCommanderFocusDamageTarget;
    }
}
