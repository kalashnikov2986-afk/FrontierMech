using System;
using System.Collections.Generic;
using UnityEditor.Localization.Plugins.XLIFF.V20;
using UnityEngine;
//-----------------------------------
// LevelUnitManager (重构版)
// - 单位注册/查询/空间网格索引（轻量）
// - 阵营索引（HashSet，O(1) 包含/删除）
// - 与对象池/列车子系统/塔位/游离机甲等保持兼容
// - 事件：单位创建/死亡、控制切换前后
//-----------------------------------
public partial class LevelUnitManager : MonoBehaviour
{
    public static LevelUnitManager Instance { get; private set; }
    private const int GridSize = 10; // XZ 平面网格大小（可按场景参数微调）

    //-----------------------------------
    // 数据容器
    //-----------------------------------
    // 空间网格（XZ）
    private readonly Dictionary<Vector2Int, HashSet<UnitCore>> m_Grid = new Dictionary<Vector2Int, HashSet<UnitCore>>();
    // 阵营 -> 单位集合（HashSet 保证唯一、快速删除）
    private readonly Dictionary<GameConstants.Side, HashSet<UnitCore>> m_UnitsBySide = new Dictionary<GameConstants.Side, HashSet<UnitCore>>();
    // 全量集合（便于快速遍历/调试）
    private readonly HashSet<UnitCore> m_AllUnits = new HashSet<UnitCore>();
    //所有单位根节点
    [SerializeField] private Transform m_UnitRootNode;
    // 塔与游离机甲(保持兼容)
    private readonly List<UnitCore> m_TrainTurrets = new List<UnitCore>(capacity: 6);//可以控制的炮塔
    private UnitCore m_WanderMech;//可以控制的游离机甲
    private UnitCore m_HoverTrain;//列车
    private UnitCore m_PlayerPilot;//玩家的Pilot(人型)
    private UnitCore m_CurrentControlledUnit;
    // 生成计数（保留）
    public static int m_SpawnCount = 0;

    //-----------------------------------
    // 事件
    //-----------------------------------
    public event Action<UnitCore> m_OnUnitCreated;        // 单位完成注册
    public event Action<UnitCore> m_OnPreUnitDead;           // 单位被移除（死亡/反注册）
    public event Action<UnitCore> m_OnUnitDead;           // 单位被移除（死亡/反注册）
    public event Action<UnitCore> m_OnPreEnterVehicle; // (from, to)
    public event Action<UnitCore> m_OnPostEnterVehicle;            // (newControlled)

    public event Action<UnitCore> m_OnPreExitVehicle; // (from, to)
    public event Action<UnitCore> m_OnPostExitVehicle;            // (newControlled)

    public event Action<DamageInfo, float, float> m_OnMechDamage;
    public event Action m_OnMechDown;
    public event Action<DamageInfo, float, float> m_OnTrainDamage;
    public event Action m_OnTrainDown;

    //-----------------------------------
    // Unity 生命周期
    //-----------------------------------
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            Initialize();
        }
        else
        {
            Instance.Initialize();
        }
    }

    //-----------------------------------
    // 初始化
    //-----------------------------------
    protected void Initialize()
    {
        m_Grid.Clear();
        m_AllUnits.Clear();
        m_UnitsBySide.Clear();
        m_TrainTurrets.Clear();
        for (int i = 0; i < 6; i++)
        {
            m_TrainTurrets.Add(null);
        }
        m_SpawnCount = 0;
        m_PlayerPilot = null;
        m_WanderMech = null;
        m_HoverTrain = null;
        m_CurrentControlledUnit = null;

        // 初始化阵营索引
        foreach (GameConstants.Side s in Enum.GetValues(typeof(GameConstants.Side)))
        {
            if (s == GameConstants.Side.None || s == GameConstants.Side.All) continue; // 跳过特殊组合
            m_UnitsBySide[s] = new HashSet<UnitCore>();
        }
    }

    //-----------------------------------
    // 外部：塔与游离机甲（兼容保留）
    //-----------------------------------
    public UnitCore GetPlayerPilot() { return m_PlayerPilot; }

    public void SetPlayerPilot(UnitCore pilot){m_PlayerPilot = pilot;}

    public void SetWanderMech(UnitCore uc) { m_WanderMech = uc; }
    public UnitCore GetWanderMech() { return m_WanderMech; }
    public UnitCore GetHoverTrain(){ return m_HoverTrain; }
    public void SetHoverTrain(UnitCore uc) { m_HoverTrain = uc; }
    public UnitCore GetCurrentControl() { return m_CurrentControlledUnit; }
    public void SetTurret(int index, UnitCore uc)
    {
        if (index >= 0 && index < m_TrainTurrets.Count)
        {
            m_TrainTurrets[index] = uc;
        }
    }
    public List<UnitCore> GetTurrets() { return m_TrainTurrets; }
    public UnitCore GetTurret(int index)
    {
        if (index >= 0 && index < m_TrainTurrets.Count) return m_TrainTurrets[index];
        return null;
    }

    public Transform GetRootNode() { return m_UnitRootNode; }

    //-----------------------------------
    // 单位注册与反注册
    //-----------------------------------
    public void RegisterUnit(UnitCore unit)
    {
        if (unit == null) return;
        if (unit.GetBasicSystem().IsDead()) return; // 已死亡不入库（避免脏数据）
        // 加入全量
        m_AllUnits.Add(unit);
        // 阵营索引
        GameConstants.Side side = unit.GetBasicSystem().GetSide();
        if (!m_UnitsBySide.TryGetValue(side, out HashSet<UnitCore> set))
        {
            set = new HashSet<UnitCore>();
            m_UnitsBySide[side] = set;
        }
        set.Add(unit);
        // 广播创建
        try { m_OnUnitCreated?.Invoke(unit); }
        catch (Exception e) { Debug.LogError("OnUnitCreated callback exception: " + e); }
        // 空间网格
        Vector2Int cell = GetCell(unit.transform.position);
        HashSet<UnitCore> bucket;
        if (!m_Grid.TryGetValue(cell, out bucket))
        {
            bucket = new HashSet<UnitCore>();
            m_Grid[cell] = bucket;
        }
        bucket.Add(unit);
        unit.CurrentCell = cell;
    }
    public void UnregisterUnit(UnitCore unit)
    {
        if (unit == null) return;
        // 全量
        m_AllUnits.Remove(unit);
        // 阵营索引
        GameConstants.Side sideInt = unit.GetBasicSystem().GetSide();
        if (m_UnitsBySide.TryGetValue(sideInt, out HashSet<UnitCore> set))
        {
            set.Remove(unit);
        }
        try { m_OnUnitDead?.Invoke(unit); }
        catch (Exception e) { Debug.LogError("OnUnitDead callback exception: " + e); }
        // 空间网格
        if (unit.CurrentCell.HasValue)
        {
            Vector2Int cc = unit.CurrentCell.Value;
            HashSet<UnitCore> bucket;
            if (m_Grid.TryGetValue(cc, out bucket))
            {
                bucket.Remove(unit);
            }
        }
    }

    //-----------------------------------
    // 位置更新（更高效：仅迁移网格桶）
    //-----------------------------------
    public void UpdateUnitPosition(UnitCore unit, Vector3 newPosition)
    {
        if (unit == null) return;

        Vector2Int newCell = GetCell(newPosition);
        if (unit.CurrentCell.HasValue && unit.CurrentCell.Value == newCell)
        {
            unit.transform.position = newPosition;
            return;
        }

        // 从旧桶移除
        if (unit.CurrentCell.HasValue)
        {
            HashSet<UnitCore> oldBucket;
            if (m_Grid.TryGetValue(unit.CurrentCell.Value, out oldBucket))
            {
                oldBucket.Remove(unit);
            }
        }

        // 加入新桶
        HashSet<UnitCore> newBucket;
        if (!m_Grid.TryGetValue(newCell, out newBucket))
        {
            newBucket = new HashSet<UnitCore>();
            m_Grid[newCell] = newBucket;
        }
        newBucket.Add(unit);

        unit.CurrentCell = newCell;
        unit.transform.position = newPosition;
    }

    //-----------------------------------
    // 查询：按阵营/范围/活动
    //-----------------------------------
    public List<UnitCore> GetUnitsBySide(GameConstants.Side sideMask)
    {
        List<UnitCore> result = new List<UnitCore>();
        foreach (KeyValuePair<GameConstants.Side, HashSet<UnitCore>> kvp in m_UnitsBySide)
        {
            if ((sideMask & kvp.Key) != 0)
            {
                result.AddRange(kvp.Value);
            }
        }
        return result;
    }
    public List<UnitCore> GetAllUnits()
    {
        return new List<UnitCore>(m_AllUnits);
    }
    public List<UnitCore> GetUnitCoreBySideWithinDistance(GameConstants.Side sideMask, Vector3 position, float distance)
    {
        List<UnitCore> found = new List<UnitCore>();
        Vector2Int cell = GetCell(position);
        int cellRadius = Mathf.CeilToInt(distance / GridSize);

        for (int x = -cellRadius; x <= cellRadius; x++)
        {
            for (int y = -cellRadius; y <= cellRadius; y++)
            {
                Vector2Int check = cell + new Vector2Int(x, y);
                if (!m_Grid.TryGetValue(check, out var bucket)) continue;

                foreach (UnitCore u in bucket)
                {
                    if (u == null) continue;
                    if ((sideMask & u.GetBasicSystem().GetSide()) == 0) continue; // 不匹配
                    if (Vector3.Distance(position, u.transform.position) <= distance)
                        found.Add(u);
                }
            }
        }
        return found;
    }
    public HashSet<AITeam> GetTeamBySideWithinDistance(GameConstants.Side sideMask, Vector3 position, float distance)
    {
        List<UnitCore> units = GetUnitCoreBySideWithinDistance(sideMask, position, distance);
        HashSet<AITeam> allTeams = new HashSet<AITeam>();
        for (int k = 0; k < units.Count; ++k)
        {
            AITeam team = units[k].GetPawnAISystem().GetTeam();
            allTeams.Add(team);
        }
        return allTeams;
    }

    public void OnPreEnterVehicle(UnitCore target)
    {
        m_OnPreEnterVehicle?.Invoke(target);
    }
    public void OnPostEnterVehicle(UnitCore target)
    {
        m_OnPostEnterVehicle?.Invoke(target);
    }
    public void OnPreExitVehicle(UnitCore target)
    {
        m_OnPreExitVehicle?.Invoke(target);
    }
    public void OnPostExitVehicle(UnitCore target)
    {
        m_OnPostExitVehicle?.Invoke(target);
    }
    public void SetCurrentControl(UnitCore target)
    {
        m_CurrentControlledUnit = target;
    }
    public void DestroyAllUnit()
    {
        HashSet<UnitCore> toDestroy = new HashSet<UnitCore>(m_AllUnits);
        foreach (UnitCore unit in toDestroy)
        {
            if(unit != m_HoverTrain && unit != m_WanderMech && unit != m_PlayerPilot && !m_TrainTurrets.Contains(unit))
            {
                unit.GetBasicSystem().Dead(false, true);
            }
        }
    }
    /*
    //切换受控单位（Pilot 本体 / 载具 / 其他可控单位）
    public bool SetCurrentControl(UnitCore target)
    {
        if (target == null) return false;
        if (m_PlayerPilot == null) return false;
        if (target == m_CurrentControlledUnit) return true;

        // 切换前事件
        try { OnBeforePlayerControlSwitch?.Invoke(m_CurrentControlledUnit, target); }
        catch (Exception e) { Debug.LogError("OnBeforePlayerControlSwitch exception: " + e); }
        bool success = true;
        if (m_CurrentControlledUnit.GetUnitCoreType() == GameConstants.UnitCoreType.UnitCorePilot && target.GetUnitCoreType() != GameConstants.UnitCoreType.UnitCorePilot)
        {
            GetPlayerPilot().GetPilotSystem().TryEnter(target);
        }
        else if (m_CurrentControlledUnit.GetUnitCoreType() != GameConstants.UnitCoreType.UnitCorePilot && target.GetUnitCoreType() == GameConstants.UnitCoreType.UnitCorePilot)
        {
            GetPlayerPilot().GetPilotSystem().TryExit();
        }
        else
        {
            GetPlayerPilot().GetPilotSystem().TryExit();
            GetPlayerPilot().GetPilotSystem().TryEnter(target);
        }
        m_CurrentControlledUnit = target;
        // 切换后事件
        try { OnAfterPlayerControlSwitch?.Invoke(m_CurrentControlledUnit); }
        catch (Exception e) { Debug.LogError("OnAfterPlayerControlSwitch exception: " + e); }

        return success;
    }
    */
        //-----------------------------------
        // 工厂：生成单位（与对象池兼容）
        //-----------------------------------
    public UnitCore SpawnUnit(GameObject prefab, Vector3 pos, Quaternion rot, GameConstants.Side side)
    {
        GenericObjectHandle handle = GenericPoolingManager.Instance.GetItem(GenericPoolingManager.GenericType.Unit, prefab.name);
        
        bool createdFromPool = handle != null;
        GameObject unitObj = null;
        if (!createdFromPool)
        {
            unitObj = Instantiate(prefab, pos, rot);
        }
        else
        {
            unitObj = handle.gameObject;
            unitObj.transform.SetPositionAndRotation(pos, rot);
            unitObj.SetActive(true);
        }

        m_SpawnCount++;

        UnitCore uc = unitObj.GetComponent<UnitCore>();
        if (m_UnitRootNode != null) uc.transform.SetParent(m_UnitRootNode, worldPositionStays: true);

        // 交由 UnitCore 完成初始化（含注册回调）
        uc.Initialize(side); // 内部会调用 LevelUnitManager.RegisterUnit(...)
        return uc;
    }

    //-----------------------------------
    // 私有：网格坐标
    //-----------------------------------
    private Vector2Int GetCell(Vector3 position)
    {
        int x = Mathf.FloorToInt(position.x / GridSize);
        int y = Mathf.FloorToInt(position.z / GridSize); // XZ 平面
        return new Vector2Int(x, y);
    }
    public void OnPreUnitDead(UnitCore unitCore)
    {
        m_OnPreUnitDead?.Invoke(unitCore);
        
    }
    public void OnMechDown()
    {
        m_OnMechDown?.Invoke();
    }
    public void OnMechDamage(DamageInfo dmgInfo, float dmgToHP, float dmgToShield)
    {
        m_OnMechDamage?.Invoke(dmgInfo, dmgToHP, dmgToShield);
    }

    public void OnTrainDamage(DamageInfo dmgInfo, float dmgToHP, float dmgToShield)
    {
        m_OnTrainDamage?.Invoke(dmgInfo, dmgToHP, dmgToShield);
    }

    public void OnTrainDown()
    {
        m_OnTrainDown?.Invoke();
    }
}