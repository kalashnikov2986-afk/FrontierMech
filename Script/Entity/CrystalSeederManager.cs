using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// 水晶 Seeder 空间管理器
//-----------------------------------
public class CrystalSeederManager : StaticSpatialGridManager<CrystalSeeder>
{
    public static CrystalSeederManager Instance { get; private set; }

    [Header("Seeder Stream Settings")]
    [SerializeField]
    private int m_CreateCellRange = 2;

    [SerializeField]
    private int m_RecycleCellRange = 3;

    [SerializeField]
    private bool m_EnableAutoStreaming = true;

    [SerializeField]
    private float m_StreamUpdateInterval = 0.25f;

    [Header("Crystal Pooling")]
    [GenericObjectDropdown(GenericPoolingManager.GenericType.Item)]
    public string m_CrystalPrefabLv1;

    [GenericObjectDropdown(GenericPoolingManager.GenericType.Item)]
    public string m_CrystalPrefabLv2;

    [GenericObjectDropdown(GenericPoolingManager.GenericType.Item)]
    public string m_CrystalPrefabLv3;

    private float m_StreamUpdateTimer = 0.0f;

    private readonly List<Vector3> m_StreamSourcePositions = new List<Vector3>();
    private readonly List<CrystalSeeder> m_AllSeedersBuffer = new List<CrystalSeeder>();
    private readonly List<CrystalSeeder> m_QueryBuffer = new List<CrystalSeeder>();

    private readonly HashSet<CrystalSeeder> m_CreateSet = new HashSet<CrystalSeeder>();
    private readonly HashSet<CrystalSeeder> m_KeepSet = new HashSet<CrystalSeeder>();

    private readonly List<CrystalSeeder> m_SelectBuffer = new List<CrystalSeeder>();

    private readonly Dictionary<MapChunk, List<CrystalSeeder>> m_LoadedChunkSeeders =
    new Dictionary<MapChunk, List<CrystalSeeder>>();

    private readonly Dictionary<MapChunk, List<CrystalSeeder>> m_SelectedChunkSeeders =
        new Dictionary<MapChunk, List<CrystalSeeder>>();


    protected void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            Initialize();
        }
        else if (Instance == this)
        {
            Initialize();
        }
        else
        {
            Debug.LogWarning(GetType().Name + " duplicate instance found.");
            enabled = false;
        }
    }

    protected void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    protected void Update()
    {
        if (!m_EnableAutoStreaming)
            return;

        m_StreamUpdateTimer -= Time.deltaTime;
        if (m_StreamUpdateTimer > 0.0f)
            return;

        m_StreamUpdateTimer = Mathf.Max(0.01f, m_StreamUpdateInterval);
        RefreshStreaming();
    }

    public int GetCreateCellRange()
    {
        return Mathf.Max(0, m_CreateCellRange);
    }

    public int GetRecycleCellRange()
    {
        return Mathf.Max(GetCreateCellRange(), m_RecycleCellRange);
    }

    //-----------------------------------
    // Pooling 配置访问
    //-----------------------------------
    public bool HasCrystalPoolByLevel(int level)
    {
        return !string.IsNullOrEmpty(GetCrystalPoolNameByLevel(level));
    }

    public string GetCrystalPoolNameByLevel(int level)
    {
        if (level == 1) return m_CrystalPrefabLv1;
        if (level == 2) return m_CrystalPrefabLv2;
        if (level == 3) return m_CrystalPrefabLv3;
        return string.Empty;
    }

    //-----------------------------------
    // 注册 / 注销快捷接口
    //-----------------------------------
    public void RegisterSeeder(CrystalSeeder seeder)
    {
        RegisterObject(seeder);
    }

    public void UnregisterSeeder(CrystalSeeder seeder)
    {
        UnregisterObject(seeder);
    }

    public void RefreshSeederPosition(CrystalSeeder seeder)
    {
        if (seeder == null)
            return;

        UpdateObjectPosition(seeder, seeder.transform.position);
    }

    //-----------------------------------
    // 取创建范围内的 Seeder
    //-----------------------------------
    public void FillSeedersForCreate(Vector3 centerPosition, List<CrystalSeeder> result)
    {
        Vector2Int centerCell = GetCell(centerPosition);
        FillObjectsWithinCellRange(centerCell, GetCreateCellRange(), result);
    }

    //-----------------------------------
    // 取保留范围内的 Seeder
    //-----------------------------------
    public void FillSeedersForKeep(Vector3 centerPosition, List<CrystalSeeder> result)
    {
        Vector2Int centerCell = GetCell(centerPosition);
        FillObjectsWithinCellRange(centerCell, GetRecycleCellRange(), result);
    }

    //-----------------------------------
    // 取外环带 Seeder
    //-----------------------------------
    public void FillSeedersInOuterRing(Vector3 centerPosition, List<CrystalSeeder> result)
    {
        Vector2Int centerCell = GetCell(centerPosition);
        FillObjectsWithinCellRing(centerCell, GetCreateCellRange(), GetRecycleCellRange(), result);
    }

    //-----------------------------------
    // 对外API：立刻刷新一次流送
    //-----------------------------------
    public void RefreshStreaming()
    {
        GetStreamSourcePositions(m_StreamSourcePositions);

        FillAllObjects(m_AllSeedersBuffer);

        if (m_StreamSourcePositions.Count == 0)
        {
            for (int i = 0; i < m_AllSeedersBuffer.Count; i++)
            {
                CrystalSeeder seeder = m_AllSeedersBuffer[i];
                if (seeder == null)
                    continue;

                seeder.RecycleUncollectedSpawned();
            }
            return;
        }

        m_CreateSet.Clear();
        m_KeepSet.Clear();

        for (int i = 0; i < m_StreamSourcePositions.Count; i++)
        {
            Vector3 sourcePosition = m_StreamSourcePositions[i];

            FillSeedersForCreate(sourcePosition, m_QueryBuffer);
            for (int j = 0; j < m_QueryBuffer.Count; j++)
            {
                m_CreateSet.Add(m_QueryBuffer[j]);
            }

            FillSeedersForKeep(sourcePosition, m_QueryBuffer);
            for (int j = 0; j < m_QueryBuffer.Count; j++)
            {
                m_KeepSet.Add(m_QueryBuffer[j]);
            }
        }

        for (int i = 0; i < m_AllSeedersBuffer.Count; i++)
        {
            CrystalSeeder seeder = m_AllSeedersBuffer[i];
            if (seeder == null)
                continue;

            if (m_CreateSet.Contains(seeder))
            {
                seeder.SeedNow();
            }
            else if (!m_KeepSet.Contains(seeder))
            {
                seeder.RecycleUncollectedSpawned();
            }
        }
    }

    //-----------------------------------
    // 对外API：获取“什么东西可以驱动创建/回收”的位置列表
    // - 目前临时用列车 + 机甲
    //-----------------------------------
    public virtual void GetStreamSourcePositions(List<Vector3> result)
    {
        result.Clear();

        if (LevelUnitManager.Instance == null)
            return;

        if (LevelUnitManager.Instance.GetHoverTrain() != null)
        {
            result.Add(LevelUnitManager.Instance.GetHoverTrain().GetPosition());
        }

        if (LevelUnitManager.Instance.GetWanderMech() != null)
        {
            result.Add(LevelUnitManager.Instance.GetWanderMech().GetPosition());
        }
    }

    private void ShuffleSeeders(List<CrystalSeeder> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            CrystalSeeder tmp = list[i];
            list[i] = list[j];
            list[j] = tmp;
        }
    }

    public void LoadChunkSeeders(MapChunk chunk)
    {
        if (chunk == null)
            return;

        if (chunk.m_ChunkStaticType != ChunkStaticType.Static)
            return;

        List<CrystalSeeder> chunkSeeders = chunk.GetCrystalSeeders();
        if (chunkSeeders == null)
            return;

        if (!m_LoadedChunkSeeders.ContainsKey(chunk))
        {
            m_LoadedChunkSeeders.Add(chunk, new List<CrystalSeeder>());
        }

        List<CrystalSeeder> loadedList = m_LoadedChunkSeeders[chunk];
        loadedList.Clear();

        for (int i = 0; i < chunkSeeders.Count; i++)
        {
            CrystalSeeder seeder = chunkSeeders[i];
            if (seeder == null)
                continue;

            seeder.SetSelectedForRuntime(false);
            seeder.RecycleUncollectedSpawned();
            loadedList.Add(seeder);
        }
    }
    public void UnloadChunkSeeders(MapChunk chunk)
    {
        if (chunk == null)
            return;

        List<CrystalSeeder> selectedList;
        if (m_SelectedChunkSeeders.TryGetValue(chunk, out selectedList))
        {
            for (int i = 0; i < selectedList.Count; i++)
            {
                CrystalSeeder seeder = selectedList[i];
                if (seeder == null)
                    continue;

                seeder.SetSelectedForRuntime(false);
                seeder.RecycleUncollectedSpawned();
                UnregisterSeeder(seeder);
            }

            selectedList.Clear();
            m_SelectedChunkSeeders.Remove(chunk);
        }

        List<CrystalSeeder> loadedList;
        if (m_LoadedChunkSeeders.TryGetValue(chunk, out loadedList))
        {
            for (int i = 0; i < loadedList.Count; i++)
            {
                CrystalSeeder seeder = loadedList[i];
                if (seeder == null)
                    continue;

                seeder.SetSelectedForRuntime(false);
                seeder.RecycleUncollectedSpawned();
                seeder.CurrentCell = null;
            }

            loadedList.Clear();
            m_LoadedChunkSeeders.Remove(chunk);
        }
    }
    public void PrepareChunkSeeders(MapChunk chunk, int keepCount)
    {
        if (chunk == null)
            return;

        if (chunk.m_ChunkStaticType != ChunkStaticType.Static)
            return;

        List<CrystalSeeder> loadedList;
        if (!m_LoadedChunkSeeders.TryGetValue(chunk, out loadedList))
            return;

        // 先把该 chunk 旧的 selected 注销掉
        List<CrystalSeeder> oldSelectedList;
        if (m_SelectedChunkSeeders.TryGetValue(chunk, out oldSelectedList))
        {
            for (int i = 0; i < oldSelectedList.Count; i++)
            {
                CrystalSeeder seeder = oldSelectedList[i];
                if (seeder == null)
                    continue;

                seeder.SetSelectedForRuntime(false);
                seeder.RecycleUncollectedSpawned();
                UnregisterSeeder(seeder);
            }

            oldSelectedList.Clear();
        }
        else
        {
            oldSelectedList = new List<CrystalSeeder>();
            m_SelectedChunkSeeders.Add(chunk, oldSelectedList);
        }

        if (keepCount <= 0)
            return;

        m_SelectBuffer.Clear();

        for (int i = 0; i < loadedList.Count; i++)
        {
            CrystalSeeder seeder = loadedList[i];
            if (seeder == null)
                continue;

            m_SelectBuffer.Add(seeder);
        }

        if (m_SelectBuffer.Count <= 0)
            return;

        int finalKeepCount = Mathf.Clamp(keepCount, 0, m_SelectBuffer.Count);
        ShuffleSeeders(m_SelectBuffer);

        for (int i = 0; i < finalKeepCount; i++)
        {
            CrystalSeeder seeder = m_SelectBuffer[i];
            if (seeder == null)
                continue;

            seeder.SetSelectedForRuntime(true);
            RegisterSeeder(seeder);
            oldSelectedList.Add(seeder);
        }
    }
}