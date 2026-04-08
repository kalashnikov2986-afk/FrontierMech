using System;
using System.Collections.Generic;
using UnityEngine;

public class AIBehaviorDefendReposition : AIBehaviorBase
{
    public Vector3 m_TeamDefendCenter;
    public Vector3 m_TeamDefendDir;
    public Vector3 m_PawnPosition;
    //public Vector3 m_DefendCenter;
    public float m_DefendRadius;
    public Vector3 m_SubTeamPos;
    public float m_MaxStateTime = 1.5f;

    //private CoverSpot m_LastChosenSpot;
    //private int m_SameSpotStreak;
    private CoverSpot m_LastFinalSpot;
    private int m_LastFinalSpotRepeat;

    private GridDataRuntime m_LastFinalGrid;
    private int m_LastFinalGridRepeat;

    private bool m_LastFinalWasSpot;
    public AIBehaviorDefendReposition(PawnAISystem ai, AIRoleBase roleState): base(ai, roleState)
    {
    }
    public override BehaviorType GetBehaviorType()
    {
        return BehaviorType.DefendReposition;
    }
    public override void Start(AIRoleBase roleState)
    {
        base.Start(roleState);
    }

    public override bool Execute()
    {
        base.Execute();
        //if (m_CurStateTimer > m_MaxStateTime)
        //{
        //    return true;
        //}
        CoverSpot spot = m_AI.GetCurSpot();
        GridDataRuntime grid = m_AI.GetGrid();
        CoverSpot debugspot = spot;
        GridDataRuntime debuggrid = grid;
        m_AI.FreeCurSpot();
        m_AI.ClearGrid();
        //bool bFoundSpot = false;
        //bool bFoundGrid = false;
        float SpotBestScore = float.NegativeInfinity;
        float GridBestScore = float.NegativeInfinity;
        if (m_AI.GetAIData().m_bAllowSpot)
            spot = FindBestSpot(spot, out SpotBestScore);
        if (m_AI.GetAIData().m_bAllowGrid)
            grid = FindBestGrid(grid, out GridBestScore);
        if(spot != null && grid == null)
        {
            UnitCore target = m_AI.GetCurTarget();
            int index = 0;
            if (target)
            {
                index = FindCoverSpotOptionIndex(spot, target.GetPosition());
            }
            //Debug.Log("Spot: <color=#c0392b>" + spot.name +" : " + SpotBestScore.ToString("F2") + "</color>");
            m_AI.SetCurSpot(spot, index);
        }
        else if(spot == null && grid != null)
        {
            //Debug.Log("Grid: <color=#c0392b>" + grid.GetWorldNoisedPos() + " : " + GridBestScore.ToString("F2") + "</color>");
            m_AI.SetGrid(grid);
        }
        else if (spot != null && grid != null)
        {
            //Debug.Log("SpotGrid: <color=#c0392b>" + spot.name + " : " + SpotBestScore.ToString("F2") + " / " + grid.GetWorldNoisedPos() + " : " + GridBestScore.ToString("F2") + " / " + (GridBestScore * GameConstants.SpotOverGridScore).ToString("F2") + "</color>");
            if (SpotBestScore > GridBestScore * GameConstants.SpotOverGridScore)
            {
                //Debug.Log("ChooseSpot: <color=#c0392b>" + spot.name + " : " + SpotBestScore.ToString("F2") + " / " + grid.GetWorldNoisedPos() + " : " + GridBestScore.ToString("F2") + " / " + (GridBestScore * GameConstants.SpotOverGridScore).ToString("F2") + "</color>");
                UnitCore target = m_AI.GetCurTarget();
                int index = 0;
                if (target)
                {
                    index = FindCoverSpotOptionIndex(spot, target.GetPosition());
                }
                m_AI.SetCurSpot(spot, index);
            }
            else
            {
                //Debug.Log("ChooseGrid: <color=#c0392b>" + spot.name + " : " + SpotBestScore.ToString("F2") + " / " + grid.GetWorldNoisedPos() + " : " + GridBestScore.ToString("F2") + " / " + (GridBestScore * GameConstants.SpotOverGridScore).ToString("F2") + "</color>");

                m_AI.SetGrid(grid);
            }
        }
        if(spot == null && grid == null)
        {
            Debug.LogWarning($"{m_AI.GetUnitCore().transform.name}No grid");
        }
        //Debug.Assert(spot != null || grid != null, "No grid:" + m_AI.GetUnitCore().transform.name);
        if (m_AI.GetCurSpot() != null)
        {
            CoverSpot cur = m_AI.GetCurSpot();

            if (m_LastFinalWasSpot && cur == m_LastFinalSpot)
                m_LastFinalSpotRepeat++;
            else
                m_LastFinalSpotRepeat = 0;

            m_LastFinalSpot = cur;
            m_LastFinalWasSpot = true;

            // 切到 spot 时，grid 的连续复用计数重置（避免来回跳时累积错）
            m_LastFinalGridRepeat = 0;
        }
        else if (m_AI.GetGrid() != null)
        {
            GridDataRuntime cur = m_AI.GetGrid();

            if (!m_LastFinalWasSpot && cur == m_LastFinalGrid)
                m_LastFinalGridRepeat++;
            else
                m_LastFinalGridRepeat = 0;

            m_LastFinalGrid = cur;
            m_LastFinalWasSpot = false;

            // 切到 grid 时，spot 的连续复用计数重置
            m_LastFinalSpotRepeat = 0;
        }
        return true;
    }
    private int FindCoverSpotOptionIndex(CoverSpot coverSpot, Vector3 pos)
    {
        for (int i = 0; i < coverSpot.GetAttackOptionCount(); ++i)
        {
            Vector3 srcpos = coverSpot.GetAttackPos(i);
            bool b = Utility.CanSeeObject(srcpos, pos, float.PositiveInfinity);
            if (b)
            {
                return i;
            }
        }
        return 0;
    }
    public GridDataRuntime FindBestGrid(GridDataRuntime oldGrid, out float bestScore)
    {
        UnitCore target = m_AI.GetCurTarget();
        Vector3 defendDirection = Utility.PlaneDirection(m_TeamDefendDir);
        List<GridDataRuntime> candidateGrids = null;
        if (target != null)
        {
            defendDirection = Utility.PlaneDirectionAtoB3D(m_AI.GetUnitCore().transform.position, target.transform.position);
            candidateGrids = LevelMapGridManager.Instance.GetGridsWithinDistance(target.GetPosition(), m_AI.GetAIData().m_CombatPreferedDist * GameConstants.FindGridSpotIncrease);
        }
        else
        {
            candidateGrids = LevelMapGridManager.Instance.GetGridsWithinDistance(m_TeamDefendCenter, m_DefendRadius * GameConstants.FindGridSpotReduce);
        }
            // Get candidate spots within the specified radius
            //List<GridDataRuntime> candidateGrids = LevelMapGridManager.Instance.GetGridsWithinDistance(m_TeamDefendCenter, m_DefendRadius * GameConstants.FindGridSpotReduce);
            //List<GridDataRuntime> candidateGrids = LevelMapGridManager.Instance.GetGridsWithinDistance(target.GetPosition(), m_AI.GetAIData().m_CombatPreferedDist * GameConstants.FindGridSpotIncrease);
        GridSearchParams searchParams = new GridSearchParams();
        searchParams.m_Spotter = m_AI;
        searchParams.m_SpotterHeight = m_AI.GetUnitCore().GetLocalVisual().y;
        searchParams.m_bHaveTarget = target != null;
        searchParams.m_NoTargetDirection = defendDirection;
        searchParams.m_bHavePreferPosition = true;
        searchParams.m_PreferPosition = m_AI.GetUnitCore().transform.position; //m_PawnPosition;
        searchParams.m_OldGrid = (!m_LastFinalWasSpot ? m_LastFinalGrid : null);
        searchParams.m_OldGridRepeatCount = (!m_LastFinalWasSpot ? m_LastFinalGridRepeat : 0);
        if (searchParams.m_bHaveTarget)
        {
            searchParams.m_TargetPosition = target.transform.position;
            searchParams.m_TargetHeight = target.GetLocalCenter().y;
        }
        GridDataRuntime bestGrid = null;
        bestScore = float.MinValue;
        foreach (GridDataRuntime grid in candidateGrids)
        {
            float score = LevelMapGridManager.Instance.EvaluateGrid(grid, searchParams);
            if (score > bestScore)
            {
                bestScore = score;
                bestGrid = grid;
            }

        }
        if (bestGrid != null)
        {
            return bestGrid;
        }
        return null;
    }
    public CoverSpot FindBestSpot(CoverSpot oldSpot, out float bestScore)
    {
        UnitCore target = m_AI.GetCurTarget();
        Vector3 defendDirection = Utility.PlaneDirection(m_TeamDefendDir);
        /*
        List<CoverSpot> candidateSpots = null;
        if (target != null)
        {
            defendDirection = Utility.PlaneDirectionAtoB3D(m_AI.GetUnitCore().transform.position, target.transform.position);
            candidateSpots = LevelCoverSpotManager.Instance.GetSpotsWithinDistance(target.GetPosition(), m_AI.GetAIData().m_CombatPreferedDist * GameConstants.FindGridSpotIncrease);
        }
        else
        {
            candidateSpots = LevelCoverSpotManager.Instance.GetSpotsWithinDistance(m_TeamDefendCenter, m_DefendRadius * GameConstants.FindGridSpotReduce);
        }
        */
        // Defend 模式：候选点始终围绕防守中心，防止被“拉走”
        float searchRadius = m_DefendRadius * GameConstants.FindGridSpotReduce;
        // 你如果想允许小幅前压，可以在目标在“绳子范围内”时适度放大
        if (target != null)
        {
            float distTargetToDefend = Utility.PlaneDistance(target.GetPosition(), m_TeamDefendCenter);
            if (distTargetToDefend <= m_DefendRadius * 1.2f)
            {
                searchRadius = m_DefendRadius * 1.2f;
            }
        }
        List<CoverSpot> candidateSpots = LevelCoverSpotManager.Instance.GetSpotsWithinDistance(m_TeamDefendCenter, searchRadius);


        SpotSearchParams searchParams = new SpotSearchParams();
        searchParams.m_Spotter = m_AI;
        searchParams.m_SpotterHeight = m_AI.GetUnitCore().GetLocalVisual().y;
        searchParams.m_bHaveTarget = target != null;
        searchParams.m_NoTargetDirection = defendDirection;

        searchParams.m_bHavePreferPosition = true;
        searchParams.m_PreferPosition = m_PawnPosition;
        searchParams.m_OldSpot = (m_LastFinalWasSpot ? m_LastFinalSpot : null);
        searchParams.m_OldSpotRepeatCount = (m_LastFinalWasSpot ? m_LastFinalSpotRepeat : 0);
        if (searchParams.m_bHaveTarget)
        {
            searchParams.m_TargetPosition = target.transform.position;
            searchParams.m_TargetHeight = target.GetLocalCenter().y;
        }

        CoverSpot bestSpot = null;
        bestScore = float.MinValue;

        foreach (CoverSpot spot in candidateSpots)
        {
            float score = LevelCoverSpotManager.Instance.EvaluateSpot(spot, searchParams);
            if (score > bestScore)
            {
                bestScore = score;
                bestSpot = spot;
            }
        }
        if (bestSpot != null)
        {
            
            return bestSpot;
        }
        return null;
    }
}