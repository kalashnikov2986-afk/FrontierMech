using System.Collections.Generic;
using UnityEngine;

public enum CrystalSeederType
{
    Roadside = 0,      // 列车道路附近
    OpenField = 1,     // 空旷场地
    NearObstacle = 2,  // 距离障碍稍近
}

//-----------------------------------
// 随机水晶播种器
//-----------------------------------
public class CrystalSeeder : MonoBehaviour, IStaticSpatialObject
{
    private bool m_bApplicationQuitting = false;

    private void OnApplicationQuit()
    {
        m_bApplicationQuitting = true;
    }

    //-----------------------------------
    // 运行时记录
    //-----------------------------------
    private class CrystalSpawnRecord
    {
        public Vector3 m_Position;
        public Vector3 m_Normal;
        public int m_Level;

        public bool m_bCreatedOnce;
        public bool m_bCollected;

        public GenericObjectHandle m_RuntimeHandle;
    }

    [Header("Spatial Settings")]
    [SerializeField]
    private bool m_bRegisterOnEnable = true;

    public Vector2Int? CurrentCell { get; set; }

    [Header("基础参数")]
    [Tooltip("播种圆的半径（以组件物体为圆心）")]
    public float m_Radius = 25f;

    [Tooltip("随机数量下限（包含）")]
    public int m_MinCount = 8;

    [Tooltip("随机数量上限（包含）")]
    public int m_MaxCount = 16;

    [Header("分布比例（会自动归一化）")]
    [Range(0f, 1f)] public float m_RateLv3 = 0.6f;
    [Range(0f, 1f)] public float m_RateLv2 = 0.3f;
    [Range(0f, 1f)] public float m_RateLv1 = 0.1f;

    [Tooltip("用于贴地 Raycast 的层（地形/地面/障碍等）")]
    public LayerMask m_GroundLayers;

    [Tooltip("实例化时的额外高度偏移（避免与地表 Z-fighting）")]
    public float m_HeightOffset = 0.02f;

    [Header("贴地参数")]
    [Tooltip("从上往下发射射线的起始高度")]
    public float m_RaycastStartHeight = 200f;

    [Tooltip("最大允许坡度（命中法线相对世界 Up 的夹角，度）")]
    [Range(0f, 180f)]
    public float m_MaxSlopeAngle = 60f;

    [Header("随机分布")]
    [Tooltip("最小彼此间距（可选）。<=0 表示不检查间距")]
    public float m_MinSpacing = 0f;

    [Tooltip("为满足最小间距的最大尝试次数")]
    public int m_MaxTriesPerCrystal = 8;

    [SerializeField]
    private bool m_SeedOnStart = false;

    private readonly List<CrystalSpawnRecord> m_RecordList = new List<CrystalSpawnRecord>();
    private bool m_bRecordBuilt = false;

    [Header("Runtime Selection")]
    [SerializeField]
    private float m_SelectionWeight = 1.0f;
    private bool m_bSelectedForRuntime = true;
    //-----------------------------------
    // 烘焙类型
    //-----------------------------------
    [SerializeField]
    private CrystalSeederType m_SeederType = CrystalSeederType.Roadside;

    //-----------------------------------
    // Unity
    //-----------------------------------
    /*
    protected void OnEnable()
    {
        if (m_bRegisterOnEnable)
        {
            if (CrystalSeederManager.Instance != null)
            {
                CrystalSeederManager.Instance.RegisterSeeder(this);
            }
            else
            {
                Debug.LogWarning(name + " not found CrystalSeederManager.");
            }
        }
    }

    protected void OnDisable()
    {
        RecycleUncollectedSpawned();

        if (CrystalSeederManager.Instance != null)
        {
            CrystalSeederManager.Instance.UnregisterSeeder(this);
        }

        CurrentCell = null;
    }
    */
    protected void OnDisable()
    {
        if (!m_bApplicationQuitting)
        {
            RecycleUncollectedSpawned();
        }
        CurrentCell = null;
    }
    protected void Start()
    {
        if (m_SeedOnStart)
        {
            SeedNow();
        }
    }

    //-----------------------------------
    // IStaticSpatialObject
    //-----------------------------------
    public Vector3 GetSpatialPosition()
    {
        return transform.position;
    }

    public float GetQueryRadius()
    {
        return Mathf.Max(0.0f, m_Radius);
    }

    //-----------------------------------
    // 对外API：外部改位置后刷新格子
    //-----------------------------------
    public void RefreshSpatialPosition()
    {
        if (CrystalSeederManager.Instance != null)
        {
            CrystalSeederManager.Instance.RefreshSeederPosition(this);
        }
    }

    //-----------------------------------
    // 对外API：立即生成未采集水晶
    // - 第一次调用时先建立记录
    // - 后续只重建未采集且当前未生成的
    //-----------------------------------
    public List<CollectableItemBase> SeedNow()
    {
        if (!m_bRecordBuilt)
        {
            BuildSeedRecords();
        }

        return SpawnUncollectedRecords();
    }

    //-----------------------------------
    // 对外API：重建记录（会回收当前未采集实例）
    //-----------------------------------
    public void RebuildSeedRecords()
    {
        RecycleUncollectedSpawned();
        m_RecordList.Clear();
        m_bRecordBuilt = false;
        BuildSeedRecords();
    }

    //-----------------------------------
    // 对外API：回收当前未采集且已生成的实例
    //-----------------------------------
    public void RecycleUncollectedSpawned()
    {
        for (int i = 0; i < m_RecordList.Count; i++)
        {
            CrystalSpawnRecord record = m_RecordList[i];
            if (record == null)
                continue;

            if (record.m_bCollected)
                continue;

            if (record.m_RuntimeHandle == null)
                continue;

            CollectableItemShatter shatter = record.m_RuntimeHandle.GetComponent<CollectableItemShatter>();
            if (shatter != null)
            {
                shatter.ClearSeederRuntime();
            }

            GenericPoolingManager.Instance.RecycleItem(record.m_RuntimeHandle);
            record.m_RuntimeHandle = null;
        }
    }

    //-----------------------------------
    // 对外API：供运行时对象回写“已采集”
    //-----------------------------------
    public void NotifyCrystalCollected(int recordIndex, GenericObjectHandle runtimeHandle)
    {
        if (recordIndex < 0 || recordIndex >= m_RecordList.Count)
            return;

        CrystalSpawnRecord record = m_RecordList[recordIndex];
        if (record == null)
            return;

        if (record.m_bCollected)
            return;

        record.m_bCollected = true;
        record.m_RuntimeHandle = null;
    }

    //-----------------------------------
    // 对外API：调试统计
    //-----------------------------------
    public int GetTotalRecordCount()
    {
        return m_RecordList.Count;
    }

    public int GetCollectedCount()
    {
        int count = 0;

        for (int i = 0; i < m_RecordList.Count; i++)
        {
            if (m_RecordList[i].m_bCollected)
            {
                count++;
            }
        }

        return count;
    }

    public int GetSpawnedCount()
    {
        int count = 0;

        for (int i = 0; i < m_RecordList.Count; i++)
        {
            if (m_RecordList[i].m_RuntimeHandle != null)
            {
                count++;
            }
        }

        return count;
    }

    public int GetRecycledUncollectedCount()
    {
        int count = 0;

        for (int i = 0; i < m_RecordList.Count; i++)
        {
            CrystalSpawnRecord record = m_RecordList[i];
            if (record.m_bCreatedOnce && !record.m_bCollected && record.m_RuntimeHandle == null)
            {
                count++;
            }
        }

        return count;
    }

    //-----------------------------------
    // 建立记录（只做一次）
    //-----------------------------------
    private void BuildSeedRecords()
    {
        CrystalSeederManager manager = CrystalSeederManager.Instance;
        if (manager == null)
        {
            Debug.LogWarning("[CrystalSeeder] CrystalSeederManager is null.");
            return;
        }

        float w1;
        float w2;
        float w3;
        bool valid = BuildLevelWeights(manager, out w1, out w2, out w3);
        if (!valid)
        {
            Debug.LogWarning("[CrystalSeeder] 未指定任意水晶池资源，无法播种。");
            return;
        }

        int targetCount = Mathf.Clamp(Random.Range(m_MinCount, m_MaxCount + 1), 0, 1000000);
        if (targetCount <= 0)
        {
            m_bRecordBuilt = true;
            return;
        }

        List<Vector3> placedPositions = new List<Vector3>();

        for (int i = 0; i < targetCount; i++)
        {
            bool placed = false;
            int tries = 0;

            while (!placed && tries < Mathf.Max(1, m_MaxTriesPerCrystal))
            {
                tries++;

                Vector3 randomLocal = RandomPointInCircleXZ(m_Radius);
                Vector3 worldTryPos = transform.position + randomLocal;

                RaycastHit hit;
                bool ok = RaycastDownToGround(worldTryPos, out hit);
                if (!ok)
                {
                    continue;
                }

                if (m_MaxSlopeAngle < 180f)
                {
                    float angle = Vector3.Angle(hit.normal, Vector3.up);
                    if (angle > m_MaxSlopeAngle)
                    {
                        continue;
                    }
                }

                Vector3 finalPos = hit.point + hit.normal * m_HeightOffset;

                if (m_MinSpacing > 0f && !PassesMinSpacing(finalPos, placedPositions, m_MinSpacing))
                {
                    continue;
                }

                int level = WeightedPickLevel(w1, w2, w3);

                CrystalSpawnRecord record = new CrystalSpawnRecord();
                record.m_Position = finalPos;
                record.m_Normal = hit.normal;
                record.m_Level = level;
                record.m_bCreatedOnce = false;
                record.m_bCollected = false;
                record.m_RuntimeHandle = null;

                m_RecordList.Add(record);
                placedPositions.Add(finalPos);
                placed = true;
            }
        }

        m_bRecordBuilt = true;
    }

    //-----------------------------------
    // 生成所有“未采集且当前未生成”的记录
    //-----------------------------------
    private List<CollectableItemBase> SpawnUncollectedRecords()
    {
        List<CollectableItemBase> entities = new List<CollectableItemBase>();

        CrystalSeederManager manager = CrystalSeederManager.Instance;
        if (manager == null)
            return entities;

        for (int i = 0; i < m_RecordList.Count; i++)
        {
            CrystalSpawnRecord record = m_RecordList[i];
            if (record == null)
                continue;

            if (record.m_bCollected)
                continue;

            if (record.m_RuntimeHandle != null)
                continue;

            string poolName = manager.GetCrystalPoolNameByLevel(record.m_Level);
            if (string.IsNullOrEmpty(poolName))
                continue;

            GenericObjectHandle handler = GenericPoolingManager.Instance.GetItem(GenericPoolingManager.GenericType.Item, poolName);
            if (handler == null)
                continue;

            Transform handlerTransform = handler.transform;
            handlerTransform.SetParent(transform);
            handlerTransform.position = record.m_Position;

            Vector3 forward = handlerTransform.forward.sqrMagnitude < 1e-4f ? Vector3.forward : handlerTransform.forward;
            handlerTransform.rotation = Quaternion.LookRotation(forward, record.m_Normal);

            handler.SetActive(true);

            CollectableItemShatter shatter = handler.GetComponent<CollectableItemShatter>();
            if (shatter != null)
            {
                shatter.BindSeederRuntime(this, i, handler);
            }

            CollectableItemBase entity = handler.GetComponent<CollectableItemBase>();
            if (entity != null)
            {
                entities.Add(entity);
            }

            record.m_RuntimeHandle = handler;
            record.m_bCreatedOnce = true;
        }

        return entities;
    }

    //-----------------------------------
    // 计算等级权重
    //-----------------------------------
    private bool BuildLevelWeights(CrystalSeederManager manager, out float w1, out float w2, out float w3)
    {
        w1 = manager.HasCrystalPoolByLevel(1) ? Mathf.Max(0f, m_RateLv1) : 0f;
        w2 = manager.HasCrystalPoolByLevel(2) ? Mathf.Max(0f, m_RateLv2) : 0f;
        w3 = manager.HasCrystalPoolByLevel(3) ? Mathf.Max(0f, m_RateLv3) : 0f;

        float wSum = w1 + w2 + w3;
        if (wSum <= 0f)
        {
            int valid = 0;
            if (manager.HasCrystalPoolByLevel(1)) valid++;
            if (manager.HasCrystalPoolByLevel(2)) valid++;
            if (manager.HasCrystalPoolByLevel(3)) valid++;

            if (valid <= 0)
            {
                return false;
            }

            float even = 1f / valid;
            w1 = manager.HasCrystalPoolByLevel(1) ? even : 0f;
            w2 = manager.HasCrystalPoolByLevel(2) ? even : 0f;
            w3 = manager.HasCrystalPoolByLevel(3) ? even : 0f;
            return true;
        }

        w1 /= wSum;
        w2 /= wSum;
        w3 /= wSum;
        return true;
    }

    //-----------------------------------
    // 射线贴地：从上往下发射，命中地面后取命中点/法线
    //-----------------------------------
    private bool RaycastDownToGround(Vector3 aroundPos, out RaycastHit hit)
    {
        Vector3 start = new Vector3(aroundPos.x, aroundPos.y + m_RaycastStartHeight, aroundPos.z);
        bool ok = Physics.Raycast(start, Vector3.down, out hit, Mathf.Infinity, m_GroundLayers, QueryTriggerInteraction.Ignore);
        return ok;
    }

    //-----------------------------------
    // 圆内随机点（均匀采样）
    //-----------------------------------
    private Vector3 RandomPointInCircleXZ(float radius)
    {
        float r = radius * Mathf.Sqrt(Random.value);
        float t = Random.value * Mathf.PI * 2f;

        float x = r * Mathf.Cos(t);
        float z = r * Mathf.Sin(t);
        return new Vector3(x, 0f, z);
    }

    //-----------------------------------
    // 最小间距检查
    //-----------------------------------
    private bool PassesMinSpacing(Vector3 candidate, List<Vector3> placed, float minSpacing)
    {
        float minSqr = minSpacing * minSpacing;

        for (int i = 0; i < placed.Count; i++)
        {
            float sq = (candidate - placed[i]).sqrMagnitude;
            if (sq < minSqr)
            {
                return false;
            }
        }

        return true;
    }

    public float GetSelectionWeight()
    {
        return Mathf.Max(0.0f, m_SelectionWeight);
    }

    public bool IsSelectedForRuntime()
    {
        return m_bSelectedForRuntime;
    }

    public void SetSelectedForRuntime(bool selected)
    {
        m_bSelectedForRuntime = selected;

        if (!m_bSelectedForRuntime)
        {
            RecycleUncollectedSpawned();
        }
    }
    //-----------------------------------
    // 按权重选择等级（w1+w2+w3≈1）
    //-----------------------------------
    private int WeightedPickLevel(float w1, float w2, float w3)
    {
        float u = Random.value;

        if (u < w3)
            return 3;

        u -= w3;
        if (u < w2)
            return 2;

        return 1;
    }

    public CrystalSeederType GetSeederType()
    {
        return m_SeederType;
    }

    public void SetSeederType(CrystalSeederType seederType)
    {
        m_SeederType = seederType;
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, m_Radius);
    }
#endif
}