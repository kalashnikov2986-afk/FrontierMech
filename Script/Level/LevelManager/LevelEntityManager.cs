using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

//-----------------------------------
// LevelEntityManager
// - 统一实体管理 + 选择系统（Hover/UnHover/Select/Deselect）
//-----------------------------------
public class LevelEntityManager : MonoBehaviour
{
    public static LevelEntityManager Instance { get; private set; }

    [Header("Grid Settings")]
    [SerializeField] private int m_GridSize = 10;

    private readonly Dictionary<Vector2Int, HashSet<EntityBase>> m_Grid =
        new Dictionary<Vector2Int, HashSet<EntityBase>>();

    // UsageID → 实体列表
    private readonly Dictionary<int, List<EntityBase>> m_EntityListByUsage =
        new Dictionary<int, List<EntityBase>>();

    //-----------------------------------
    // Selectable（输入/射线/选择）
    //-----------------------------------
    [Header("Selectable: UsageID（用于筛选可被选择的实体列表）")]
    [SerializeField] private int m_SelectableUsageID = 0;

    [Header("Selectable: Input Settings")]
    [SerializeField] private float m_InputThreshold = 0.5f;   // 十字阈值
    [SerializeField] private float m_InitialRepeatDelay = 0.4f;
    [SerializeField] private float m_RepeatInterval = 0.15f;

    [Header("Selectable: Raycast Settings")]
    [SerializeField] private float m_MaxRayDistance = 10000f;
    [SerializeField] private LayerMask m_RaycastMask = GameConstants.TriggerDetectorLayerMask;

    // 悬停与选中独立维护
    private EntityBase m_HoveredSelectable;
    private EntityBase m_SelectedSelectable;

    private EntityBase m_LastAvailableSelectable;
    private Vector2 m_LastStickDir = Vector2.zero;
    private float m_HoldTimer = 0f;
    private bool m_HasMoved = false;

    private Camera m_Camera;
    private Transform m_CamHolder;

    //-----------------------------------
    // Awake / Start / Update
    //-----------------------------------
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

    private void Start()
    {
        m_CamHolder = LevelCameraManager.Instance != null ? LevelCameraManager.Instance.GetCameraHolder() : null;
        m_Camera = m_CamHolder != null ? m_CamHolder.GetComponentInChildren<Camera>() : Camera.main;
    }

    private void Update()
    {
        UpdateMouseHoverAndClick_Selectables();
        UpdateGamepadSelection_Selectables();
        AutoEnsureVisible_Selectables();
    }

    //-----------------------------------
    // Initialize
    //-----------------------------------
    protected void Initialize()
    {
        m_Grid.Clear();
        m_EntityListByUsage.Clear();
        m_HoveredSelectable = null;
        m_SelectedSelectable = null;
        m_LastAvailableSelectable = null;
        m_LastStickDir = Vector2.zero;
        m_HoldTimer = 0f;
        m_HasMoved = false;
    }

    //-----------------------------------
    // Register / Unregister / Move
    //-----------------------------------
    public void RegisterEntity(EntityBase entity)
    {
        if (entity == null) return;

        int usage = entity.GetUsageID();
        List<EntityBase> list;
        if (!m_EntityListByUsage.TryGetValue(usage, out list))
        {
            list = new List<EntityBase>();
            m_EntityListByUsage[usage] = list;
        }
        if (!list.Contains(entity)) list.Add(entity);

        if (entity.IsCapable(EntityBase.EntityCapability.Grid))
        {
            Vector2Int cell = GetCell(entity.transform.position);
            HashSet<EntityBase> bucket;
            if (!m_Grid.TryGetValue(cell, out bucket))
            {
                bucket = new HashSet<EntityBase>();
                m_Grid[cell] = bucket;
            }
            bucket.Add(entity);
            entity.CurrentCell = cell;
        }
        else
        {
            entity.CurrentCell = null;
        }
    }

    public void UnregisterEntity(EntityBase entity)
    {
        if (entity == null) return;

        int usage = entity.GetUsageID();
        List<EntityBase> list;
        if (m_EntityListByUsage.TryGetValue(usage, out list))
        {
            list.Remove(entity);
        }

        if (entity.IsCapable(EntityBase.EntityCapability.Grid))
        {
            if (entity.CurrentCell.HasValue)
            {
                Vector2Int cell = entity.CurrentCell.Value;
                HashSet<EntityBase> bucket;
                if (m_Grid.TryGetValue(cell, out bucket))
                {
                    bucket.Remove(entity);
                    if (bucket.Count == 0) m_Grid.Remove(cell);
                }
            }
            entity.CurrentCell = null;
        }

        // 若被移除对象正处于 Hover/Selected，清理其状态
        if (m_HoveredSelectable == entity)
        {
            entity.OnHover(false);
            m_HoveredSelectable = null;
        }
        if (m_SelectedSelectable == entity)
        {
            entity.OnSelected(false);
            m_SelectedSelectable = null;
        }
    }

    public void UpdateEntityPosition(EntityBase entity, Vector3 newPosition)
    {
        if (entity == null) return;

        if (entity.IsCapable(EntityBase.EntityCapability.Grid))
        {
            Vector2Int newCell = GetCell(newPosition);
            Vector2Int? oldCellOpt = entity.CurrentCell;

            if (!oldCellOpt.HasValue || oldCellOpt.Value != newCell)
            {
                if (oldCellOpt.HasValue)
                {
                    HashSet<EntityBase> oldBucket;
                    if (m_Grid.TryGetValue(oldCellOpt.Value, out oldBucket))
                    {
                        oldBucket.Remove(entity);
                        if (oldBucket.Count == 0) m_Grid.Remove(oldCellOpt.Value);
                    }
                }
                HashSet<EntityBase> newBucket;
                if (!m_Grid.TryGetValue(newCell, out newBucket))
                {
                    newBucket = new HashSet<EntityBase>();
                    m_Grid[newCell] = newBucket;
                }
                newBucket.Add(entity);
                entity.CurrentCell = newCell;
            }

            entity.transform.position = newPosition;
        }
        else
        {
            entity.transform.position = newPosition;
        }
    }

    private Vector2Int GetCell(Vector3 position)
    {
        int divisor = Mathf.Max(1, m_GridSize);
        int x = Mathf.FloorToInt(position.x / divisor);
        int y = Mathf.FloorToInt(position.z / divisor);
        return new Vector2Int(x, y);
    }

    //-----------------------------------
    // Usage 查询（保持你原有 API）
    //-----------------------------------
    public List<EntityBase> GetEntitiesByUsage(int usageID, int groupID)
    {
        List<EntityBase> result = new List<EntityBase>();
        List<EntityBase> list;
        if (m_EntityListByUsage.TryGetValue(usageID, out list))
        {
            for (int i = 0; i < list.Count; i++)
            {
                EntityBase e = list[i];
                if (e == null) continue;
                if (groupID != -1 && e.m_GroupID != groupID) continue;
                result.Add(e);
            }
        }
        return result;
    }

    //-----------------------------------
    // Usage 查询（多 UsageID + 距离）
    // - usageIDs：要匹配的一组 UsageID（为空或空列表则返回空）
    // - groupID：-1 不限制；否则只取同组
    // - position / radius：范围与中心
    //-----------------------------------
    public List<EntityBase> GetEntitiesByUsageIDsWithinDistance(List<int> usageIDs, int groupID, Vector3 position, float radius)
    {
        List<EntityBase> result = new List<EntityBase>();
        if (usageIDs == null || usageIDs.Count == 0) return result;

        HashSet<int> usageSet = new HashSet<int>(usageIDs);
        HashSet<EntityBase> dedup = new HashSet<EntityBase>();

        float radiusSqr = radius * radius;

        //—— 网格内对象：按 cell 扫描以减少遍历 ——//
        Vector2Int cell = GetCell(position);
        int cellRadius = Mathf.CeilToInt(radius / Mathf.Max(1, m_GridSize));

        for (int x = -cellRadius; x <= cellRadius; x++)
        {
            for (int y = -cellRadius; y <= cellRadius; y++)
            {
                Vector2Int checkCell = new Vector2Int(cell.x + x, cell.y + y);
                HashSet<EntityBase> bucket;
                if (m_Grid.TryGetValue(checkCell, out bucket))
                {
                    foreach (EntityBase entity in bucket)
                    {
                        if (entity == null) continue;
                        int u = entity.GetUsageID();
                        if (!usageSet.Contains(u)) continue;
                        if (groupID != -1 && entity.m_GroupID != groupID) continue;

                        Vector3 diff = entity.transform.position - position;
                        if (diff.sqrMagnitude <= radiusSqr && dedup.Add(entity))
                        {
                            result.Add(entity);
                        }
                    }
                }
            }
        }

        //—— 非网格对象：逐 usageID 列表并合并（HashSet 去重）——//
        // 只遍历非 Grid 的登记表项，避免重复
        foreach (int u in usageSet)
        {
            List<EntityBase> list;
            if (m_EntityListByUsage.TryGetValue(u, out list))
            {
                for (int i = 0; i < list.Count; i++)
                {
                    EntityBase e = list[i];
                    if (e == null) continue;

                    // 已经被网格分桶管理的，前面已处理，这里跳过
                    if (e.IsCapable(EntityBase.EntityCapability.Grid)) continue;
                    if (groupID != -1 && e.m_GroupID != groupID) continue;

                    Vector3 diff = e.transform.position - position;
                    if (diff.sqrMagnitude <= radiusSqr && dedup.Add(e))
                    {
                        result.Add(e);
                    }
                }
            }
        }
        return result;
    }

    public List<EntityBase> GetEntitiesByUsageIDNearest(int usageID, int groupID, Vector3 position, int maxCount, bool bUseNav)
    {
        List<EntityBase> candidates = GetEntitiesByUsage(usageID, groupID);
        if (candidates.Count == 0) return new List<EntityBase>();

        List<KeyValuePair<EntityBase, float>> pairs = new List<KeyValuePair<EntityBase, float>>(candidates.Count);
        for (int i = 0; i < candidates.Count; i++)
        {
            EntityBase e = candidates[i];
            if (e == null) continue;

            float dist = bUseNav
                ? Utility.GetPathDistance(position, e.transform.position)
                : Vector3.Distance(position, e.transform.position);

            pairs.Add(new KeyValuePair<EntityBase, float>(e, dist));
        }

        pairs.Sort((a, b) => a.Value.CompareTo(b.Value));

        int take = Mathf.Min(maxCount, pairs.Count);
        List<EntityBase> nearest = new List<EntityBase>(take);
        for (int i = 0; i < take; i++)
        {
            nearest.Add(pairs[i].Key);
        }

        return nearest;
    }

    public void SetSelectableUsage(int usageID) { m_SelectableUsageID = usageID; }

    //-----------------------------------
    // 选择系统：鼠标 Hover + Click 选中
    //-----------------------------------
    //-----------------------------------
    // 选择系统：鼠标 Hover + Click 选中
    //-----------------------------------
    private void UpdateMouseHoverAndClick_Selectables()
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

        if (m_Camera == null) return;

        Ray ray = m_Camera.ScreenPointToRay(GlobalInputManager.Instance.m_MousePos);
        RaycastHit[] hits = Physics.RaycastAll(ray, m_MaxRayDistance, m_RaycastMask);

        EntityBase hovered = null;
        for (int i = 0; i < hits.Length; ++i)
        {
            EntityBase comp = hits[i].collider.GetComponentInParent<EntityBase>();
            if (comp != null && comp.IsSelectable())
            {
                if (comp.GetUsageID() != m_SelectableUsageID) continue;
                hovered = comp;
                break;
            }
        }

        // 更新悬停
        SetHoveredSelectable(hovered);

        // 鼠标左键行为：
        // 1) 命中可选对象：选中该对象
        // 2) 未命中任何可选对象（空白处）：若当前有选中对象，则取消选中
        if (GlobalInputManager.Instance.m_LeftMouseButtonDown)
        {
            if (hovered != null)
            {
                SetSelectedSelectable(hovered);
                m_LastAvailableSelectable = hovered;
            }
            else
            {
                if (m_SelectedSelectable != null)
                {
                    SetSelectedSelectable(null);  // 触发 OnSelected(false) + 事件/反馈
                }
            }
        }
    }

    //-----------------------------------
    // 选择系统：手柄方向选择（直接改“选中”）
    //-----------------------------------
    private void UpdateGamepadSelection_Selectables()
    {
        Vector2 raw = GlobalInputManager.Instance.m_MoveDirection;

        Vector2 stick = Vector2.zero;
        if (Mathf.Abs(raw.x) > Mathf.Abs(raw.y))
            stick = raw.x > m_InputThreshold ? Vector2.right : (raw.x < -m_InputThreshold ? Vector2.left : Vector2.zero);
        else
            stick = raw.y > m_InputThreshold ? Vector2.up : (raw.y < -m_InputThreshold ? Vector2.down : Vector2.zero);

        if (stick != Vector2.zero)
        {
            if (stick != m_LastStickDir)
            {
                m_HoldTimer = 0f;
                m_HasMoved = false;
                m_LastStickDir = stick;

                SelectByDirection_Selectables(stick);
                m_HasMoved = true;
            }
            else
            {
                m_HoldTimer += Time.unscaledDeltaTime;
                if (m_HasMoved && m_HoldTimer >= m_InitialRepeatDelay)
                {
                    SelectByDirection_Selectables(stick);
                    m_HoldTimer = m_InitialRepeatDelay - m_RepeatInterval;
                }
            }
        }
        else
        {
            m_LastStickDir = Vector2.zero;
            m_HasMoved = false;
            m_HoldTimer = 0f;
        }

        // Submit：这里不再触发旧的 ConfirmClick 事件；若需要，可在此重复 Select
        // if (GlobalInputManager.Instance.m_SubmitKeyDown && m_SelectedSelectable != null) { ... }
    }

    private void SelectByDirection_Selectables(Vector2 stickDir)
    {
        if (m_SelectedSelectable == null && m_LastAvailableSelectable != null)
        {
            SetSelectedSelectable(m_LastAvailableSelectable);
        }
        if (m_SelectedSelectable == null) return;

        Transform cam = m_CamHolder != null ? m_CamHolder : (m_Camera != null ? m_Camera.transform : null);
        if (cam == null) return;

        Vector3 camForward = cam.forward;
        Vector3 camRight = cam.right;
        camForward.y = 0f; camRight.y = 0f;
        camForward.Normalize(); camRight.Normalize();

        Vector3 inputDir = (camRight * stickDir.x + camForward * stickDir.y).normalized;
        if (inputDir.sqrMagnitude < 0.1f) return;

        int groupID = m_SelectedSelectable.m_GroupID; // 只在同组内切换；跨组可改为 -1
        List<EntityBase> entities = GetEntitiesByUsage(m_SelectableUsageID, groupID);

        EntityBase best = null;
        float bestScore = float.MinValue;
        int bestPriority = int.MinValue;

        Vector3 origin = m_SelectedSelectable.transform.position;

        for (int i = 0; i < entities.Count; ++i)
        {
            EntityBase comp = entities[i];
            if (comp == null || comp == m_SelectedSelectable) continue;
            if (!comp.IsSelectable()) continue;

            Vector3 toTarget = comp.transform.position - origin;
            toTarget.y = 0f;

            float distance = toTarget.magnitude;
            if (distance < 0.05f) continue;

            Vector3 toDir = toTarget / distance;
            float dot = Vector3.Dot(inputDir, toDir);

            float dirThreshold = comp.GetDirectionThreshold();
            if (dot < dirThreshold) continue;

            float score = dot - distance * comp.GetDistanceWeight();

            if (comp.GetSelectionPriority() > bestPriority ||
                (comp.GetSelectionPriority() == bestPriority && score > bestScore))
            {
                best = comp;
                bestScore = score;
                bestPriority = comp.GetSelectionPriority();
            }
        }

        if (best != null)
        {
            SetSelectedSelectable(best);
            m_LastAvailableSelectable = best;
        }
    }

    //-----------------------------------
    // 状态切换：Hover / Select
    //-----------------------------------
    private void SetHoveredSelectable(EntityBase next)
    {
        if (m_HoveredSelectable == next) return;

        EntityBase last = m_HoveredSelectable;
        m_HoveredSelectable = next;

        if (last != null) last.OnHover(false);
        if (m_HoveredSelectable != null) m_HoveredSelectable.OnHover(true);
    }

    private void SetSelectedSelectable(EntityBase next)
    {
        if (m_SelectedSelectable == next) return;

        EntityBase last = m_SelectedSelectable;
        m_SelectedSelectable = next;

        if (last != null) last.OnSelected(false);
        if (m_SelectedSelectable != null) m_SelectedSelectable.OnSelected(true);

        // 选中后可同步“最后可用”
        if (m_SelectedSelectable != null) m_LastAvailableSelectable = m_SelectedSelectable;
    }

    //-----------------------------------
    // 相机可视保障（针对“选中对象”）
    //-----------------------------------
    private void AutoEnsureVisible_Selectables()
    {
        if (m_SelectedSelectable == null || m_Camera == null) return;

        Vector3 vp = m_Camera.WorldToViewportPoint(m_SelectedSelectable.transform.position);
        bool visible = vp.z > 0f && vp.x > 0f && vp.x < 1f && vp.y > 0f && vp.y < 1f;
        if (!visible)
        {
            // 可在此调用你的相机对准逻辑
        }
    }

    //-----------------------------------
    // 对外接口
    //-----------------------------------
    public EntityBase GetCurrentSelectable() { return m_SelectedSelectable; }
    public EntityBase GetHoveredSelectable() { return m_HoveredSelectable; }
    public void ForceSetCurrentSelectable(EntityBase target) { SetSelectedSelectable(target); }
    public void ClearHover() { SetHoveredSelectable(null); }
}
