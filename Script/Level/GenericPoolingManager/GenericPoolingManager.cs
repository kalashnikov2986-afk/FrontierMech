using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class GenericObject
{
    public string m_ResName;
    public GenericObjectHandle m_ResPrefab;
    public int m_InitPoolSize;
}

//-----------------------------------
// 一个枚举 -> 一个字典SO
//-----------------------------------
[System.Serializable]
public class GenericObjectDictionaryEntry
{
    public GenericPoolingManager.GenericType m_GenericType;
    public GenericObjectDictionarySO m_Dictionary;
}

public class GenericPoolingManager : MonoBehaviour
{
    //-----------------------------------
    // 分类枚举（你原来的）
    //-----------------------------------
    public enum GenericType
    {
        Projectile,
        Unit,
        Feedback,
        Item,
    }

    public static GenericPoolingManager Instance { get; private set; }

    //-----------------------------------
    // 新的：可以手动挂多个SO，每个SO一个枚举key
    //-----------------------------------
    public List<GenericObjectDictionaryEntry> m_AssetDictionaryList = new List<GenericObjectDictionaryEntry>();

    public bool m_bUsePooling = true;

    //-----------------------------------
    // 内部数据
    // m_AssetMap         : Type -> (Name -> Def)
    // m_InstancePoolMap  : Type -> (Name -> Queue)
    //-----------------------------------
    private Dictionary<GenericType, Dictionary<string, GenericObject>> m_AssetMap =
        new Dictionary<GenericType, Dictionary<string, GenericObject>>();

    private Dictionary<GenericType, Dictionary<string, Queue<GenericObjectHandle>>> m_InstancePoolMap =
        new Dictionary<GenericType, Dictionary<string, Queue<GenericObjectHandle>>>();

    private GameObject m_Root;
    private int m_Count = 0;

    void Awake()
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
    // Initialize
    // - 清空池
    // - 建root
    // - 从单一SO + 多个SO列表中装载
    // - 初始化各池
    //-----------------------------------
    protected void Initialize()
    {
        m_InstancePoolMap.Clear();

        if (m_Root == null)
        {
            m_Root = new GameObject(this.GetType().ToString());
            m_Root.transform.parent = null;
        }

        m_AssetMap.Clear();

        //-----------------------------------
        // 2) 新字段：枚举 -> SO 列表
        //-----------------------------------
        for (int i = 0; i < m_AssetDictionaryList.Count; i++)
        {
            GenericObjectDictionaryEntry entry = m_AssetDictionaryList[i];
            if (entry == null || entry.m_Dictionary == null)
                continue;

            LoadDictionaryToMap(entry.m_GenericType, entry.m_Dictionary);
        }

        //-----------------------------------
        // 初始化池
        //-----------------------------------
        if (m_bUsePooling)
        {
            InitializePools();
        }
    }

    //-----------------------------------
    // 把一个SO里的所有资源丢进 m_AssetMap
    //-----------------------------------
    private void LoadDictionaryToMap(GenericType type, GenericObjectDictionarySO dict)
    {
        if (!m_AssetMap.ContainsKey(type))
        {
            m_AssetMap[type] = new Dictionary<string, GenericObject>();
        }

        Dictionary<string, GenericObject> perTypeMap = m_AssetMap[type];

        for (int i = 0; i < dict.m_Resources.Count; i++)
        {
            GenericObject obj = dict.m_Resources[i];
            if (obj == null)
                continue;

            string resName = obj.m_ResName;
            if (string.IsNullOrEmpty(resName))
            {
                Debug.LogWarning("GenericPoolingManager: Resource name is empty in dictionary: " + type);
                continue;
            }

            // 如果重复，以后加校验或跳过
            perTypeMap[resName] = obj;
        }
    }

    //-----------------------------------
    // 按当前 m_AssetMap 建所有池
    //-----------------------------------
    private void InitializePools()
    {
        foreach (KeyValuePair<GenericType, Dictionary<string, GenericObject>> kvType in m_AssetMap)
        {
            GenericType type = kvType.Key;
            Dictionary<string, GenericObject> perTypeMap = kvType.Value;

            if (!m_InstancePoolMap.ContainsKey(type))
            {
                m_InstancePoolMap[type] = new Dictionary<string, Queue<GenericObjectHandle>>();
            }

            Dictionary<string, Queue<GenericObjectHandle>> perTypePool = m_InstancePoolMap[type];

            foreach (KeyValuePair<string, GenericObject> kvItem in perTypeMap)
            {
                string resName = kvItem.Key;
                GenericObject def = kvItem.Value;

                Queue<GenericObjectHandle> pool = new Queue<GenericObjectHandle>();
                for (int i = 0; i < def.m_InitPoolSize; i++)
                {
                    GenericObjectHandle obj = Instantiate<GenericObjectHandle>(def.m_ResPrefab);
                    obj.transform.parent = m_Root.transform;
                    obj.SetActive(false);
                    obj.name = resName + "_" + pool.Count.ToString();
                    // 关键：把实例身上的类型填好（Prefab上也可以先填）
                    obj.m_GenericType = type;
                    pool.Enqueue(obj);
                }
                perTypePool[resName] = pool;
            }
        }
    }

    //-----------------------------------
    // GetItem (公开接口保持不变)
    //-----------------------------------
    public GenericObjectHandle GetItem(GenericType genericType, string itemName)
    {
        GenericObjectHandle obj = null;
        if (m_bUsePooling)
        {
            obj = GetItemWithPooling(genericType, itemName);
        }
        else
        {
            obj = GetItemWithoutPooling(genericType, itemName);
        }

        if (obj == null)
        {
            Debug.LogError("GenericPoolingManager: Can't find item: " + itemName + " in type: " + genericType);
        }
        return obj;
    }

    //-----------------------------------
    // TryPeekItem (公开接口保持不变)
    //-----------------------------------
    public bool TryPeekItem(GenericType genericType, string resName, out GenericObjectHandle handle)
    {
        handle = null;

        Dictionary<string, GenericObject> perTypeMap;
        if (!m_AssetMap.TryGetValue(genericType, out perTypeMap))
            return false;

        GenericObject def;
        if (!perTypeMap.TryGetValue(resName, out def) || def == null)
            return false;

        handle = def.m_ResPrefab;
        return handle != null;
    }

    //-----------------------------------
    // 内部：从池里拿
    //-----------------------------------
    private GenericObjectHandle GetItemWithPooling(GenericType genericType, string resName)
    {
        Dictionary<string, Queue<GenericObjectHandle>> perTypePool;
        if (!m_InstancePoolMap.TryGetValue(genericType, out perTypePool))
        {
            Debug.LogWarning("GenericPoolingManager: Pool type not found: " + genericType);
            return null;
        }

        Queue<GenericObjectHandle> queue;
        if (perTypePool.TryGetValue(resName, out queue))
        {
            GenericObjectHandle obj;
            if (queue.Count > 0)
            {
                obj = queue.Dequeue();
            }
            else
            {
                // 池空，临时实例化
                GenericObjectHandle prefab = GetPrefab(genericType, resName);
                if (prefab == null)
                    return null;

                obj = Instantiate<GenericObjectHandle>(prefab);
                obj.name = resName + " " + m_Count;
                obj.m_GenericType = genericType;
                m_Count++;
            }
            ResetTrailRenderers(obj);
            return obj;
        }
        else
        {
            Debug.LogWarning("GenericPoolingManager: Pool item not found: " + resName + " in type: " + genericType);
            return null;
        }
    }

    //-----------------------------------
    // 内部：不用池的创建
    //-----------------------------------
    private GenericObjectHandle GetItemWithoutPooling(GenericType genericType, string resName)
    {
        GenericObjectHandle prefab = GetPrefab(genericType, resName);
        if (prefab == null)
        {
            Debug.LogError("GenericPoolingManager: item not found (no pooling): " + resName);
            return null;
        }

        GenericObjectHandle obj = Instantiate<GenericObjectHandle>(prefab);
        obj.m_GenericType = genericType;
        ResetTrailRenderers(obj);
        return obj;
    }

    //-----------------------------------
    // 内部：按类型+名字取Prefab
    //-----------------------------------
    private GenericObjectHandle GetPrefab(GenericType genericType, string resName)
    {
        Dictionary<string, GenericObject> perTypeMap;
        if (m_AssetMap.TryGetValue(genericType, out perTypeMap))
        {
            GenericObject obj;
            if (perTypeMap.TryGetValue(resName, out obj))
            {
                return obj.m_ResPrefab;
            }
        }
        Debug.LogError("GenericPoolingManager: not found in map, type=" + genericType + " name=" + resName);
        return null;
    }

    //-----------------------------------
    // 回收（公开接口保持不变）
    // 这里直接从实例上读 m_GenericType + PrefabName
    // 因为你的 GenericObjectHandle 里本来就有这俩信息
    //-----------------------------------
    public void RecycleItem(GenericObjectHandle item)
    {
        if (item == null)
            return;

        if (!m_bUsePooling)
        {
            Destroy(item.gameObject);
            return;
        }

        // 有延迟：只触发 Handle 的延迟逻辑，延迟期间不 enqueue（不会被 GetItem 取走）
        if (item.m_RecycleDelay > 0.0f)
        {
            item.RequestRecycle(); // 立即播放 m_RecycleDelayFeedback，不等待结束
            return;
        }

        // 无延迟：直接入池
        InternalRecycleNow(item);
    }
    public void InternalRecycleNow(GenericObjectHandle item)
    {
        if (item == null)
            return;

        if (!m_bUsePooling)
        {
            Destroy(item.gameObject);
            return;
        }

        if (m_Root != null)
            item.transform.parent = m_Root.transform;

        // 注意：SetActive(false) 会在 Handle 内部触发 “回收前通知”（见 Handle 修改）
        item.SetActive(false);

        GenericType type = item.m_GenericType;
        string resName = item.GetPrefabName();

        Dictionary<string, Queue<GenericObjectHandle>> perTypePool;
        if (m_InstancePoolMap.TryGetValue(type, out perTypePool))
        {
            Queue<GenericObjectHandle> queue;
            if (perTypePool.TryGetValue(resName, out queue))
            {
                queue.Enqueue(item);
                return;
            }
        }

        Debug.LogWarning("GenericPoolingManager: Recycle failed, pool not found for type=" + type + " name=" + resName);
        Destroy(item.gameObject);
    }

    private void RecycleItemWithPooling(GenericObjectHandle item)
    {
        if (m_Root != null)
            item.transform.parent = m_Root.transform;

        item.SetActive(false);

        GenericType type = item.m_GenericType; // 来自组件本身 :contentReference[oaicite:1]{index=1}
        string resName = item.GetPrefabName();

        Dictionary<string, Queue<GenericObjectHandle>> perTypePool;
        if (m_InstancePoolMap.TryGetValue(type, out perTypePool))
        {
            Queue<GenericObjectHandle> queue;
            if (perTypePool.TryGetValue(resName, out queue))
            {
                queue.Enqueue(item);
                return;
            }
        }

        // 如果走到这里，说明池中没这个资源，保险起见还是销毁
        Debug.LogWarning("GenericPoolingManager: Recycle failed, pool not found for type=" + type + " name=" + resName);
        Destroy(item.gameObject);
    }

    //-----------------------------------
    // 你的Trail恢复逻辑不动
    //-----------------------------------
    private void ResetTrailRenderers(GenericObjectHandle obja)
    {
        TrailRenderer[] trs = obja.gameObject.GetComponentsInChildren<TrailRenderer>();
        for (int i = 0; i < trs.Length; ++i)
        {
            TrailRenderer trail = trs[i];
            float trailTime = 0;
            if (trail)
            {
                trailTime = trail.time;
                trail.time = 0;
                trail.Clear();
            }
            if (trail)
            {
                trail.time = trailTime;
            }
        }
    }
}
