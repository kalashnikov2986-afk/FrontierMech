//-----------------------------------
// MiniMapUI
//-----------------------------------
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class MiniMapUI : MonoBehaviour
{
    //-----------------------------------
    // 根与可视区域
    //-----------------------------------
    [Header("根与可视范围")]
    public RectTransform m_MapRoot;              // 旋转根（底图/图标容器都挂它下面）
    public RectTransform m_MapTransform;         // 平移节点（玩家移动时反向平移）
    public Image m_Mask;                         // 用于取得矩形可视范围（半宽/半高）

    //-----------------------------------
    // 玩家箭头（保持朝上，不旋转）
    //-----------------------------------
    [Header("玩家箭头")]
    public RectTransform m_PlayerIconTransform;

    //-----------------------------------
    // 比例（像素/米）
    //-----------------------------------
    [Header("比例")]
    [Tooltip("像素/米：UI坐标 = 世界米 * m_MapScale")]
    public float m_MapScale = 1f;

    //-----------------------------------
    // 统一图标与容器（单一Prefab + 对象池）
    //-----------------------------------
    [Header("统一图标与容器")]
    public MiniMapItemUI m_ItemPrefab;           // 统一图标预制体（含 Image）
    public Transform m_ItemsContainer;           // 全部图标挂此容器

    //-----------------------------------
    // 对象池与映射
    //-----------------------------------
    private readonly Queue<MiniMapItemUI> m_ItemPool = new Queue<MiniMapItemUI>();
    private readonly Dictionary<UnitCore, MiniMapItemUI> m_UnitItems = new Dictionary<UnitCore, MiniMapItemUI>();
    private readonly Dictionary<EntityBase, MiniMapItemUI> m_EntityItems = new Dictionary<EntityBase, MiniMapItemUI>();

    //-----------------------------------
    // 图标解析规则（可在外部替换为自己的规则）
    //-----------------------------------
    public Func<UnitCore, GameConstants.IconIndex> m_ResolveUnitIcon;
    public Func<EntityBase, GameConstants.IconIndex> m_ResolveEntityIcon;
    private float m_CurrentYawRad = 0f; // 当前地图旋转（弧度）

    private float m_CurrentYawDeg = 0f;

    //-----------------------------------
    // 生命周期
    //-----------------------------------
    private void Awake()
    {
        // 合理兜底：你可以在外部覆盖这两个解析器
        if (m_ResolveUnitIcon == null)
        {
            m_ResolveUnitIcon = (unit) =>
            {
                if (unit == null) 
                    return GameConstants.IconIndex.None;
                if (unit.GetUnitCoreType() == GameConstants.UnitCoreType.UnitHoverTrain) 
                    return GameConstants.IconIndex.Train;
                return unit.GetBasicSystem().GetSide() == GameConstants.Side.SideB
                    ? GameConstants.IconIndex.Special   // 敌人
                    : GameConstants.IconIndex.Waypoint; // 我方
            };
        }
        if (m_ResolveEntityIcon == null)
        {
            m_ResolveEntityIcon = (ent) =>
            {
                if (ent == null) return GameConstants.IconIndex.None;
                int idx = (int)ent.GetIconIndex();
                if (idx >= 0) return (GameConstants.IconIndex)idx;
                return GameConstants.IconIndex.None;
            };
        }
    }

    private void Update()
    {
        UpdateMapPan();       // 平移：让玩家处于小地图中心
        UpdateMapRotation();  // 旋转：地图随玩家水平角旋转
        UpdatePlayerIcon();   // 玩家箭头不旋转（保持朝上）

        UpdateUnits_RectBox();    // 敌/友单位：统一Prefab + 池 + 矩形夹取
        UpdateEntities_RectBox(); // 任务/物件：统一Prefab + 池 + 矩形夹取
    }

    //-----------------------------------
    // 地图平移：用玩家世界坐标驱动 m_MapTransform 的反向位移
    //-----------------------------------
    private void UpdateMapPan()
    {
        if (m_MapTransform == null) return;

        Vector3 p = GetPlayerWorldPosition();
        Vector2 mapPos = new Vector2(-p.x * m_MapScale, -p.z * m_MapScale);
        m_MapTransform.anchoredPosition = mapPos;
    }

    //-----------------------------------
    // 地图整体旋转：玩家水平角（度）→ UI Z 轴旋转
    //-----------------------------------
    private void UpdateMapRotation()
    {
        float yaw = GetPlayerYawDegrees();

        // 记录角度
        m_CurrentYawDeg = yaw;
        m_CurrentYawRad = yaw * Mathf.Deg2Rad;

        if (m_MapRoot != null)
        {
            m_MapRoot.localRotation = Quaternion.Euler(0f, 0f, yaw);
        }
        else
        {
            if (m_MapTransform != null)
                m_MapTransform.localRotation = Quaternion.Euler(0f, 0f, yaw);
            if (m_ItemsContainer != null)
            {
                RectTransform rt = m_ItemsContainer as RectTransform;
                if (rt != null) rt.localRotation = Quaternion.Euler(0f, 0f, yaw);
            }
        }
    }

    //-----------------------------------
    // 玩家箭头：保持朝上（不旋转）
    //-----------------------------------
    private void UpdatePlayerIcon()
    {
        if (m_PlayerIconTransform == null) return;
        m_PlayerIconTransform.localRotation = Quaternion.identity;
    }

    //-----------------------------------
    // 工具：可视矩形半宽/半高
    //-----------------------------------
    private Vector2 GetMapHalfSize()
    {
        if (m_Mask == null) return new Vector2(0.0f, 0.0f);
        Rect r = m_Mask.rectTransform.rect;
        return new Vector2(r.width * 0.5f, r.height * 0.5f);
    }

    //-----------------------------------
    // 工具：世界→小地图局部坐标（以玩家为中心；像素）
    //-----------------------------------
    private Vector2 WorldToMapLocal(Vector3 worldPos)
    {
        Vector3 player = GetPlayerWorldPosition();
        float dx = (worldPos.x - player.x) * m_MapScale;
        float dy = (worldPos.z - player.z) * m_MapScale;
        return new Vector2(dx, dy);
    }

    //-----------------------------------
    // 工具：矩形边缘夹取（返回夹取后坐标）
    //-----------------------------------
    private Vector2 ClampToRect(Vector2 pt)
    {
        Vector2 half = GetMapHalfSize();

        float a = m_CurrentYawRad;                  // ← 在 UpdateMapRotation() 里赋值：m_CurrentYawRad = yaw * Mathf.Deg2Rad;
        float cosA = Mathf.Cos(a);
        float sinA = Mathf.Sin(a);

        // ① 图标本地 → 视口空间（应用 +a）
        float vx = pt.x * cosA - pt.y * sinA;      // R(+a)
        float vy = pt.x * sinA + pt.y * cosA;

        // ② 视口空间做 AABB 夹取
        float cx = Mathf.Clamp(vx, -half.x, half.x);
        float cy = Mathf.Clamp(vy, -half.y, half.y);

        // ③ 视口 → 图标本地（应用 -a）
        float px = cx * cosA + cy * sinA;          // R(-a)
        float py = -cx * sinA + cy * cosA;

        return new Vector2(px, py);
    }

    //-----------------------------------
    // 对象池：取/回收
    //-----------------------------------
    private MiniMapItemUI GetItem()
    {
        MiniMapItemUI item = (m_ItemPool.Count > 0) ? m_ItemPool.Dequeue() : Instantiate(m_ItemPrefab, m_ItemsContainer);
        item.gameObject.SetActive(true);
        return item;
    }

    private void ReleaseItem(MiniMapItemUI item)
    {
        if (item == null) return;
        item.ResetVisual(); // 防止颜色/旋转等状态串池
        item.gameObject.SetActive(false);
        item.m_RectTransform.anchoredPosition = Vector2.zero;
        m_ItemPool.Enqueue(item);
    }

    //-----------------------------------
    // 敌/友单位：统一Prefab + 动态Icon + 矩形边缘夹取（屏外贴边显示）
    //-----------------------------------
    private void UpdateUnits_RectBox()
    {
        List<UnitCore> activeUnits = LevelUnitManager.Instance.GetAllUnits();
        List<UnitCore> toRemove = new List<UnitCore>();

        for (int i = 0; i < activeUnits.Count; i++)
        {
            UnitCore unit = activeUnits[i];
            if (unit == null) continue;
            if (unit == LevelUnitManager.Instance.GetCurrentControl()) continue;

            DataAssetUnit unitData = unit.GetUnitData();
            if (unitData == null) continue;

            if (!unitData.IsVisualMarker(GameConstants.UnitVisualMarkerMask.OnMiniMap | GameConstants.UnitVisualMarkerMask.OffMiniMap))
                continue;

            MiniMapItemUI item;
            if (!m_UnitItems.TryGetValue(unit, out item))
            {
                item = GetItem();
                m_UnitItems[unit] = item;
            }

            // IconIndex：UnitData 显式配置优先，否则走 resolver
            GameConstants.IconIndex iconIndex;
            if (unitData.GetIconIndex() >= 0)
            {
                iconIndex = (GameConstants.IconIndex)unitData.GetIconIndex();
            }
            else
            {
                iconIndex = (m_ResolveUnitIcon != null) ? m_ResolveUnitIcon(unit) : GameConstants.IconIndex.Special;
            }

            item.SetImage(iconIndex);
            item.m_FollowWorldYaw = unitData.GetIconFollowWorldYaw();
            item.SetScale(unitData.GetIconScale());
            item.SetColor(unitData.GetIconColor());

            Vector2 ui = WorldToMapLocal(unit.transform.position);
            Vector2 clamped = ClampToRect(ui);
            item.m_RectTransform.anchoredPosition = clamped;

            float entYaw = GetWorldYawDegrees(unit.transform);
            item.ApplyRotation(m_CurrentYawDeg, entYaw);
        }

        foreach (KeyValuePair<UnitCore, MiniMapItemUI> kv in m_UnitItems)
        {
            if (!activeUnits.Contains(kv.Key))
            {
                ReleaseItem(kv.Value);
                toRemove.Add(kv.Key);
            }
        }
        for (int i = 0; i < toRemove.Count; i++) m_UnitItems.Remove(toRemove[i]);
    }
    private float GetWorldYawDegrees(Transform t)
    {
        if (t == null) return 0f;

        Vector3 fwd = t.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 1e-6f) return 0f;

        float yaw = Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg;
        if (yaw < 0f) yaw += 360f;
        return yaw;
    }

    private void UpdateEntities_RectBox()
    {
        List<EntityBase> active = LevelEntityManager.Instance.GetEntitiesByUsage((int)GameConstants.EntityGameUsage.Indicator, 0);
        active.AddRange(LevelEntityManager.Instance.GetEntitiesByUsage((int)GameConstants.EntityGameUsage.TacticalSlot, 0));
        active.AddRange(LevelEntityManager.Instance.GetEntitiesByUsage((int)GameConstants.EntityGameUsage.CollectableItem, 0));

        List<EntityBase> toRemove = new List<EntityBase>();

        for (int i = 0; i < active.Count; i++)
        {
            EntityBase ent = active[i];
            if (ent == null || !ent.IsVisualMarker(GameConstants.EntityVisualMarkerMask.OnMiniMap))
                continue;

            MiniMapItemUI item;
            if (!m_EntityItems.TryGetValue(ent, out item))
            {
                item = GetItem();
                m_EntityItems[ent] = item;
            }

            GameConstants.IconIndex iconIndex = (m_ResolveEntityIcon != null) ? m_ResolveEntityIcon(ent) : GameConstants.IconIndex.Special;
            item.SetImage(iconIndex);

            Vector2 ui = WorldToMapLocal(ent.transform.position);
            Vector2 clamped = ClampToRect(ui);
            item.m_RectTransform.anchoredPosition = clamped;

            // 关键修复：用 ent.transform，而不是 item.transform
            float entYaw = GetWorldYawDegrees(ent.transform);
            item.m_FollowWorldYaw = ent.GetIconFollowWorldYaw();
            item.SetScale(ent.GetIconScale());
            item.ApplyRotation(m_CurrentYawDeg, entYaw);
            item.SetColor(ent.GetIconColor());
        }

        foreach (KeyValuePair<EntityBase, MiniMapItemUI> kv in m_EntityItems)
        {
            if (!active.Contains(kv.Key))
            {
                ReleaseItem(kv.Value);
                toRemove.Add(kv.Key);
            }
        }
        for (int i = 0; i < toRemove.Count; i++) m_EntityItems.Remove(toRemove[i]);
    }

    //获取玩家世界坐标
    private Vector3 GetPlayerWorldPosition()
    {
        return LevelCameraManager.Instance.GetCamera().transform.position;
    }
    private float GetPlayerYawDegrees()
    {
        Camera cam = LevelCameraManager.Instance.GetCamera();
        if (cam == null) return 0f;

        Vector3 fwd = cam.transform.forward;
        fwd.y = 0f; // 忽略俯仰
        if (fwd.sqrMagnitude < 1e-6f) return 0f;

        float yaw = Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg; // -180~180
        if (yaw < 0f) yaw += 360f;                              // 转成 0~360
        return yaw;
    }
}
