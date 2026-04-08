using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// 运行时刷怪意图
//-----------------------------------
public enum SpawnIntent
{
    FrontPressure = 0, // 正面压力
    Ambush = 1,        // 近距离伏击
    Flank = 2,         // 侧翼切入
}

//-----------------------------------
// 运行时路径目标
//-----------------------------------
public enum SpawnTargetType
{
    Mech = 0,
    Train = 1,
}

//-----------------------------------
// 运行时查询参数
//-----------------------------------
public class SpawnPointQuery
{
    public SpawnIntent m_Intent = SpawnIntent.FrontPressure;
    public SpawnThreatKind m_ThreatKind;
    public Vector3 m_Origin = Vector3.zero;      // 查询中心 / AAS 中心
    public Vector3 m_PathTarget = Vector3.zero;  // 路径目标
    public Vector3 m_Forward = Vector3.forward;  // 参考前向

    public int m_CellRange = 1;

    public float m_MinWorldDistance = 10.0f;
    public float m_MaxWorldDistance = 120.0f;

    public float m_MinPathDistance = 15.0f;
    public float m_MaxPathDistance = 140.0f;
    public float m_MaxDetourRatio = 2.25f;

    public float m_CooldownSeconds = 12.0f;
    public float m_EyeHeight = 1.6f;
    public float m_NavSampleDistance = 1.5f;

    public bool m_RequireHidden = true;

    public int m_AreaMask = UnityEngine.AI.NavMesh.AllAreas;
    public LayerMask m_ObstacleMask;

    public readonly List<Vector3> m_ObserverPositions = new List<Vector3>(4);

    public void ClearObservers()
    {
        m_ObserverPositions.Clear();
    }
}