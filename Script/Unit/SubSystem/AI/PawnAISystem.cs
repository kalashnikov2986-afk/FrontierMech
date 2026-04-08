using System;
using System.Collections.Generic;
using UnityEditor.Localization.Plugins.XLIFF.V20;
using UnityEngine;

public class PawnAISystem : UnitSystemBase
{
    //==================================================
    // 数据字段（按职责分组）
    //==================================================

    // --- AI 基础数据 ---
    protected AIData m_AIData;

    // --- 团队 / 角色 / 任务 ---
    protected AITeam m_AITeam;
    protected AIRoleBase m_CurrentAIRole;
    protected Dictionary<PawnTaskType, AIRoleBase> m_RoleStates = new Dictionary<PawnTaskType, AIRoleBase>();
    protected IPawnTask m_CurrentPawnTask;
    protected IPawnTask m_NextPawnTask;
    protected int m_IndexInTeamData;

    // --- 脚本 / 传感器 / 黑板 ---
    protected IPawnAIScript m_CurrentPawnAIScript;
    protected PawnAIBlackboard m_Blackboard;
    protected PawnAISensor m_Sensor;

    // --- 掩体 / 网格 ---
    protected CoverSpot m_CurSpot;
    protected GridDataRuntime m_Grid;

    // --- 视线保持 ---
    protected Vector3 m_KeepLookAtPos;
    protected float m_KeepLookAtTime;

    // --- 技能节流 / 传送节流 ---
    protected float m_LastTimeFinshSkill;
    protected float m_NextRandomUseSkillInterval;
    protected float m_LastTimeTryTeleport;

    // --- 攻击令牌（Token） ---
    protected float m_TokenTimer = 0;
    protected bool m_HasAttackToken;
    protected bool m_bGuardToken = false;
    private int m_CoverSpotOptionIndex;
    private bool m_bRoared;


    //==================================================
    // 生命周期
    //==================================================
    protected override void OnInitialize()
    {
        m_TokenTimer = 0;
        m_CurrentPawnTask = null;
        m_NextPawnTask = null;
        m_CurrentAIRole = null;
        m_IndexInTeamData = 0;
        m_bRoared = false;
        m_Sensor.OnInitialize();
        m_Blackboard.OnInitialize();

        // 管理器注册
        if (LevelAIManager.Instance)
            LevelAIManager.Instance.RegisterAI(this);
        else
            Debug.LogWarning(GetUnitCore().name + " not fouund AIManager.");

        if (LevelActionQueueManager.Instance)
            LevelActionQueueManager.Instance.Register(this, GetUnitCore().GetBasicSystem().GetSide());
        else
            Debug.LogWarning(GetUnitCore().name + " not fouund ActionQueueManager.");

        // 随机技能间隔
        m_NextRandomUseSkillInterval = UnityEngine.Random.Range(m_AIData.m_SkillIntervalMin, m_AIData.m_SkillIntervalMax);
    }
    protected override void OnUninitialize()
    {
        Debug.Assert(m_AITeam == null);
        Debug.Assert(m_CurSpot == null);
        Debug.Assert(m_Grid == null);
        Debug.Assert(!m_HasAttackToken);
        Debug.Assert(!m_bGuardToken);

        m_CurrentPawnTask = null;
        m_NextPawnTask = null;
        m_IndexInTeamData = 0;
        m_CurrentAIRole = null;

        m_Sensor.OnUninitialize();
        m_Blackboard.OnUninitialize();
    }
    protected override void OnUnitSystemAwake()
    {
        base.OnUnitSystemAwake();

        // 1) 读取 AI 静态数据
        m_AIData = m_UnitCore.GetUnitData().m_AIData;

        // 2) 脚本实例化（可选）
        if (m_AIData.m_AIScript != null && m_AIData.m_AIScript != "")
        {
            string scriptClassName = m_AIData.m_AIScript;
            IPawnAIScript scriptInstance = CreateScriptInstance(scriptClassName);
            if (scriptInstance != null)
            {
                SetScript(scriptInstance, this);
            }
            else
            {
                Debug.LogError("Failed to create script instance for class name: " + scriptClassName);
            }
        }

        // 3) 事件订阅
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.DeadEvent, OnDead);
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.DownedEvent, OnDowned);
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.DamageEvent, OnDamage);
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.UseSkillEvent, OnUseSkill);
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.ActionAbilityEvent, OnActionAbility);
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.EnterVehicleEvent, OnEnterVehicle);

        // 4) 传感器 / 黑板
        m_Sensor = new PawnAISensor(this);
        m_Blackboard = new PawnAIBlackboard(this);
        m_Sensor.SetBlackboard(m_Blackboard);

        // 5) 角色状态机
        m_RoleStates[PawnTaskType.Defend] = new AIRoleDefend(this);
        m_RoleStates[PawnTaskType.Move] = new AIRoleMoveTo(this);
        m_RoleStates[PawnTaskType.Engage] = new AIRoleEngage(this);
        m_RoleStates[PawnTaskType.Idle] = new AIRoleIdle(this);
    }
    protected override void OnUnitSystemDestroy()
    {
        base.OnUnitSystemDestroy();
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.DeadEvent, OnDead);
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.DownedEvent, OnDowned);
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.DamageEvent, OnDamage);
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.UseSkillEvent, OnUseSkill);
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.ActionAbilityEvent, OnActionAbility);
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.EnterVehicleEvent, OnEnterVehicle);
    }


    //==================================================
    // 帧更新（频率：Per-Frame / 非每帧）
    //==================================================

    // --- 每帧更新 ---
    protected override void OnUnitSystemUpdate()
    {
        // 非玩法阶段直接退出
        if (LevelCombatLevelManager.Instance != null &&
            LevelCombatLevelManager.Instance.m_LevelCombatPhaseSwitcher.GetCurPhaseEnum() != CombatLevelPhase.Phase.GamePlayPhase)
        {
            return;
        }
        base.OnUnitSystemUpdate();

        // 使能门控：AI 思考/攻击/技能
        if (!GetUnitCore().GetActionAbilitySystem().IsAllowed((int)ActionAbilitySystem.AbilityAction.Think))
        {
            return;
        }

        UpdateLookAt();

        if (m_CurrentAIRole != null)
        {
            m_CurrentAIRole.Execute();
        }

        // 调试绘制
        if (GameConstants.Instance.m_UnitDebugUI)
        {
            if (m_AITeam != null && m_AITeam.GetCurTeamLongTermTask() != null)
            {
                GetUnitCore().GetDebugSystem().AddText("L:<color=#3498db>" + m_AITeam.GetCurTeamLongTermTask().GetTeamLongTermTaskType().ToString() + "</color>");
            }
            if (m_AITeam != null && m_AITeam.GetCurTeamShortTermTask() != null)
            {
                GetUnitCore().GetDebugSystem().AddText("S:<color=#1f618d>" + m_AITeam.GetCurTeamShortTermTask().GetTeamShortTermTaskType().ToString() + "</color>\n");
            }
            if (m_CurSpot != null)
            {
                GetUnitCore().GetDebugSystem().AddText(" Spot:<color=#16a085>" + m_CurSpot.name + "</color>\n");
            }
            if (m_Grid != null)
            {
                GetUnitCore().GetDebugSystem().AddText(" Grid:<color=#f1c40f>" + m_Grid.m_GridData.m_GridPosition + "</color>\n");
            }
        }

        // 脚本 Tick
        if (m_CurrentPawnAIScript != null)
        {
            m_CurrentPawnAIScript.UpdateScript(this);
        }
    }

    // --- 非每帧更新（调度/感知/选靶） ---
    public void UpdateAI()
    {
        if (!IsEnableSubSystem())
        {
            return;
        }
        if (LevelCombatLevelManager.Instance != null &&
            LevelCombatLevelManager.Instance.m_LevelCombatPhaseSwitcher.GetCurPhaseEnum() != CombatLevelPhase.Phase.GamePlayPhase)
        {
            return;
        }
        if (!GetUnitCore().GetActionAbilitySystem().IsAllowed((int)ActionAbilitySystem.AbilityAction.Think))
        {
            return;
        }

        DebugDrawUtility.RemoveAllLabels();

        // 任务切换（若当前可退出）
        if (m_NextPawnTask != null && (m_CurrentAIRole == null || m_CurrentAIRole.CanExit()))
        {
            IPawnTask lastTask = m_CurrentPawnTask;
            m_CurrentPawnTask = m_NextPawnTask;
            m_NextPawnTask = null;

            if (m_CurrentAIRole != null)
            {
                m_CurrentAIRole.Exit();
            }
            m_CurrentAIRole = m_RoleStates[m_CurrentPawnTask.GetPawnTaskType()];
            m_CurrentAIRole.Enter(m_CurrentPawnTask, lastTask);
        }

        // 感知/黑板/目标选择
        if (m_AITeam != null)
        {
            m_Sensor.Update(m_Blackboard, m_AITeam.GetBlackboard());
            m_Blackboard.Update();

            float threatScore = 0.0f;
            UnitCore bestTarget = TargetSelectionUtility.GetBestTarget(
                this,
                m_AITeam.GetBlackboard().m_DetectedTargets,
                m_AIData.m_VisibilityWeight,
                m_AIData.m_DistanceWeight,
                m_AIData.m_OverTargetWeight,
                m_AIData.m_ThreatWeight,
                out threatScore);

            GetBlackboard().SetCurTarget(bestTarget, threatScore);

            if (bestTarget != null)
            {
                DamageTarget dt = bestTarget.GetCombatSystem().GetBestDamageTarget(GetUnitCore().GetVisual(), true);
                GetBlackboard().SetCurDamageTarget(dt);
            }
            else
            {
                GetBlackboard().SetCurDamageTarget(null);
            }
        }

        // 脚本 AI Tick
        if (m_CurrentPawnAIScript != null)
        {
            m_CurrentPawnAIScript.UpdateAIScript(this);
        }
    }

    //==================================================
    // 事件回调
    //==================================================

    private void OnDead(CustomEventData eventData)
    {
        DeadEventData evt = (DeadEventData)eventData;
        if (evt.m_Phase == DeadEventData.Phase.PreDead)
        {
            LevelAIManager.Instance.UnregisterAI(this);
            LevelActionQueueManager.Instance.Unregister(this);

            FreeCurSpot();
            ClearGrid();

            // 回收攻击令牌
            ReturnToken();
            LevelUnitManager.Instance.OnPreUnitDead(m_UnitCore);
            m_AITeam.RemoveMember(this);
            m_AITeam = null;
        }
    }
    private void OnDowned(CustomEventData eventData)
    {
        DownedEventData evt = (DownedEventData)eventData;
        // 回收攻击令牌
        ReturnToken();
    }
    
    private void OnDamage(CustomEventData eventData)
    {
        DamageEventData evt = (DamageEventData)eventData;

        if (m_CurrentAIRole != null)
        {
            m_CurrentAIRole.OnRoleEvt(eventData);
        }

        GetSensor().OnHit();

        if (evt.m_DmgInfo == null || evt.m_DmgInfo.m_DamageDealer == null)
        {
            return;
        }

        // 传播警报
        if (m_AITeam == null || m_AITeam.GetBlackboard() == null)
            return;
        if (m_AITeam.GetBlackboard().m_DetectedTargets.Count == 0)
        {
            Alert(evt.m_DmgInfo.m_DamageDealer, GetUnitCore().GetPosition());
        }

        // 被击中 -> 加入侦测列表
        m_AITeam.GetSensor().AddDetectedTarget(evt.m_DmgInfo.m_DamageDealer, GetUnitCore().GetPosition());
    }

    private void OnUseSkill(CustomEventData arg)
    {
        if (!IsEnableSubSystem())
        {
            return;
        }
        GetSensor().OnAttack();
    }
    public bool IsLeader()
    {
        return m_AITeam != null && m_AITeam.m_Leader == this;
    }
    public bool HasRoared()
    {
        return m_bRoared;
    }
    public void SetRoared()
    {
        m_bRoared = true;
    }
    private void OnActionAbility(CustomEventData arg)
    {
        ActionAbilityEventData evt = (ActionAbilityEventData)arg;
        if (!IsEnableSubSystem())
        {
            return;
        }

        if (evt.m_Action == ActionAbilitySystem.AbilityAction.Think && evt.m_bBlock)
        {
            // 回收攻击令牌
            ReturnToken();

            // 待机
            if (m_CurrentAIRole != null)
            {
                m_CurrentAIRole.GoToIdle(1.0f, 1.0f);
            }

            // 停止技能 / 移动
            GetUnitCore().GetSkillSystem().StopCurSkill();
            GetUnitCore().GetAIMovementSystem().Stop();

            if (m_CurrentAIRole != null)
            {
                m_CurrentAIRole.ForceReset();
            }
        }
        else if (evt.m_Action == ActionAbilitySystem.AbilityAction.Think && !evt.m_bBlock)
        {
            // 恢复思考时的额外处理（若需要）
        }
    }

    private void OnEnterVehicle(CustomEventData arg)
    {
        EnterVehicleEventData evt = (EnterVehicleEventData)arg;
        if (evt.m_Enter)
        {
            ReturnToken();
        }
        EnableSubSystem(!evt.m_Enter);
    }
    protected void Alert(UnitCore target, Vector3 pos)
    {
        HashSet<AITeam> teams = LevelUnitManager.Instance.GetTeamBySideWithinDistance(GetUnitCore().GetBasicSystem().GetSide(), GetUnitCore().GetPosition(), GameConstants.m_FireAlertDistance);
        foreach (AITeam team in teams)
        {
            if(team != null && team.GetSensor() != null)
            {
                team.GetSensor().AddDetectedTarget(target, pos);

            }
        }
    }


    //==================================================
    // 任务 / 团队
    //==================================================

    public void SetNextRoleTask(IPawnTask pawnTask) 
    {
   /*
        if(pawnTask != null)
        {
            if(pawnTask.GetPawnTaskType() == PawnTaskType.Move)
            {
                AIRoleMoveTo.PawnTaskMove move = (AIRoleMoveTo.PawnTaskMove)pawnTask;
                GlobalDebugManager.Instance.PlaceDebugBall(move.m_MoveDest);
                if(Vector3.Distance(move.m_MoveDest, LevelUnitManager.Instance.GetCurrentControl().GetPosition()) < 5.0f)
                {
                    Debug.Log("Close");
                }
            }
        }
    */
        //if(m_NextPawnTask != null)
        m_NextPawnTask = pawnTask;
    }
    public IPawnTask GetCurPawnTask() { return m_CurrentPawnTask; }
    public bool HasNextPawnTask() { return m_NextPawnTask != null; }
    public AIRoleBase GetAIRole() { return m_CurrentAIRole; }

    public void SetTeam(AITeam aiTeam) { m_AITeam = aiTeam; }
    public AITeam GetTeam() { return m_AITeam; }

    public void SetIndexInTeamData(int index) { m_IndexInTeamData = index; }
    public int GetIndexInTeamData() { return m_IndexInTeamData; }


    //==================================================
    // 传感 / 黑板
    //==================================================

    public PawnAISensor GetSensor() { return m_Sensor; }
    public PawnAIBlackboard GetBlackboard() { return m_Blackboard; }

    public UnitCore GetCurTarget() { return m_Blackboard.GetCurTarget(); }
    public float GetThreatScore() { return m_Blackboard.GetCurTargetThreat(); }
    public DamageTarget GetCurDamageTarget() { return m_Blackboard.GetCurDamageTarget(); }


    //==================================================
    // 目标注视（LookAt）
    //==================================================

    public void SetLookAtPos(Vector3 pos)
    {
        m_KeepLookAtPos = pos;
        m_KeepLookAtTime = UnityEngine.Random.Range(m_AIData.m_NoticeLookAtTimeMin, m_AIData.m_NoticeLookAtTimeMax);
    }

    public float GetVisionRange()
    {
        if(m_AITeam.GetBlackboard().m_DetectedTargets.Count > 0)
        {
            return m_AIData.m_VisionRange * GameConstants.m_VisionCombatRangeMultiplier;
        }
        return m_AIData.m_VisionRange;
    }
    private void UpdateLookAt()
    {
        m_KeepLookAtTime -= Time.deltaTime;

        UnitCore curTarget = GetCurTarget();
        bool bLookAt = false;

        if (curTarget != null)
        {
            float dist = Utility.PlaneDistance(curTarget.transform.position, GetUnitCore().transform.position);
            Vector3 lookAt = curTarget.GetCenter();

            if (dist < GetVisionRange() * GameConstants.m_VisionRangeMultiplier ||
                GetUnitCore().GetAIMovementSystem().HasReachedDestination())
            {
                GetUnitCore().GetAIMovementSystem().SetLookAt(lookAt);
                bLookAt = true;
            }
        }
        else if (m_KeepLookAtTime > 0)
        {
            GetUnitCore().GetAIMovementSystem().SetLookAt(m_KeepLookAtPos);
            bLookAt = true;
        }

        if (!bLookAt)
        {
            GetUnitCore().GetAIMovementSystem().ClearLookAtPos();
        }
    }


    //==================================================
    // 掩体 / 网格
    //==================================================

    public CoverSpot GetCurSpot() { return m_CurSpot; }
    public int GetCoverSpotOptionIndex() { return m_CoverSpotOptionIndex; }
    public void SetCurSpot(CoverSpot bestSpot, int coverSpotOptionIndex)
    {
        //Debug.Log($"{ m_UnitCore.name }SetCurSpot: <color=#c0392b>" + bestSpot.name + "</color>");

        m_CurSpot = bestSpot;
        m_CurSpot.m_Unit = this;
        m_CoverSpotOptionIndex = coverSpotOptionIndex;
    }

    public void FreeCurSpot()
    {
        if (m_CurSpot != null)
        {
            Debug.Assert(m_CurSpot.m_Unit == this);
            m_CurSpot.m_Unit = null;
            m_CurSpot = null;
        }
    }

    public void SetGrid(GridDataRuntime grid)
    {
        if (m_Grid != null)
        {
            m_Grid.m_Unit = null;
        }
        m_Grid = grid;
        m_Grid.m_Unit = this;
    }

    public void ClearGrid()
    {
        if (m_Grid != null)
        {
            m_Grid.m_Unit = null;
        }
        m_Grid = null;
    }

    public GridDataRuntime GetGrid() { return m_Grid; }

    public bool GetRepositionPos(out Vector3 pos)
    {
        if (m_CurSpot != null)
        {
            pos = m_CurSpot.GetCoverPos();
            return true;
        }
        else if (m_Grid != null)
        {
            pos = m_Grid.GetWorldNoisedPos();
            return true;
        }
        pos = Vector3.zero;
        return false;
    }


    //==================================================
    // 技能 / 传送
    //==================================================

    public bool AIUseSkill(SkillRuntime skill, Action finishCB, UnitCore target, DamageTarget dt)
    {
        // 技能期间的朝向锁定
        GetUnitCore().GetAIMovementSystem().SetLockFacingTarget(skill.GetSkillData().m_bAllowRotateWhenUsingSkill);

        Action wrappedFunc = delegate ()
        {
            GetUnitCore().GetAIMovementSystem().SetLockFacingTarget(false);
            m_LastTimeFinshSkill = Time.time;

            if (m_CurrentPawnAIScript != null)
            {
                m_CurrentPawnAIScript.OnSkillEnd(skill, target);
            }
            if (finishCB != null)
            {
                finishCB.Invoke();
            }
        };

        // 脚本回调
        if (m_CurrentPawnAIScript != null)
        {
            m_CurrentPawnAIScript.OnSkillStart(skill, target);
        }

        // 更新随机间隔
        m_NextRandomUseSkillInterval = UnityEngine.Random.Range(m_AIData.m_SkillIntervalMin, m_AIData.m_SkillIntervalMax);

        // 发动技能
        return GetUnitCore().GetSkillSystem().UseSkill(skill, wrappedFunc, target, dt);
    }

    public bool CanUseSkill()
    {
        return GetUnitCore().GetSkillSystem().SkillSystemCanUseAnySkill() &&
               Time.time > m_LastTimeFinshSkill + m_NextRandomUseSkillInterval;
    }

    //==================================================
    // 令牌（Token）
    //==================================================

    public void OnObtainToken()
    {
        float tokenMax = m_AIData.m_KeepTokenTimeMax;
        float tokenMin = m_AIData.m_KeepTokenTimeMin;
        if (tokenMax == 0) { tokenMax = GameConstants.TokenMax; }
        if (tokenMin == 0) { tokenMin = GameConstants.TokenMin; }

        m_TokenTimer = Time.time + UnityEngine.Random.Range(tokenMin, tokenMax);
        m_HasAttackToken = true;
    }

    public bool GuardObtainToken()
    {
        if (m_AIData.m_bRequireTokenForAttack && !m_HasAttackToken)
        {
            m_bGuardToken = false;
            bool succ = LevelActionQueueManager.Instance.TryObtainToken(this);
            if (succ)
            {
                m_bGuardToken = true;
            }
            return m_bGuardToken;
        }
        return true;
    }

    public void ReturnToken()
    {
        if (m_HasAttackToken)
        {
            m_HasAttackToken = false;
            m_bGuardToken = false;
            LevelActionQueueManager.Instance.ReturnToken(this);
        }
    }

    public bool HasAttackToken()
    {
        return m_HasAttackToken || !m_AIData.m_bRequireTokenForAttack;
    }

    public bool IsGuardToken()
    {
        return m_bGuardToken;
    }


    //==================================================
    // 脚本（反射）
    //==================================================

    private IPawnAIScript CreateScriptInstance(string className)
    {
        Type type = Type.GetType(className);
        if (type == null)
        {
            Debug.LogError("Type " + className + " not found.");
            return null;
        }

        object instance = Activator.CreateInstance(type);
        return instance as IPawnAIScript;
    }

    public void SetScript(IPawnAIScript script, PawnAISystem pawnAI)
    {
        m_CurrentPawnAIScript = script;
        m_CurrentPawnAIScript.InitScript(pawnAI);
    }

    public IPawnAIScript GetPawnAIScript()
    {
        return m_CurrentPawnAIScript;
    }


    //==================================================
    // 工具：编队目标点（随 Leader 预测）
    //==================================================

    public Vector3 GetFormationTarget(float predictionTime = 0.6f)
    {
        Vector3 localOffset = m_AITeam.m_Formation.GetLocalOffset(GetIndexInTeamData());

        Transform leaderTransform = m_AITeam.m_Leader.GetUnitCore().transform;
        Vector3 leaderPos = leaderTransform.position;
        Vector3 leaderForward = leaderTransform.forward;

        Vector3 leaderVelocity = m_AITeam.m_Leader.GetUnitCore().GetBasicSystem().GetVelocity();
        Vector3 predictedPos = leaderPos + leaderVelocity * predictionTime;

        Quaternion leaderRotation = Quaternion.LookRotation(leaderVelocity.sqrMagnitude > 0.01f ? leaderVelocity : leaderForward);
        Matrix4x4 predMatrix = Matrix4x4.TRS(predictedPos, leaderRotation, Vector3.one);

        return predMatrix.MultiplyPoint3x4(localOffset);
    }


    //==================================================
    // 杂项：AIData 访问
    //==================================================

    public void SetAIData(AIData aiData) { m_AIData = aiData; }
    public AIData GetAIData() { return m_AIData; }


}
