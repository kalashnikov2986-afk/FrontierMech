using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// AIBehaviorWander
// - 无 Target 闲逛：Spot/Grid -> 移动 / 原地观察 / 停留
// - 一旦获得 Target：Execute() return true 让上层切到其它状态
// - 使用已有 LookAt 接口驱动“转向观察”
//-----------------------------------
public class AIBehaviorWander : AIBehaviorBase
{
    //-----------------------------------
    // Params
    //-----------------------------------
    public float m_WanderRadius = 20.0f;

    [Header("Wait")]
    public float m_MinShortWaitTime = 0.35f;
    public float m_MaxShortWaitTime = 1.15f;
    public float m_MinLongWaitTime = 2.8f;
    public float m_MaxLongWaitTime = 5.8f;

    [Header("Turn / LookAround")]
    public float m_TurnFinishAngle = 6.0f;
    public float m_MinTurnAngle = 35.0f;
    public float m_MaxTurnAngle = 110.0f;
    public float m_LookAroundRadius = 10.0f;
    public float m_LookAtProbeDistance = 6.0f;
    public int m_MinLookTurnCount = 1;
    public int m_MaxLookTurnCount = 2;

    [Header("Action Weights")]
    [Range(0.0f, 1.0f)]
    public float m_StartWithMoveChance = 0.45f;

    [Range(0.0f, 1.0f)]
    public float m_StartWithTurnChance = 0.35f; // 剩余概率走 wait

    [Range(0.0f, 1.0f)]
    public float m_AfterMoveTurnChance = 0.65f;

    [Range(0.0f, 1.0f)]
    public float m_AfterMoveChainMoveChance = 0.20f;

    // 到点回调
    public bool m_bArrived = false;

    //-----------------------------------
    // 强制历史惩罚（核心）
    //-----------------------------------
    private const float m_HistorySoftPenalty = 0.35f;
    private const float m_RepeatPenaltyPow = 0.55f;
    private const int m_HardBanRepeat = 1;

    //-----------------------------------
    // Anti-repeat
    //-----------------------------------
    private CoverSpot m_LastFinalSpot;
    private int m_LastFinalSpotRepeat;

    private GridDataRuntime m_LastFinalGrid;
    private int m_LastFinalGridRepeat;

    private bool m_LastFinalWasSpot;

    //-----------------------------------
    // Internal Phase
    //-----------------------------------
    private enum WanderPhase
    {
        PickNextAction,
        Moving,
        Turning,
        Waiting
    }

    private enum WanderActionKind
    {
        None,
        Move,
        Turn,
        Wait
    }

    private WanderPhase m_Phase = WanderPhase.PickNextAction;
    private WanderActionKind m_LastActionKind = WanderActionKind.None;

    //-----------------------------------
    // Runtime
    //-----------------------------------
    private CoverSpot m_CurrentSpot;
    private GridDataRuntime m_CurrentGrid;
    private Vector3 m_CurrentDestPos;
    private float m_WaitEndTime;

    private Vector3 m_TurnTargetDir;
    private int m_RemainLookTurns = 0;

    public AIBehaviorWander(PawnAISystem ai, AIRoleBase roleState) : base(ai, roleState)
    {
    }

    public override BehaviorType GetBehaviorType()
    {
        return BehaviorType.Wander;
    }

    public override void Start(AIRoleBase roleState)
    {
        base.Start(roleState);

        m_Phase = WanderPhase.PickNextAction;
        m_LastActionKind = WanderActionKind.None;

        m_CurrentSpot = null;
        m_CurrentGrid = null;
        m_CurrentDestPos = Vector3.zero;
        m_WaitEndTime = 0.0f;
        m_bArrived = false;

        m_TurnTargetDir = Vector3.zero;
        m_RemainLookTurns = 0;

        EnterRandomInitialState();
    }

    public override bool Execute()
    {
        base.Execute();

        //-----------------------------------
        // 1) 一旦有 Target：让位给其它状态
        //-----------------------------------
        UnitCore target = m_AI.GetCurTarget();
        if (target != null)
        {
            return true;
        }

        //-----------------------------------
        // 2) Wander 状态机
        //-----------------------------------
        if (m_Phase == WanderPhase.PickNextAction)
        {
            UpdatePickNextAction();
            return false;
        }

        if (m_Phase == WanderPhase.Moving)
        {
            UpdateMoving();
            return false;
        }

        if (m_Phase == WanderPhase.Turning)
        {
            UpdateTurning();
            return false;
        }

        UpdateWaiting();
        return false;
    }

    //-----------------------------------
    // Phase Update
    //-----------------------------------
    private void UpdatePickNextAction()
    {
        bool picked = TryPickNextWanderPoint();
        if (!picked)
        {
            StartWait(UnityEngine.Random.Range(m_MinShortWaitTime, m_MaxShortWaitTime));
            return;
        }

        m_bArrived = false;
        m_Phase = WanderPhase.Moving;
        m_LastActionKind = WanderActionKind.Move;

        // 移动时也看向目标点，会比纯移动更自然
        PushLookAtWorldPos(m_CurrentDestPos);

        m_MoveSys.PlanMove(m_CurrentDestPos, success =>
        {
            if (m_Phase == WanderPhase.Moving)
            {
                m_bArrived = success;
            }
        });
    }

    private void UpdateMoving()
    {
        // 持续看向移动目标点
        PushLookAtWorldPos(m_CurrentDestPos);

        if (!m_bArrived)
        {
            return;
        }

        float roll = UnityEngine.Random.value;

        if (roll < m_AfterMoveTurnChance)
        {
            int turnCount = UnityEngine.Random.Range(m_MinLookTurnCount, m_MaxLookTurnCount + 1);
            StartLookAround(turnCount);
            return;
        }

        if (roll < m_AfterMoveTurnChance + m_AfterMoveChainMoveChance)
        {
            m_Phase = WanderPhase.PickNextAction;
            return;
        }

        StartWait(UnityEngine.Random.Range(m_MinLongWaitTime, m_MaxLongWaitTime));
    }

    private void UpdateTurning()
    {
        Vector3 curForward = Utility.PlaneDirection(m_AI.GetUnitCore().transform.forward);
        Vector3 targetForward = Utility.PlaneDirection(m_TurnTargetDir);

        if (targetForward.sqrMagnitude < 0.0001f)
        {
            StartWait(UnityEngine.Random.Range(m_MinShortWaitTime, m_MaxShortWaitTime));
            return;
        }

        // 这里不直接改 rotation
        // 只通过已有 LookAt 系统给出一个前方注视点
        PushLookAtDir(targetForward);

        float angle = Vector3.Angle(curForward, targetForward);
        if (angle <= m_TurnFinishAngle)
        {
            m_LastActionKind = WanderActionKind.Turn;
            m_RemainLookTurns--;

            StartWait(UnityEngine.Random.Range(m_MinShortWaitTime, m_MaxShortWaitTime));
        }
    }

    private void UpdateWaiting()
    {
        if (Time.time < m_WaitEndTime)
        {
            return;
        }

        if (m_RemainLookTurns > 0)
        {
            StartOneTurn();
            return;
        }

        m_Phase = WanderPhase.PickNextAction;
    }

    //-----------------------------------
    // Initial State
    //-----------------------------------
    private void EnterRandomInitialState()
    {
        float roll = UnityEngine.Random.value;

        if (roll < m_StartWithMoveChance)
        {
            m_Phase = WanderPhase.PickNextAction;
            return;
        }

        if (roll < m_StartWithMoveChance + m_StartWithTurnChance)
        {
            int turnCount = UnityEngine.Random.Range(m_MinLookTurnCount, m_MaxLookTurnCount + 1);
            StartLookAround(turnCount);
            return;
        }

        StartWait(UnityEngine.Random.Range(m_MinShortWaitTime, m_MaxShortWaitTime));
    }

    //-----------------------------------
    // Wait / Turn
    //-----------------------------------
    private void StartWait(float duration)
    {
        m_WaitEndTime = Time.time + duration;
        m_Phase = WanderPhase.Waiting;
        m_LastActionKind = WanderActionKind.Wait;
    }

    private void StartLookAround(int turnCount)
    {
        m_RemainLookTurns = Mathf.Max(0, turnCount);
        StartOneTurn();
    }

    private void StartOneTurn()
    {
        Vector3 lookDir;
        bool found = TryPickLookDirection(out lookDir);

        if (!found)
        {
            StartWait(UnityEngine.Random.Range(m_MinShortWaitTime, m_MaxShortWaitTime));
            return;
        }

        m_TurnTargetDir = lookDir;
        m_Phase = WanderPhase.Turning;
    }

    //-----------------------------------
    // Look Direction
    // - 优先看附近“有意义”的点
    // - 找不到再 fallback 到随机 yaw
    //-----------------------------------
    private bool TryPickLookDirection(out Vector3 lookDir)
    {
        Vector3 origin = m_AI.GetUnitCore().transform.position;
        Vector3 curForward = Utility.PlaneDirection(m_AI.GetUnitCore().transform.forward);

        float bestScore = float.NegativeInfinity;
        Vector3 bestDir = Vector3.zero;

        if (m_AI.GetAIData().m_bAllowSpot)
        {
            List<CoverSpot> spots = LevelCoverSpotManager.Instance.GetSpotsWithinDistance(origin, m_LookAroundRadius);
            for (int i = 0; i < spots.Count; i++)
            {
                CoverSpot spot = spots[i];
                if (spot == null)
                {
                    continue;
                }

                Vector3 dir = Utility.PlaneDirection(spot.transform.position - origin);
                if (dir.sqrMagnitude < 0.001f)
                {
                    continue;
                }

                dir.Normalize();

                float angle = Vector3.Angle(curForward, dir);
                if (angle < m_MinTurnAngle || angle > m_MaxTurnAngle)
                {
                    continue;
                }

                float score = EvaluateLookDirScore(angle);
                if (score > bestScore)
                {
                    bestScore = score;
                    bestDir = dir;
                }
            }
        }

        if (m_AI.GetAIData().m_bAllowGrid)
        {
            List<GridDataRuntime> grids = LevelMapGridManager.Instance.GetGridsWithinDistance(origin, m_LookAroundRadius);
            for (int i = 0; i < grids.Count; i++)
            {
                GridDataRuntime grid = grids[i];
                if (grid == null)
                {
                    continue;
                }

                Vector3 dir = Utility.PlaneDirection(grid.GetWorldNoisedPos() - origin);
                if (dir.sqrMagnitude < 0.001f)
                {
                    continue;
                }

                dir.Normalize();

                float angle = Vector3.Angle(curForward, dir);
                if (angle < m_MinTurnAngle || angle > m_MaxTurnAngle)
                {
                    continue;
                }

                float score = EvaluateLookDirScore(angle);
                if (score > bestScore)
                {
                    bestScore = score;
                    bestDir = dir;
                }
            }
        }

        if (bestScore > float.NegativeInfinity)
        {
            lookDir = bestDir;
            return true;
        }

        float randomYaw = UnityEngine.Random.Range(m_MinTurnAngle, m_MaxTurnAngle);
        if (UnityEngine.Random.value < 0.5f)
        {
            randomYaw = -randomYaw;
        }

        Vector3 fallbackDir = Quaternion.AngleAxis(randomYaw, Vector3.up) * curForward;
        fallbackDir = Utility.PlaneDirection(fallbackDir);

        if (fallbackDir.sqrMagnitude < 0.001f)
        {
            lookDir = curForward;
            return false;
        }

        lookDir = fallbackDir.normalized;
        return true;
    }

    private float EvaluateLookDirScore(float angle)
    {
        float centerAngle = 70.0f;
        float angleScore = 1.0f - Mathf.Clamp01(Mathf.Abs(angle - centerAngle) / centerAngle);
        float randomBias = UnityEngine.Random.Range(0.0f, 0.15f);
        return angleScore + randomBias;
    }

    //-----------------------------------
    // LookAt Helper
    //-----------------------------------
    private void PushLookAtWorldPos(Vector3 pos)
    {
        m_AI.SetLookAtPos(pos);
    }

    private void PushLookAtDir(Vector3 dir)
    {
        Vector3 origin = m_AI.GetUnitCore().transform.position;
        Vector3 flatDir = Utility.PlaneDirection(dir);

        if (flatDir.sqrMagnitude < 0.001f)
        {
            flatDir = Utility.PlaneDirection(m_AI.GetUnitCore().transform.forward);
        }

        if (flatDir.sqrMagnitude < 0.001f)
        {
            return;
        }

        flatDir.Normalize();

        Vector3 lookAtPos = origin + flatDir * m_LookAtProbeDistance;
        m_AI.SetLookAtPos(lookAtPos);
    }

    //-----------------------------------
    // Pick Next
    //-----------------------------------
    private bool TryPickNextWanderPoint()
    {
        m_AI.FreeCurSpot();
        m_AI.ClearGrid();

        CoverSpot bestSpot = null;
        GridDataRuntime bestGrid = null;

        float spotBestScore = float.NegativeInfinity;
        float gridBestScore = float.NegativeInfinity;

        CoverSpot oldSpot = m_CurrentSpot;
        GridDataRuntime oldGrid = m_CurrentGrid;

        Vector3 origin = m_AI.GetUnitCore().transform.position;

        if (m_AI.GetAIData().m_bAllowSpot)
        {
            bestSpot = FindBestSpot_Wander(oldSpot, origin, out spotBestScore);
        }

        if (m_AI.GetAIData().m_bAllowGrid)
        {
            bestGrid = FindBestGrid_Wander(oldGrid, origin, out gridBestScore);
        }

        if (bestSpot == null && bestGrid == null)
        {
            m_CurrentSpot = null;
            m_CurrentGrid = null;
            m_CurrentDestPos = origin;
            return false;
        }

        if (bestSpot != null && bestGrid == null)
        {
            ApplyChosenSpot(bestSpot);
            return true;
        }

        if (bestSpot == null && bestGrid != null)
        {
            ApplyChosenGrid(bestGrid);
            return true;
        }

        if (spotBestScore > gridBestScore * GameConstants.SpotOverGridScore)
        {
            ApplyChosenSpot(bestSpot);
        }
        else
        {
            ApplyChosenGrid(bestGrid);
        }

        return true;
    }

    //-----------------------------------
    // Apply Spot / Grid
    //-----------------------------------
    private void ApplyChosenSpot(CoverSpot spot)
    {
        int index = 0;
        m_AI.SetCurSpot(spot, index);

        m_CurrentSpot = spot;
        m_CurrentGrid = null;
        m_CurrentDestPos = spot.transform.position;

        if (m_LastFinalWasSpot && spot == m_LastFinalSpot)
        {
            m_LastFinalSpotRepeat++;
        }
        else
        {
            m_LastFinalSpotRepeat = 0;
        }

        m_LastFinalSpot = spot;
        m_LastFinalWasSpot = true;
        m_LastFinalGridRepeat = 0;
    }

    private void ApplyChosenGrid(GridDataRuntime grid)
    {
        m_AI.SetGrid(grid);

        m_CurrentSpot = null;
        m_CurrentGrid = grid;
        m_CurrentDestPos = grid.GetWorldNoisedPos();

        if (!m_LastFinalWasSpot && grid == m_LastFinalGrid)
        {
            m_LastFinalGridRepeat++;
        }
        else
        {
            m_LastFinalGridRepeat = 0;
        }

        m_LastFinalGrid = grid;
        m_LastFinalWasSpot = false;
        m_LastFinalSpotRepeat = 0;
    }

    //========================================================
    // FindBestSpot / FindBestGrid (Wander)
    //========================================================
    private CoverSpot FindBestSpot_Wander(CoverSpot oldSpot, Vector3 origin, out float bestScore)
    {
        Vector3 noTargetDir = Utility.PlaneDirection(m_AI.GetUnitCore().transform.forward);

        List<CoverSpot> candidateSpots = LevelCoverSpotManager.Instance.GetSpotsWithinDistance(origin, m_WanderRadius);

        SpotSearchParams searchParams = new SpotSearchParams();
        searchParams.m_Spotter = m_AI;
        searchParams.m_SpotterHeight = m_AI.GetUnitCore().GetLocalVisual().y;
        searchParams.m_bHaveTarget = false;
        searchParams.m_NoTargetDirection = noTargetDir;
        searchParams.m_bHavePreferPosition = true;
        searchParams.m_PreferPosition = origin;
        searchParams.m_OldSpot = (m_LastFinalWasSpot ? m_LastFinalSpot : null);
        searchParams.m_OldSpotRepeatCount = (m_LastFinalWasSpot ? m_LastFinalSpotRepeat : 0);

        CoverSpot bestSpot = null;
        bestScore = float.MinValue;

        for (int i = 0; i < candidateSpots.Count; i++)
        {
            CoverSpot spot = candidateSpots[i];

            float score = LevelCoverSpotManager.Instance.EvaluateSpot(spot, searchParams);
            score = ApplyHistoryPenaltySpot(score, spot);

            if (score > bestScore)
            {
                bestScore = score;
                bestSpot = spot;
            }
        }

        return bestSpot;
    }

    private GridDataRuntime FindBestGrid_Wander(GridDataRuntime oldGrid, Vector3 origin, out float bestScore)
    {
        Vector3 noTargetDir = Utility.PlaneDirection(m_AI.GetUnitCore().transform.forward);

        List<GridDataRuntime> candidateGrids = LevelMapGridManager.Instance.GetGridsWithinDistance(origin, m_WanderRadius);

        GridSearchParams searchParams = new GridSearchParams();
        searchParams.m_Spotter = m_AI;
        searchParams.m_SpotterHeight = m_AI.GetUnitCore().GetLocalVisual().y;
        searchParams.m_bHaveTarget = false;
        searchParams.m_NoTargetDirection = noTargetDir;
        searchParams.m_bHavePreferPosition = true;
        searchParams.m_PreferPosition = origin;
        searchParams.m_OldGrid = (!m_LastFinalWasSpot ? m_LastFinalGrid : null);
        searchParams.m_OldGridRepeatCount = (!m_LastFinalWasSpot ? m_LastFinalGridRepeat : 0);

        GridDataRuntime bestGrid = null;
        bestScore = float.MinValue;

        for (int i = 0; i < candidateGrids.Count; i++)
        {
            GridDataRuntime grid = candidateGrids[i];

            float score = LevelMapGridManager.Instance.EvaluateGrid(grid, searchParams);
            score = ApplyHistoryPenaltyGrid(score, grid);

            if (score > bestScore)
            {
                bestScore = score;
                bestGrid = grid;
            }
        }

        return bestGrid;
    }

    //-----------------------------------
    // 历史惩罚：Spot
    //-----------------------------------
    private float ApplyHistoryPenaltySpot(float score, CoverSpot candidate)
    {
        if (candidate == null)
        {
            return score;
        }

        if (m_LastFinalWasSpot && candidate == m_LastFinalSpot)
        {
            if (m_LastFinalSpotRepeat >= m_HardBanRepeat)
            {
                return float.NegativeInfinity;
            }

            float repeatFactor = Mathf.Pow(m_RepeatPenaltyPow, m_LastFinalSpotRepeat + 1);
            return score * m_HistorySoftPenalty * repeatFactor;
        }

        return score;
    }

    //-----------------------------------
    // 历史惩罚：Grid
    //-----------------------------------
    private float ApplyHistoryPenaltyGrid(float score, GridDataRuntime candidate)
    {
        if (candidate == null)
        {
            return score;
        }

        if (!m_LastFinalWasSpot && candidate == m_LastFinalGrid)
        {
            if (m_LastFinalGridRepeat >= m_HardBanRepeat)
            {
                return float.NegativeInfinity;
            }

            float repeatFactor = Mathf.Pow(m_RepeatPenaltyPow, m_LastFinalGridRepeat + 1);
            return score * m_HistorySoftPenalty * repeatFactor;
        }

        return score;
    }
}