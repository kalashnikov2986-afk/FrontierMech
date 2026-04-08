//-----------------------------------
// DatabaseBase<TData>
//-----------------------------------
using System;
using System.Collections.Generic;
using UnityEngine;

public abstract class DatabaseBase<TData> : ScriptableObject
    where TData : UnityEngine.Object
{
    //Data
    [SerializeField]
    protected List<TData> m_DataList = new List<TData>();

    //-----------------------------------
    // 运行时查找表：Guid → TData
    //-----------------------------------
    [NonSerialized]
    private Dictionary<string, TData> m_DataByGuid = new Dictionary<string, TData>();

    //-----------------------------------
    // 派生类只需要实现：如何从数据对象拿 Guid
    //-----------------------------------
    protected abstract string GetGuid(TData data);

    //-----------------------------------
    // Unity 生命周期：加载/编辑时自动重建索引
    //-----------------------------------
    protected virtual void OnEnable()
    {
        BuildIndex();
    }

#if UNITY_EDITOR
    protected virtual void OnValidate()
    {
        BuildIndex();
    }
#endif

    //-----------------------------------
    // 构建/重建 Guid → 静态数据 的字典索引
    //-----------------------------------
    [ContextMenu("Build Index")]
    public void BuildIndex()
    {
        if (m_DataByGuid == null)
        {
            m_DataByGuid = new Dictionary<string, TData>();
        }
        else
        {
            m_DataByGuid.Clear();
        }

        for (int i = 0; i < m_DataList.Count; i++)
        {
            TData data = m_DataList[i];
            if (data == null)
            {
                continue;
            }

            string guid = GetGuid(data);
            if (string.IsNullOrEmpty(guid))
            {
                Debug.LogWarning("[" + GetType().Name + "] 缺少 GUID，index=" + i + " obj=" + data.name, this);
                continue;
            }

            if (m_DataByGuid.ContainsKey(guid))
            {
                Debug.LogWarning("[" + GetType().Name + "] 重复 GUID=" + guid + " obj=" + data.name, this);
                continue;
            }

            m_DataByGuid.Add(guid, data);
        }
    }

    //-----------------------------------
    // TryGet：不打日志，适合高频调用
    //-----------------------------------
    public bool TryGetByGuid(string guid, out TData result)
    {
        return m_DataByGuid.TryGetValue(guid, out result);
    }

    //-----------------------------------
    // Get：找不到就给警告（你现在的使用习惯）
    //-----------------------------------
    public TData GetByGuid(string guid)
    {
        TData result;
        if (m_DataByGuid.TryGetValue(guid, out result))
        {
            return result;
        }

        Debug.LogWarning("[" + GetType().Name + "] 未找到数据，GUID=" + guid, this);
        return null;
    }

    //-----------------------------------
    // 获取全部（编辑器里可维护的 List）
    //-----------------------------------
    public List<TData> GetAll()
    {
        return m_DataList;
    }
    public TData GetRandomData()
    {
        if (m_DataList == null || m_DataList.Count == 0)
        {
            Debug.LogWarning("List is empty, cannot get random one.");
            return null;
        }
        int index = UnityEngine.Random.Range(0, m_DataList.Count);
        return m_DataList[index];
    }
}