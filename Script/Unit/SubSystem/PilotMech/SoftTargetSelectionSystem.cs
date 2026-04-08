using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// SoftTargetSelectionSystem (Type-1 软选择)
// - 目标：统一承接“所有目标选择”（玩家准星软吸附 / AI 选靶 / 伤害部位选择）
// - 约束：尽量只做这一个类，不拆小协同类
// - 设计要点：
//   1) 评分制 + 滞留(hysteresis) + 最小切换间隔，避免目标抖动
//   2) 支持两种入口：
//      A. 直接给候选列表（AI: detectedTargets / team blackboard）
//      B. 不给候选列表 -> 自己从 LevelUnitManager 范围查询（玩家准星软吸附）
//   3) 目标 + DamageTarget 同步选择（默认选可见的最优 DamageTarget）
//-----------------------------------
public class SoftTargetSelectionSystem : UnitSystemBase
{
    //-----------------------------------
    // Config
    //-----------------------------------
    [Serializable]
    public class SoftSelectConfig
    {
        [Header("General")]
        public float m_MaxRange = 40.0f;                 // 最大选取距离
        public float m_MinRange = 0.0f;                  // 最小距离过滤（可选）
        public float m_ConeHalfAngleDeg = 18.0f;         // 软选择锥角（半角）
        public float m_SwitchCooldown = 0.12f;           // 最小切换间隔（防抖）
        public float m_Stickiness = 0.35f;               // 粘性：当前目标加分（0~1）
        public float m_SwitchAdvantage = 0.12f;          // 新目标比分阈值（防来回跳）
        public bool m_bRequireVisible = true;            // 只选可见目标（按 Utility.IsTargetVisible）

        [Header("Score Weights")]
        public float m_WeightAngle = 0.55f;              // 角度权重（越对准越高）
        public float m_WeightDistance = 0.30f;           // 距离权重（越近越高）
        public float m_WeightThreat = 0.15f;             // 威胁权重（单位数据威胁）
        public float m_WeightRecentlyAttacked = 0.10f;   // 最近被玩家攻击过（AI可用）
        public float m_RecentlyAttackedTimeWindow = 4.0f;// 最近时间窗
    }

    //-----------------------------------
    // Nested (no extra classes outside)
    //-----------------------------------
    private struct CandidateScore
    {
        public UnitCore m_Target;
        public DamageTarget m_DamageTarget;
        public float m_Score;
        public float m_Angle01;
        public float m_Dist01;
        public bool m_bVisible;
    }

    //-----------------------------------
    // Fields
    //-----------------------------------
    //public SoftSelectConfig m_Config = new SoftSelectConfig();

    private UnitCore m_CurTarget;
    private DamageTarget m_CurDamageTarget;
    private float m_CurScore;

    private float m_LastSwitchTime = float.NegativeInfinity;

    // 手动锁定（可选）：用于技能期间“硬锁某个目标”，到期自动回到软选择
    private UnitCore m_ManualLockTarget;
    private float m_ManualLockEndTime = float.NegativeInfinity;

    //-----------------------------------
    // Lifecycle
    //-----------------------------------
    protected override void OnUnitSystemAwake()
    {
        base.OnUnitSystemAwake();
        m_CurTarget = null;
        m_CurDamageTarget = null;
        m_CurScore = 0.0f;
        m_ManualLockTarget = null;
        m_ManualLockEndTime = float.NegativeInfinity;
        m_LastSwitchTime = float.NegativeInfinity;
    }

    protected override void OnInitialize()
    {
        m_CurTarget = null;
        m_CurDamageTarget = null;
        m_CurScore = 0.0f;
        m_ManualLockTarget = null;
        m_ManualLockEndTime = float.NegativeInfinity;
        m_LastSwitchTime = float.NegativeInfinity;
    }

    protected override void OnUninitialize()
    {
    }

    protected override void OnUnitSystemUpdate()
    {
        // 默认不自动更新：由外部（玩家/AI/技能系统）按需调用 TickSoftSelect(...)
        // 这样避免不必要的遍历/射线检测成本。

        // --- Debug UI（持续显示：每帧重写） ---
        DrawBuffDebugUI();
    }

    //-----------------------------------
    // Public API
    //-----------------------------------
    public UnitCore GetCurTarget() { return m_CurTarget; }
    public DamageTarget GetCurDamageTarget() { return m_CurDamageTarget; }
    public float GetCurScore() { return m_CurScore; }

    public void ClearTarget()
    {
        m_CurTarget = null;
        m_CurDamageTarget = null;
        m_CurScore = 0.0f;
    }

    private SoftSelectConfig GetConfig()
    {
        DataAssetUnit ud = m_UnitCore.GetUnitData();
        return ud.m_SoftTargetSelection;
    }

    // 手动锁定：duration<=0 代表仅本帧有效（外部每帧续）
    public void SetManualLock(UnitCore target, float duration)
    {
        m_ManualLockTarget = target;
        if (duration <= 0.0f) m_ManualLockEndTime = Time.time;
        else m_ManualLockEndTime = Time.time + duration;

        if (IsTargetValid(m_ManualLockTarget))
        {
            // 锁定时也同步一个 DamageTarget（尽量可见）
            DamageTarget dt = GetBestDamageTargetFor(m_ManualLockTarget, GetAimOriginFallback(), GetConfig().m_bRequireVisible);
            ApplySelection(m_ManualLockTarget, dt, 1.0f, true);
        }
    }

    public bool HasManualLock()
    {
        if (m_ManualLockTarget == null) return false;
        if (Time.time > m_ManualLockEndTime) return false;
        return IsTargetValid(m_ManualLockTarget);
    }

    //==================================================
    // TickSoftSelect
    // - 主入口：统一的“软选择”更新
    //
    // 参数说明：
    // - aimOrigin/aimDir：评分基准（玩家用相机/枪口，AI用眼睛/枪口/单位中心）
    // - candidateSideMask：要选择的阵营掩码（如敌方）
    // - candidates：可选。若传 null，则内部从 LevelUnitManager 做范围查询。
    //==================================================
    public UnitCore TickSoftSelect(
        Vector3 aimOrigin,
        Vector3 aimDir,
        GameConstants.Side candidateSideMask,
        List<UnitCore> candidates,
        bool bUpdateDamageTarget)
    {
        // 1) 手动锁定优先
        if (HasManualLock())
        {
            if (bUpdateDamageTarget)
            {
                DamageTarget dtManual = GetBestDamageTargetFor(m_ManualLockTarget, aimOrigin, GetConfig().m_bRequireVisible);
                ApplySelection(m_ManualLockTarget, dtManual, 1.0f, false);
            }
            return m_CurTarget;
        }

        // 2) 拉候选
        List<UnitCore> candidateList = candidates;
        if (candidateList == null)
        {
            candidateList = QueryCandidatesByRange(aimOrigin, candidateSideMask, GetConfig().m_MaxRange);
        }

        // 3) 选最好
        CandidateScore best;
        bool found = TryGetBestCandidate(candidateList, aimOrigin, aimDir, candidateSideMask, out best);

        // 4) 更新选择（含滞留/防抖）
        if (!found || best.m_Target == null)
        {
            // 如果当前目标还有效，并且“仍在锥体/距离内”，允许继续保持（避免突然丢失）
            if (IsTargetStillAcceptable(m_CurTarget, aimOrigin, aimDir))
            {
                if (bUpdateDamageTarget && m_CurTarget != null)
                {
                    DamageTarget dtKeep = GetBestDamageTargetFor(m_CurTarget, aimOrigin, GetConfig().m_bRequireVisible);
                    ApplySelection(m_CurTarget, dtKeep, m_CurScore, false);
                }
                return m_CurTarget;
            }

            ClearTarget();
            return null;
        }

        // 5) 决策是否切换
        bool bForceSwitch = false;
        bool bCanSwitchByTime = (Time.time >= m_LastSwitchTime + GetConfig().m_SwitchCooldown);

        float bestScore = best.m_Score;
        float curScore = EvaluateCurrentTargetScore(m_CurTarget, aimOrigin, aimDir);

        // 当前目标加粘性（滞留）
        if (m_CurTarget != null && best.m_Target != m_CurTarget)
        {
            curScore = curScore + GetConfig().m_Stickiness;
        }

        // 新目标需要有足够优势
        bool bBetterEnough = (bestScore >= curScore + GetConfig().m_SwitchAdvantage);

        // 若当前目标无效/不可接受，强制切换
        if (!IsTargetStillAcceptable(m_CurTarget, aimOrigin, aimDir))
        {
            bForceSwitch = true;
        }

        if (bForceSwitch || (bCanSwitchByTime && bBetterEnough))
        {
            m_LastSwitchTime = Time.time;
            ApplySelection(best.m_Target, best.m_DamageTarget, best.m_Score, false);
        }
        else
        {
            // 不切换：维持当前目标，但可以刷新 DamageTarget
            if (m_CurTarget == null)
            {
                // 没有当前目标就直接采用 best
                m_LastSwitchTime = Time.time;
                ApplySelection(best.m_Target, best.m_DamageTarget, best.m_Score, false);
            }
            else if (bUpdateDamageTarget)
            {
                DamageTarget dtKeep2 = GetBestDamageTargetFor(m_CurTarget, aimOrigin, GetConfig().m_bRequireVisible);
                ApplySelection(m_CurTarget, dtKeep2, curScore, false);
            }
        }

        return m_CurTarget;
    }

    //==================================================
    // Convenience: 玩家准星软选择（不提供 candidates）
    // - aimDir 用 camera.forward，aimOrigin 用 camera.position（或枪口）
    //==================================================
    public UnitCore TickSoftSelect_PlayerCamera(GameConstants.Side candidateSideMask, bool bUpdateDamageTarget)
    {
        Camera cam = null;
        if (LevelCameraManager.Instance != null)
        {
            cam = LevelCameraManager.Instance.GetCamera();
        }
        if (cam == null)
        {
            return TickSoftSelect(GetAimOriginFallback(), m_UnitCore.transform.forward, candidateSideMask, null, bUpdateDamageTarget);
        }

        Vector3 aimOrigin = cam.transform.position;
        Vector3 aimDir = cam.transform.forward;
        return TickSoftSelect(aimOrigin, aimDir, candidateSideMask, null, bUpdateDamageTarget);
    }

    //-----------------------------------
    // Internals
    //-----------------------------------
    private void ApplySelection(UnitCore target, DamageTarget dt, float score, bool bFromManual)
    {
        m_CurTarget = target;
        m_CurDamageTarget = dt;
        m_CurScore = score;

        // 这里不派发全局事件，避免你现在还没定义 TargetChangeEvent
        // 如果你后面想做 UI/锁定框，可在此处加你自己的事件分发。
        // 例如：m_UnitCore.GetEventSystem().Dispatch(CustomEventData.EventType.TargetChangeEvent, ...);
    }

    private bool TryGetBestCandidate(
        List<UnitCore> candidates,
        Vector3 aimOrigin,
        Vector3 aimDir,
        GameConstants.Side candidateSideMask,
        out CandidateScore best)
    {
        best = new CandidateScore();
        best.m_Target = null;
        best.m_DamageTarget = null;
        best.m_Score = float.NegativeInfinity;

        if (candidates == null || candidates.Count == 0)
        {
            return false;
        }

        Vector3 dir = aimDir;
        if (dir.sqrMagnitude < 0.0001f) dir = m_UnitCore.transform.forward;
        dir.Normalize();

        for (int i = 0; i < candidates.Count; ++i)
        {
            UnitCore t = candidates[i];
            if (!IsCandidateValid(t, candidateSideMask))
            {
                continue;
            }

            CandidateScore cs;
            if (!EvaluateCandidate(t, aimOrigin, dir, out cs))
            {
                continue;
            }

            if (cs.m_Score > best.m_Score)
            {
                best = cs;
            }
        }

        return best.m_Target != null;
    }

    private bool EvaluateCandidate(UnitCore target, Vector3 aimOrigin, Vector3 aimDirN, out CandidateScore cs)
    {
        cs = new CandidateScore();
        cs.m_Target = target;

        Vector3 toTarget = (target.GetCenter() - aimOrigin);
        float dist = toTarget.magnitude;
        if (dist < Mathf.Max(0.0f, GetConfig().m_MinRange) || dist > Mathf.Max(0.01f, GetConfig().m_MaxRange))
        {
            return false;
        }

        Vector3 toTargetN = toTarget / Mathf.Max(0.0001f, dist);

        float angle = Vector3.Angle(aimDirN, toTargetN);
        if (angle > Mathf.Max(0.01f, GetConfig().m_ConeHalfAngleDeg))
        {
            return false;
        }

        bool bVisible = true;
        if (GetConfig().m_bRequireVisible)
        {
            bVisible = Utility.IsTargetVisible(aimOrigin, target.GetCenter());
            if (!bVisible)
            {
                return false;
            }
        }

        // 归一化：角度越小越接近 1
        float angle01 = 1.0f - Mathf.Clamp01(angle / Mathf.Max(0.01f, GetConfig().m_ConeHalfAngleDeg));
        // 距离越近越接近 1
        float dist01 = 1.0f - Mathf.Clamp01(dist / Mathf.Max(0.01f, GetConfig().m_MaxRange));

        float threat01 = 0.0f;
        float threat = 0.0f;
        if (target.GetBasicSystem() != null)
        {
            threat = target.GetBasicSystem().GetThreatLevel();
        }
        // 这里 threat 没有稳定上限，做一个软压缩（越大越趋近 1）
        threat01 = 1.0f - (1.0f / (1.0f + Mathf.Max(0.0f, threat)));

        float recent01 = 0.0f;
        if (target.GetCombatSystem() != null)
        {
            float last = target.GetCombatSystem().GetLastTimeAttackedByPlayer();
            if (last > 0.0f)
            {
                float dt = Time.time - last;
                if (dt <= GetConfig().m_RecentlyAttackedTimeWindow)
                {
                    recent01 = 1.0f - Mathf.Clamp01(dt / Mathf.Max(0.01f, GetConfig().m_RecentlyAttackedTimeWindow));
                }
            }
        }

        float score = 0.0f;
        score += GetConfig().m_WeightAngle * angle01;
        score += GetConfig().m_WeightDistance * dist01;
        score += GetConfig().m_WeightThreat * threat01;
        score += GetConfig().m_WeightRecentlyAttacked * recent01;

        DamageTarget dtBest = GetBestDamageTargetFor(target, aimOrigin, GetConfig().m_bRequireVisible);

        cs.m_DamageTarget = dtBest;
        cs.m_Score = score;
        cs.m_Angle01 = angle01;
        cs.m_Dist01 = dist01;
        cs.m_bVisible = bVisible;

        return true;
    }

    private float EvaluateCurrentTargetScore(UnitCore cur, Vector3 aimOrigin, Vector3 aimDir)
    {
        if (!IsTargetValid(cur))
        {
            return float.NegativeInfinity;
        }

        CandidateScore cs;
        Vector3 dir = aimDir;
        if (dir.sqrMagnitude < 0.0001f) dir = m_UnitCore.transform.forward;
        dir.Normalize();

        bool ok = EvaluateCandidate(cur, aimOrigin, dir, out cs);
        if (!ok)
        {
            return float.NegativeInfinity;
        }
        return cs.m_Score;
    }

    private bool IsTargetStillAcceptable(UnitCore t, Vector3 aimOrigin, Vector3 aimDir)
    {
        if (!IsTargetValid(t))
        {
            return false;
        }

        Vector3 dir = aimDir;
        if (dir.sqrMagnitude < 0.0001f) dir = m_UnitCore.transform.forward;
        dir.Normalize();

        Vector3 toTarget = (t.GetCenter() - aimOrigin);
        float dist = toTarget.magnitude;
        if (dist > Mathf.Max(0.01f, GetConfig().m_MaxRange))
        {
            return false;
        }

        float angle = Vector3.Angle(dir, toTarget / Mathf.Max(0.0001f, dist));
        // 对“保持”更宽松一点（扩大锥角 1.35 倍）
        float keepCone = Mathf.Max(0.01f, GetConfig().m_ConeHalfAngleDeg * 1.35f);
        if (angle > keepCone)
        {
            return false;
        }

        if (GetConfig().m_bRequireVisible)
        {
            if (!Utility.IsTargetVisible(aimOrigin, t.GetCenter()))
            {
                return false;
            }
        }

        return true;
    }

    private bool IsCandidateValid(UnitCore t, GameConstants.Side sideMask)
    {
        if (!IsTargetValid(t))
        {
            return false;
        }

        GameConstants.Side s = t.GetBasicSystem().GetSide();
        if ((sideMask & s) == 0)
        {
            return false;
        }

        return true;
    }

    private bool IsTargetValid(UnitCore t)
    {
        if (t == null) return false;
        if (t.GetBasicSystem() == null) return false;

        // 代理目标：统一用 ProxyUnitCore 判定（例如炮塔代理到列车本体）
        UnitCore proxy = t.GetProxyUnitCore();
        if (proxy == null) proxy = t;

        if (proxy.GetBasicSystem() == null) return false;
        if (proxy.GetBasicSystem().IsDead()) return false;

        // 不能当目标
        if (!proxy.GetBasicSystem().CanBeTarget()) return false;

        return true;
    }

    private DamageTarget GetBestDamageTargetFor(UnitCore target, Vector3 fromPos, bool bRequireVisible)
    {
        if (target == null) return null;

        UnitCore proxy = target.GetProxyUnitCore();
        if (proxy == null) proxy = target;

        CombatSystem cs = proxy.GetCombatSystem();
        if (cs == null) return null;

        // bRequireVisible=true 时优先可见部位
        DamageTarget dt = cs.GetBestDamageTarget(fromPos, bRequireVisible);
        if (dt == null)
        {
            dt = cs.GetDefaultDamageTarget();
        }
        return dt;
    }

    private List<UnitCore> QueryCandidatesByRange(Vector3 pos, GameConstants.Side sideMask, float range)
    {
        if (LevelUnitManager.Instance == null)
        {
            return new List<UnitCore>();
        }

        // 直接用你现有的空间网格查询（性能 OK）
        List<UnitCore> units = LevelUnitManager.Instance.GetUnitCoreBySideWithinDistance(sideMask, pos, range);
        return units != null ? units : new List<UnitCore>();
    }

    private Vector3 GetAimOriginFallback()
    {
        // 最保底：单位视觉点
        if (m_UnitCore != null)
        {
            return m_UnitCore.GetVisual();
        }
        return Vector3.zero;
    }
    private void DrawBuffDebugUI()
    {
        DebugSystem ds = m_UnitCore != null ? m_UnitCore.GetDebugSystem() : null;
        if (ds == null)
            return;

        if (GameConstants.Instance == null || !GameConstants.Instance.m_UnitDebugUI)
            return;
        if(m_CurTarget != null)
        {
            ds.AddText("<color=\"yellow\">CurTarget(" + m_CurTarget.name + "):</color>\n");

        }
    }
    
}
