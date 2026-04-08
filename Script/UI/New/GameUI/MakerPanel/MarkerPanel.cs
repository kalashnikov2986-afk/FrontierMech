using System.Collections.Generic;
using UnityEngine;
public class MarkerPanel : GenericPanelBase
{
    [SerializeField]
    private RadarDetector m_RadarDetector;
    [SerializeField]
    private GameObject m_MarkerUIItemPrefab;
    [SerializeField]
    private int m_InitPoolSize;
    private Queue<MarkerUIItem> m_MarkerItemPool = new Queue<MarkerUIItem>();

    private Dictionary<RadarDetector.LockInfo, MarkerUIItem> m_LockMarkers = new Dictionary<RadarDetector.LockInfo, MarkerUIItem>();
    private Dictionary<UnitCore, MarkerUIItem> m_UnitMarkers = new Dictionary<UnitCore, MarkerUIItem>();
    private Dictionary<EntityBase, MarkerUIItem> m_IndicatorMarkers = new Dictionary<EntityBase, MarkerUIItem>();
    private Dictionary<EntityBase, MarkerUIItem> m_EntityMarkers = new Dictionary<EntityBase, MarkerUIItem>();

    [SerializeField]
    private RectTransform m_ParentNode;

    private List<int> m_EntityUsageList;

    private List<EntityBase> m_AllIndicatorCache;
    private List<EntityBase> m_AllEntitiesCache;
    protected override void Awake()
    {
        m_EntityUsageList = new List<int>() 
        { 
            (int)GameConstants.EntityGameUsage.CollectableItem,
            (int)GameConstants.EntityGameUsage.InteractItem,
        };

        m_RadarDetector = LevelCameraManager.Instance.GetRadarDetector();
        m_MarkerItemPool.Clear();
        m_LockMarkers.Clear();
        m_UnitMarkers.Clear();
        m_IndicatorMarkers.Clear();
        m_EntityMarkers.Clear();

        for (int i = 0; i < m_InitPoolSize; i++)
        {
            GameObject obj = Instantiate(m_MarkerUIItemPrefab);
            MarkerUIItem gen = obj.GetComponent<MarkerUIItem>();
            if(m_ParentNode != null)
            {
                obj.transform.SetParent(m_ParentNode.transform);
                gen.Initialize();
                m_MarkerItemPool.Enqueue(gen);
            }
        }
    }
    private MarkerUIItem GetFromPool()
    {
        MarkerUIItem gen = null;
        if (m_MarkerItemPool.Count > 0)
        {
            gen = m_MarkerItemPool.Dequeue();
        }
        else
        {
            GameObject obj = Instantiate(m_MarkerUIItemPrefab, m_ParentNode.transform);
            gen = obj.GetComponent<MarkerUIItem>();
            gen.Initialize();
        }
        return gen;
    }
    private void ReturnToPool(MarkerUIItem gen)
    {
        gen.RecycleFromUse();
        m_MarkerItemPool.Enqueue(gen);
    }

    private void Update()
    {
        UpdateLocks();
        UpdateUnits();
        UpdateIndicators();
        UpdateEntities();
        RemoveUnusedMarkers();
    }
    private void UpdateLocks()
    {
        if (!m_RadarDetector)
            return;
        //正在锁定的目标
        foreach (RadarDetector.LockInfo target in m_RadarDetector.GetLockingTargets())
        {
            MarkerUIItem lockGen = null;
            if (!m_LockMarkers.TryGetValue(target, out lockGen))
            {
                //新锁定目标
                lockGen = GetFromPool();
                lockGen.InitializeForLock(target.m_DamageTarget.GetUnitCore());
                m_LockMarkers[target] = lockGen;
                //开始锁定动画
                lockGen.PlayLocking();
            }
            //更新锁定进度，更新UI位置
            lockGen.SetLockValue(target.m_LockTimer / m_RadarDetector.m_LockTime);
            lockGen.UpdateLockUI(target);
        }
        //已经锁定的目标
        foreach (RadarDetector.LockInfo target in m_RadarDetector.GetLockedTargets())
        {
            MarkerUIItem lockGen = null;
            if (!m_LockMarkers.TryGetValue(target, out lockGen))
            {
                //新锁定目标(镜头移出又重新移入)
                lockGen = GetFromPool();
                lockGen.InitializeForLock(target.m_DamageTarget.GetUnitCore());
                m_LockMarkers[target] = lockGen;
                lockGen.PlayLocking();//可能没用
            }
            //播放已经锁定，更新UI位置
            lockGen.PlayLocked();
            lockGen.UpdateLockUI(target);
        }
    }
    private void UpdateUnits()
    {
        if (!m_RadarDetector)
            return;
        UnitCore curFocus = null;
        List<RadarDetector.LockInfo> lis = m_RadarDetector.GetMostValuableTargets(1, false, GameConstants.Side.All, 8.0f);
        if (lis.Count > 0)
        {
            RadarDetector.LockInfo li = lis[0];
            if (li != null)
            {
                if (li.m_DamageTarget != null && li.m_DamageTarget.GetUnitCore())
                {
                    curFocus = li.m_DamageTarget.GetUnitCore();
                }
            }
        }

        MarkerUIItem unitGen = null;
        if(curFocus != null 
            && curFocus.GetUnitData().IsVisualMarker(
                GameConstants.UnitVisualMarkerMask.OnHud | 
                GameConstants.UnitVisualMarkerMask.OffHud))
        {
            if (!m_UnitMarkers.TryGetValue(curFocus, out unitGen))
            {
                //新加入焦点目标
                unitGen = GetFromPool();
                unitGen.InitializeForUnit(curFocus);
                m_UnitMarkers[curFocus] = unitGen;
            }
        }
        foreach (KeyValuePair<UnitCore, MarkerUIItem> kv in m_UnitMarkers)
        {
            kv.Value.UpdateUnitUI(curFocus == kv.Key);
        }
    }
    private void UpdateIndicators()
    {
        UnitCore player = LevelUnitManager.Instance.GetCurrentControl();
        if (player == null)
            return;

        m_AllIndicatorCache = LevelEntityManager.Instance.GetEntitiesByUsage((int)GameConstants.EntityGameUsage.Indicator, 0);

        foreach (EntityBase entity in m_AllIndicatorCache)
        {
            EntityIndicator indicator = entity as EntityIndicator;
            if (indicator == null)
                continue;

            if (entity.IsVisualMarker(GameConstants.EntityVisualMarkerMask.OnHud |
                GameConstants.EntityVisualMarkerMask.OffHud))
            {
                MarkerUIItem entityGen = null;
                if (!m_IndicatorMarkers.TryGetValue(indicator, out entityGen))
                {
                    entityGen = GetFromPool();
                    entityGen.InitializeForEntity(indicator);
                    m_IndicatorMarkers[indicator] = entityGen;
                }

                entityGen.UpdateEntityUI(indicator);
            }
        }
    }
    private void UpdateEntities()
    {
        UnitCore player = LevelUnitManager.Instance.GetCurrentControl();
        if(player == null)
            return;
        m_AllEntitiesCache = LevelEntityManager.Instance.GetEntitiesByUsageIDsWithinDistance(
            m_EntityUsageList, 0, player.transform.position, GameConstants.ItemIndicatorDistance);
        foreach (EntityBase entity in m_AllEntitiesCache) 
        {
            if(entity.IsVisualMarker(GameConstants.EntityVisualMarkerMask.OnHud |
                GameConstants.EntityVisualMarkerMask.OffHud))
            {
                MarkerUIItem entityGen = null;
                if (!m_EntityMarkers.TryGetValue(entity, out entityGen))
                {
                    //新建实体item
                    entityGen = GetFromPool();
                    entityGen.InitializeForEntity(entity);
                    m_EntityMarkers[entity] = entityGen;
                }
                //更新实体UI位置
                m_EntityMarkers[entity].UpdateEntityUI(entity);
            }
        }
    }
    private void RemoveUnusedMarkers()
    {
        UnitCore player = LevelUnitManager.Instance.GetCurrentControl();
        if(!player)
            return;
        List<UnitCore> unitsToRemove = new List<UnitCore>();
        foreach (KeyValuePair<UnitCore, MarkerUIItem> kv in m_UnitMarkers)
        {
            if (kv.Value.m_bCanRecycle)
            {
                ReturnToPool(kv.Value);
                unitsToRemove.Add(kv.Key);
            }
        }
        foreach (UnitCore unit in unitsToRemove)
        {
            m_UnitMarkers.Remove(unit);
        }

        RemoveUnusedMarkersFromDictionary(m_IndicatorMarkers, m_AllIndicatorCache);
        RemoveUnusedMarkersFromDictionary(m_EntityMarkers, m_AllEntitiesCache);
        List<RadarDetector.LockInfo> lockingAndLocked = new List<RadarDetector.LockInfo>();
        lockingAndLocked.AddRange(m_RadarDetector.GetLockingTargets());
        lockingAndLocked.AddRange(m_RadarDetector.GetLockedTargets());

        RemoveUnusedMarkersFromDictionary(m_LockMarkers, lockingAndLocked);

    }

    private void RemoveUnusedMarkersFromDictionary<T>(Dictionary<T, MarkerUIItem> genericDictionary, List<T> activeList)
    {
        List<T> itemsToRemove = new List<T>();
        foreach (KeyValuePair<T, MarkerUIItem> kv in genericDictionary)
        {
            if (!activeList.Contains(kv.Key))
            {
                itemsToRemove.Add(kv.Key);
            }
        }

        for (int i = 0; i < itemsToRemove.Count; i++)
        {
            MarkerUIItem outValue = null;
            if (genericDictionary.Remove(itemsToRemove[i], out outValue))
            {
                ReturnToPool(outValue);
            }
        }
    }
}
