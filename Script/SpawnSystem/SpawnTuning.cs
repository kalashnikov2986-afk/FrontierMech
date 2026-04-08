using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// 威胁类型
//-----------------------------------
public enum SpawnThreatKind
{
    Wanderers = 0,
    Mobs = 1,
    Specials = 2,
}

//-----------------------------------
// 单个意图的运行时调参
//-----------------------------------
public class SpawnIntentRuntimeTuning
{
    [HideInInspector]
    public SpawnIntent m_Intent = SpawnIntent.FrontPressure;

    [Range(0.0f, 10.0f)]
    public float m_Weight = 1.0f;

    public SpawnTargetType m_TargetType = SpawnTargetType.Mech;

    [Header("AAS Query")]
    public int m_CellRange = 2;
    public int m_ExpandCellRange = 4;

    [Header("Distance")]
    public Vector2 m_WorldDistanceRange = new Vector2(15.0f, 120.0f);
    public Vector2 m_PathDistanceRange = new Vector2(20.0f, 140.0f);
    public float m_MaxDetourRatio = 2.25f;

    [Header("Rules")]
    public float m_CooldownSeconds = 15.0f;
    public bool m_RequireHidden = true;
}

//-----------------------------------
// 单个威胁类型的运行时调参
// - 三类威胁各自独立：Wanderers / Mobs / Specials
//-----------------------------------
[Serializable]
public class SpawnThreatRuntimeTuning
{
    [System.NonSerialized]
    public SpawnThreatKind m_ThreatKind = SpawnThreatKind.Wanderers;

    [Range(0.0f, 10.0f)]
    [System.NonSerialized]
    public float m_Weight = 1.0f;

    [Header("Population")]
    [System.NonSerialized]
    public int m_MaxAliveTeams = 2;
    [System.NonSerialized]
    public float m_MinReuseDelaySeconds = 4.0f;

    [Header("Pressure Preference")]
    [System.NonSerialized]
    public Vector2 m_PreferredPressureRange = new Vector2(0.0f, 100.0f);
    [System.NonSerialized]
    public float m_PressureFadeWidth = 15.0f;

    [Header("Intent Mix")]
    [System.NonSerialized]
    public float m_FrontIntentScale = 1.0f;
    [System.NonSerialized]
    public float m_AmbushIntentScale = 0.0f;
    [System.NonSerialized]
    public float m_FlankIntentScale = 0.0f;

    [Header("Spawn Data Override")]
    public DataAssetTeamGroup m_TeamDataGroupOverride;

    [Header("Feedback")]
    [System.NonSerialized]
    public float m_SpawnSuccessPressureImpulse = 4.0f;
}

//-----------------------------------
// 独立事件定时器调参
// - 给 Mob / Special Slot 使用
//-----------------------------------
public class SpawnIndependentTimerTuning
{
    [Header("Initial Delay")]
    public Vector2 m_InitialDelayRange = new Vector2(8.0f, 16.0f);

    [Header("Loop Interval")]
    public Vector2 m_IntervalRange = new Vector2(20.0f, 40.0f);

    [Header("Retry")]
    public Vector2 m_FailRetryRange = new Vector2(1.5f, 3.0f);
}

public class SpecialSpawnSlotRuntime
{
    public int m_SlotIndex = 0;
    public float m_NextReadyTime = 0.0f;

    // 这个 slot 是否已经发起了生成请求，等待回调
    public bool m_IsPendingSpawn = false;

    // 这个 slot 当前是否被一个存活中的 special 占用
    public bool m_IsOccupied = false;

    // 当前占用这个 slot 的队伍
    public AITeam m_ActiveTeam = null;
}

public class SpawnedThreatTeamRuntime
{
    public SpawnThreatKind m_ThreatKind;
    public SpawnIntent m_Intent;
    public AITeam m_Team;
    public Vector3 m_SpawnPos;
    public float m_SpawnTime;

    // 只有 Specials 会用到，其他 threat 保持 -1
    public int m_SpecialSlotIndex = -1;
}