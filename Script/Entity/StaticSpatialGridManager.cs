using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// 静态空间对象接口
//-----------------------------------
public interface IStaticSpatialObject
{
    Vector2Int? CurrentCell { get; set; }

    Vector3 GetSpatialPosition();

    float GetQueryRadius();
}
//-----------------------------------
// 泛型静态空间格子管理器
// - 只负责：格子注册 / 注销 / 移动 / 查询
//-----------------------------------
public abstract class StaticSpatialGridManager<TObject> : MonoBehaviour
    where TObject : MonoBehaviour, IStaticSpatialObject
{
    [Header("Grid Settings")]
    [SerializeField]
    protected int m_GridSize = 50;//50m

    protected readonly Dictionary<Vector2Int, HashSet<TObject>> m_Grid =
        new Dictionary<Vector2Int, HashSet<TObject>>();

    protected readonly HashSet<TObject> m_AllObjects =
        new HashSet<TObject>();

    protected float m_MaxQueryRadius = 0.0f;

    protected virtual void Initialize()
    {
        m_Grid.Clear();
        m_AllObjects.Clear();
        m_MaxQueryRadius = 0.0f;
    }

    //-----------------------------------
    // 基础访问器
    //-----------------------------------
    public int GetGridSize()
    {
        return Mathf.Max(1, m_GridSize);
    }

    public int GetRegisteredCount()
    {
        return m_AllObjects.Count;
    }

    public Vector2Int GetCell(Vector3 position)
    {
        int divisor = GetGridSize();
        int x = Mathf.FloorToInt(position.x / divisor);
        int y = Mathf.FloorToInt(position.z / divisor);
        return new Vector2Int(x, y);
    }

    //-----------------------------------
    // Register / Unregister / Move
    //-----------------------------------
    public void RegisterObject(TObject obj)
    {
        if (obj == null)
            return;

        if (!m_AllObjects.Add(obj))
            return;

        Vector2Int cell = GetCell(obj.GetSpatialPosition());

        HashSet<TObject> bucket;
        if (!m_Grid.TryGetValue(cell, out bucket))
        {
            bucket = new HashSet<TObject>();
            m_Grid[cell] = bucket;
        }

        bucket.Add(obj);
        obj.CurrentCell = cell;

        float radius = obj.GetQueryRadius();
        if (radius > m_MaxQueryRadius)
        {
            m_MaxQueryRadius = radius;
        }
    }

    public void UnregisterObject(TObject obj)
    {
        if (obj == null)
            return;

        if (!m_AllObjects.Remove(obj))
            return;

        if (obj.CurrentCell.HasValue)
        {
            Vector2Int cell = obj.CurrentCell.Value;

            HashSet<TObject> bucket;
            if (m_Grid.TryGetValue(cell, out bucket))
            {
                bucket.Remove(obj);
                if (bucket.Count == 0)
                {
                    m_Grid.Remove(cell);
                }
            }
        }

        obj.CurrentCell = null;

        if (obj.GetQueryRadius() >= m_MaxQueryRadius)
        {
            RebuildMaxQueryRadius();
        }
    }

    public void UpdateObjectPosition(TObject obj, Vector3 newPosition)
    {
        if (obj == null)
            return;

        Vector2Int newCell = GetCell(newPosition);
        Vector2Int? oldCell = obj.CurrentCell;

        if (!oldCell.HasValue)
        {
            obj.transform.position = newPosition;
            RegisterObject(obj);
            return;
        }

        if (oldCell.Value != newCell)
        {
            HashSet<TObject> oldBucket;
            if (m_Grid.TryGetValue(oldCell.Value, out oldBucket))
            {
                oldBucket.Remove(obj);
                if (oldBucket.Count == 0)
                {
                    m_Grid.Remove(oldCell.Value);
                }
            }

            HashSet<TObject> newBucket;
            if (!m_Grid.TryGetValue(newCell, out newBucket))
            {
                newBucket = new HashSet<TObject>();
                m_Grid[newCell] = newBucket;
            }

            newBucket.Add(obj);
            obj.CurrentCell = newCell;
        }

        obj.transform.position = newPosition;
    }

    //-----------------------------------
    // Query：按格子范围取对象
    //-----------------------------------
    public void FillObjectsWithinCellRange(Vector2Int centerCell, int cellRange, List<TObject> result)
    {
        result.Clear();

        int finalRange = Mathf.Max(0, cellRange);

        for (int x = -finalRange; x <= finalRange; x++)
        {
            for (int y = -finalRange; y <= finalRange; y++)
            {
                Vector2Int checkCell = new Vector2Int(centerCell.x + x, centerCell.y + y);

                HashSet<TObject> bucket;
                if (!m_Grid.TryGetValue(checkCell, out bucket))
                    continue;

                foreach (TObject obj in bucket)
                {
                    result.Add(obj);
                }
            }
        }
    }

    //-----------------------------------
    // Query：按格子环带取对象
    //-----------------------------------
    public void FillObjectsWithinCellRing(Vector2Int centerCell, int innerExclusive, int outerInclusive, List<TObject> result)
    {
        result.Clear();

        int inner = Mathf.Max(-1, innerExclusive);
        int outer = Mathf.Max(0, outerInclusive);

        for (int x = -outer; x <= outer; x++)
        {
            for (int y = -outer; y <= outer; y++)
            {
                int chebyshev = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y));
                if (chebyshev <= inner || chebyshev > outer)
                    continue;

                Vector2Int checkCell = new Vector2Int(centerCell.x + x, centerCell.y + y);

                HashSet<TObject> bucket;
                if (!m_Grid.TryGetValue(checkCell, out bucket))
                    continue;

                foreach (TObject obj in bucket)
                {
                    result.Add(obj);
                }
            }
        }
    }

    //-----------------------------------
    // Query：按世界半径取对象
    //-----------------------------------
    public void FillObjectsWithinDistance(Vector3 position, float radius, List<TObject> result)
    {
        result.Clear();

        float finalRadius = Mathf.Max(0.0f, radius);
        float searchRadius = finalRadius + m_MaxQueryRadius;
        int cellRadius = Mathf.CeilToInt(searchRadius / GetGridSize());

        Vector2Int centerCell = GetCell(position);

        for (int x = -cellRadius; x <= cellRadius; x++)
        {
            for (int y = -cellRadius; y <= cellRadius; y++)
            {
                Vector2Int checkCell = new Vector2Int(centerCell.x + x, centerCell.y + y);

                HashSet<TObject> bucket;
                if (!m_Grid.TryGetValue(checkCell, out bucket))
                    continue;

                foreach (TObject obj in bucket)
                {
                    float objectRadius = obj.GetQueryRadius();
                    float testRadius = finalRadius + objectRadius;
                    float testRadiusSqr = testRadius * testRadius;

                    Vector3 diff = obj.GetSpatialPosition() - position;
                    if (diff.sqrMagnitude <= testRadiusSqr)
                    {
                        result.Add(obj);
                    }
                }
            }
        }
    }

    //-----------------------------------
    // Query：所有对象
    //-----------------------------------
    public void FillAllObjects(List<TObject> result)
    {
        result.Clear();

        foreach (TObject obj in m_AllObjects)
        {
            result.Add(obj);
        }
    }

    //-----------------------------------
    // 工具
    //-----------------------------------
    protected void RebuildMaxQueryRadius()
    {
        m_MaxQueryRadius = 0.0f;

        foreach (TObject obj in m_AllObjects)
        {
            float radius = obj.GetQueryRadius();
            if (radius > m_MaxQueryRadius)
            {
                m_MaxQueryRadius = radius;
            }
        }
    }
}