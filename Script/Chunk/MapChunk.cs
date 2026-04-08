using FluffyUnderware.Curvy;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
//世界方向枚举（固定为世界坐标系的 4 个朝向）
public enum CardinalDir { North, East, South, West }
public enum ChunkStaticType { Static, Connection }
//Chunk 锚点（包含位置与方向信息）
[Serializable]
public struct ChunkSocket
{
    public Transform m_Point;       // 位置锚点
    public CardinalDir m_Direction; // 朝向
    public CurvySpline m_Spline;     // 可选的轨迹（如果有的话）

    public Quaternion GetDirectionRotation()
    {
        return GetRotationByDirection(m_Direction);
    }

    public static Quaternion GetRotationByDirection(CardinalDir direction)
    {
        if (direction == CardinalDir.North)
        {
            return Quaternion.Euler(0.0f, 0.0f, 0.0f);
        }
        else if (direction == CardinalDir.East)
        {
            return Quaternion.Euler(0.0f, 90.0f, 0.0f);
        }
        else if (direction == CardinalDir.South)
        {
            return Quaternion.Euler(0.0f, 180.0f, 0.0f);
        }
        else
        {
            return Quaternion.Euler(0.0f, 270.0f, 0.0f);
        }
    }
}

public partial class MapChunk : MonoBehaviour
{
    public ChunkStaticType m_ChunkStaticType = ChunkStaticType.Static;
    public Vector2 m_GridChunkSize = new Vector2(1024.0f, 1024.0f); // 地图块大小（单位：米）
    [Header("Entrances (驶入点，带方向)")]
    public ChunkSocket m_Entrance;

    [Header("Exits (驶出点，带方向)")]
    public ChunkSocket m_Exit;

    [Header("导航点集合 (格子数据)")]
    public GridDataCollection m_GridDataCollection;

    [Header("可行走性测试点集合")]
    public List<Transform> m_WalkableTestPts;

    [Header("Loot节点")]
    
    [Header("TeamSpawn节点")]
    
    [Header("前一个和下一个块")]
    public MapChunk m_PreviousChunk;  //上一个块（连接到当前块之前的块）
    public MapChunk m_NextChunk;      //下一个块（连接到当前块之后的块）
    [Header("Markers")]
    public List<ChunkPointMarker> m_Markers;//关卡任务数据列表
    [SerializeField]
    private Transform m_MarkerNode;//关卡任务数据列表父节点
    public List<ChunkTrigger> m_Triggers;//地图逻辑载触发器列表
    private int m_ChunkIndex;//地图块索引
    public CurvySpline m_Spline;//地图块内的主轨迹
    public float m_SplineLength;
    public Transform m_TaskTriggerNode;
    [SerializeField]
    private GameObject m_ElementSurface;    //元素表面对象（TVE）
    //Loot
    [SerializeField]
    private Transform m_LootNode;//Loot生成父节点
    [SerializeField]
    private Transform m_LootReigionNode;//所有Loot数据的父节点
    private List<LootSpawnRegion> m_LootSpawnRegions;//本块内的Loot生成区域列表
    //敌人
    [SerializeField]
    private Transform m_LevelSpawnRegionNode;//敌人生成数据父节点
    private List<LevelSpawnRegion> m_LevelSpawnRegions;//本块内的敌人生成区域列表

    //矿物
    [SerializeField]
    private Transform m_CrystalSeederNode;//矿物播撒器
    private List<CrystalSeeder> m_CrystalSeeders;//

    //场景
    [NonSerialized]
    private AsyncOperationHandle<SceneInstance> m_SceneHandle;
    public Vector2Int m_GridOffset;//chunk整体偏移用来保证Grid的Noise随机偏移是以0,0点为基准的
    [SerializeField]
    private GameObject m_MainRoadEndWaypoint;
    private void Awake() 
    {
        SetMainRoadEndWaypointVisible(false);
    }
    public Vector2Int GridDataCellCount()
    {
        return new Vector2Int((int)(m_GridChunkSize.x / GameConstants.m_GridDataCellSize), (int)(m_GridChunkSize.y / GameConstants.m_GridDataCellSize));
    }
    // 入口/出口查询接口
    public ChunkSocket GetEntrance() { return m_Entrance; }
    public ChunkSocket GetExit() { return m_Exit; }
 
    public void SetOffset(Vector3 offset)
    {
        transform.position += offset;
        m_GridOffset.x = (int)Math.Round(transform.position.x / GameConstants.m_GridDataCellSize);
        m_GridOffset.y = (int)Math.Round(transform.position.z / GameConstants.m_GridDataCellSize);
    }

    public Transform GetMarkerParent() { return m_MarkerNode; }
    public void InitializeChunk()
    {
        for(int i = 0; i < m_Triggers.Count;i++)
        {
            m_Triggers[i].gameObject.SetActive(true);
        }
        //TVE的小问题，需要关闭后再打开才能刷新
        if (m_ElementSurface)
        {
            m_ElementSurface.SetActive(false);
            m_ElementSurface.SetActive(true);
        }
        //计算生成区域的Loot实例
        if (m_LootReigionNode)
        {
            m_LootSpawnRegions = new List<LootSpawnRegion>(m_LootReigionNode.GetComponentsInChildren<LootSpawnRegion>());

            LevelCombatLevelManager.Instance.m_LevelCombatLootSpawner.SetRaidSeed(Utility.GenerateSeedFromGuid());
            LevelCombatLevelManager.Instance.m_LevelCombatLootSpawner.SpawnAllRegions(m_LootSpawnRegions, m_LootNode);
        }
        if (m_CrystalSeederNode != null)
        {
            m_CrystalSeeders = new List<CrystalSeeder>(
                m_CrystalSeederNode.GetComponentsInChildren<CrystalSeeder>(true));
        }
        else
        {
            m_CrystalSeeders = new List<CrystalSeeder>();
        }

        //计算生成区域的敌人数据(还未实例化敌人，需要玩家或列车进入相应的Trigger)
        //if (m_LevelSpawnRegionNode)
        //{
        //    m_LevelSpawnRegions = new List<LevelSpawnRegion>(m_LevelSpawnRegionNode.GetComponentsInChildren<LevelSpawnRegion>());
//
        //    LevelCombatLevelManager.Instance.m_LevelCombatLootSpawner.SetRaidSeed(Utility.GenerateSeedFromGuid());
        //    LevelCombatLevelManager.Instance.m_LevelCombatLootSpawner.SpawnAllRegions(m_LootSpawnRegions, m_LootNode);
        //}
        if(m_LevelSpawnRegions != null)
        {
            GameMain.Instance.StartDelayedTimeCall(2.0f,
                () => { LevelSpawnManager.Instance.PreallocateRegionSchedules(1234, m_LevelSpawnRegions); });
        }
            
    }
    public void DeinitializeChunk() { }
    private void Update() { }

    // ----------------------------------------
    // 工具函数：计算格子世界坐标（带噪声）
    // ----------------------------------------
    public Vector3 GetWorldWithNoiseByWorldGrid(Vector2Int worldGrid, float height)
    {
        return LevelMapGridManager.GetWorldWithNoiseByWorldGrid(this, worldGrid, height);
    }
    public MapChunk GetPreviousChunk() { return m_PreviousChunk; }
    public MapChunk GetNextChunk() { return m_NextChunk; }
    public void SetChunkIndex(int index) { m_ChunkIndex = index; }
    public int GetChunkIndex() { return m_ChunkIndex; }

    public void SetMainRoadEndWaypointVisible(bool visible)
    {
        if (m_MainRoadEndWaypoint == null)
        {
            return;
        }

        if (m_MainRoadEndWaypoint.activeSelf == visible)
        {
            return;
        }

        m_MainRoadEndWaypoint.SetActive(visible);
    }

    public bool HasMainRoadEndWaypoint()
    {
        return m_MainRoadEndWaypoint != null;
    }

    // 这里假设 chunk 原点是左下角/起始角。
    // 如果你的 chunk pivot 在中心，需要把判断改成中心包围盒。
    public bool ContainsWorldPosXZ(Vector3 worldPos)
    {
        Vector3 localPos = worldPos - transform.position;

        if (localPos.x < 0.0f || localPos.z < 0.0f)
        {
            return false;
        }

        if (localPos.x > m_GridChunkSize.x || localPos.z > m_GridChunkSize.y)
        {
            return false;
        }

        return true;
    }
    public List<CrystalSeeder> GetCrystalSeeders()
    {
        return m_CrystalSeeders;
    }
}
