using DG.Tweening;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
//-----------------------------------
// InventoryControl
//-----------------------------------
public class InventoryControl : MonoBehaviour
{
    public enum DragMode
    {
        Normal = 0,   // 正常：可拖拽、可接收拖拽
        NoDrag = 1    // 不可拖：不可作为源，也不可作为目标
    }
    [Header("是否可拖拽")]
    [SerializeField] private DragMode m_DragMode = DragMode.Normal;
    // 槽位引用
    [Header("Slots")]
    [SerializeField] private InventoryGridItem m_InventoryItemPrefab;
    [SerializeField] private List<InventoryGridItem> m_Slots = new List<InventoryGridItem>();
    [SerializeField] private RectTransform m_ItemContent;
    // 幽灵图（拖拽跟随）
    [Header("Drag Ghost")]
    [SerializeField] private RectTransform m_GhostRoot;            // 建议指向 Canvas 中某层（屏幕 UI 层）
    [SerializeField] private float m_GhostAlpha = 0.5f;

    // 坐标换算（非 Overlay 画布需要）
    [Header("Canvas (用于屏幕坐标)")]
    [SerializeField] private Canvas m_Canvas;                      // ScreenSpace-Overlay 时可为空

    // 空位显示（TMP 或 Text都可，此处演示 TMP）
    [Header("UI: 空位显示")]
    [SerializeField] private TextMeshProUGUI m_FreeSlotTMP;        // 显示“空位数/总位数”

    [SerializeField] private InventoryDataInstance m_InventoryDataInstance;

    // 稀疏数据：null 或 m_DynamicData == null 代表空
    //[SerializeField] private List<LootDataInstance> m_Data = new List<LootDataInstance>();

    [Header("Tooltip")]
    [SerializeField] private ItemTooltipPanel m_TooltipPanel;   // 拖进来
    [SerializeField] private Canvas m_TooltipCanvas;            // 一般就是同一个 Canvas；若为空，Awake里兜底GetComponentInParent<Canvas>()

    //public Action<LootDataInstance> m_OnClickCB;
    public Action<InventoryControl, int, LootDataInstance, PointerEventData> m_OnSlotPointerClickCB;
    private Coroutine searchCoroutine;
    //private float m_SearchDurationPerItem = 2.0f;
    [SerializeField] private RectTransform m_SearchMagnifierRoot;  // e.g. a UI Image representing the magnifier
    const float m_SearchOrbitRadius = 8f;        // radius of the orbit in UI units
    //[SerializeField] private float m_SearchOrbitDuration = 1.0f;     // time for one full circle
    private Tween m_SearchOrbitTween;

    [Header("Pagination")]
    [SerializeField] private int m_PageSlotLimit = 35;          // 每页显示多少格
    [SerializeField] private int m_CurrentPage = 0;             // 0-based
    [SerializeField] private TextMeshProUGUI m_PageTMP;         // 可选：显示 1/3

    [SerializeField] private int m_SelectedIndex = -1;

    protected void Awake()
    {
        // 未指定则默认使用本 Panel 根节点
        if (m_GhostRoot == null) m_GhostRoot = gameObject.transform as RectTransform;
        if (m_TooltipCanvas == null) m_TooltipCanvas = GetComponentInParent<Canvas>();
        if(m_SearchMagnifierRoot)
            m_SearchMagnifierRoot.gameObject.SetActive(false);
    }
    //-----------------------------------
    // 数据绑定（外部调用）
    //-----------------------------------
    public void BindData(InventoryDataInstance inv)
    {
        bool inventoryChanged = (m_InventoryDataInstance != inv);
        m_InventoryDataInstance = inv;
        if (inventoryChanged)
        {
            m_SelectedIndex = -1;
        }
        if (m_InventoryDataInstance == null)
        {
            RefreshSelectionVisual();
            RequestHideTooltip();
            return;
        }

        m_InventoryDataInstance.EnsureSlotCapacity();
        EnsureSlotSize();

        ClampCurrentPage();
        RefreshAll();
    }
    private bool IsIndexValid(int index)
    {
        return m_InventoryDataInstance != null
            && index >= 0
            && index < m_InventoryDataInstance.GetSlotCount()
            && index < m_Slots.Count;
    }
    // 让可视槽数量与「容器容量」一致（替换 EnsureSlotSize 的实现）
    private void EnsureSlotSize()
    {
        if (m_InventoryDataInstance == null) return;
        int need = m_InventoryDataInstance.GetSlotCount();

        // 实例化或复用
        while (m_Slots.Count < need && m_InventoryItemPrefab != null)
        {
            InventoryGridItem go = Instantiate(m_InventoryItemPrefab, m_ItemContent);
            go.gameObject.name = $"Slot_{m_Slots.Count}";
            go.gameObject.SetActive(true);
            m_Slots.Add(go);
        }
        // 多余的隐藏
        for (int i = 0; i < m_Slots.Count; i++)
            m_Slots[i].gameObject.SetActive(i < need);

        // 重绑索引
        for (int i = 0; i < need; i++)
            m_Slots[i].BindPanel(this, i);
    }
    // 单槽刷新：直接从容器取
    private void RefreshSlot(int index)
    {
        if (!IsIndexValid(index)) return;

        InventoryGridItem slot = m_Slots[index];
        LootDataInstance data = m_InventoryDataInstance.GetItemAt(index);
        if (data == null || data.GetStaticData() == null)
        {
            slot.SetContent(null);
            return;
        }
        slot.SetContent(data);
    }
    public void RefreshAll()
    {
        if (m_InventoryDataInstance == null)
        {
            RefreshSelectionVisual();
            return;
        }

        ClampCurrentPage();
        RefreshCurrentPage();
        RefreshSelectionVisual();
    }
    public void OnClickPrevPage()
    {
        PrevPage();
    }

    public void OnClickNextPage()
    {
        NextPage();
    }
    // 槽位内容读取（供 GridItem 调用）
    public LootDataInstance GetItem(int index)
    {
        if (!IsIndexValid(index)) return null;
        return m_InventoryDataInstance.GetItemAt(index);
    }
    //-----------------------------------
    // 拖拽会话（由格子回调进入/更新/结束）
    //-----------------------------------
    public void BeginDrag(InventoryGridItem source, Sprite icon)
    {
        if (!IsDragEnabled())
            return;

        if (InventoryDragContext.Instance.IsDragging() || icon == null || m_InventoryDataInstance == null)
            return;

        int index = source.GetIndex();
        if (!CanStartDrag(index))
            return;

        LootDataInstance item = m_InventoryDataInstance.GetItemAt(index);
        if (item == null || item.GetStaticData() == null)
            return;

        GameObject ghost = CreateDragGhost(icon);
        InventoryDragContext.Instance.m_OnDropToWorld = HandleDropToWorld;
        InventoryDragContext.Instance.Begin(this, index, item, ghost);
        RequestHideTooltip();
    }

    private void HandleDropToWorld(InventoryControl srcPanel, int srcIndex, LootDataInstance item, Vector2 screenPos)
    {
        if (item == null) return;
        if (!LevelUnitManager.Instance)
            return;

        m_InventoryDataInstance.TakeOut(item.GetSlotIndex());
        // 1. 将屏幕坐标 Raycast 到地面/场景的有效丢弃点
        UnitCore uc = LevelUnitManager.Instance.GetCurrentControl();
        Vector3 worldPos = uc.GetPosition() + uc.GetPlaneForward();
        //Vector3 worldPos =  CalculateDropPos(screenPos);

        // 2. 写入 LootDataInstance 的世界位置
        item.PlaceInWorld(worldPos, Quaternion.identity);

        // 3. 交给你的关卡Loot系统实例化 LootGameObject
        LevelCombatLevelManager.Instance.m_LevelCombatLoot.CreateLootGameObjectByDataInstance(item, worldPos, Quaternion.identity);
        //LevelCombatLevelManager.Instance.m_LevelCombatLoot.AddLooseItem(item);

        // 源/目标刷新
        RefreshSlot(srcIndex);
        RefreshFreeSlotCount();
    }

    public void UpdateDrag(Vector2 screenPos)
    {
        if (!InventoryDragContext.Instance.IsDragging()) return;

        GameObject ghostObj = InventoryDragContext.Instance.GetGhostObject();
        if (ghostObj == null) return;

        RectTransform ghostRect = ghostObj.GetComponent<RectTransform>();

        // 支持 ScreenSpaceOverlay / Camera 模式
        if (m_Canvas != null && m_Canvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                m_GhostRoot, screenPos, m_Canvas.worldCamera, out local);
            ghostRect.localPosition = local;
        }
        else
        {
            ghostRect.position = screenPos;
        }
    }
    public void EndDragOnSlot(InventoryGridItem dropTarget)
    {
        if (!InventoryDragContext.Instance.IsDragging()) return;
        int targetIndex = (dropTarget != null) ? dropTarget.GetIndex() : -1;
        InventoryDragContext.Instance.TryCompleteDrop(this, targetIndex);
    }

    public void EndDragOutside()
    {
        if (!InventoryDragContext.Instance.IsDragging()) return;
        ClearSelection(false);
        InventoryDragContext.Instance.Cleanup();
        InventoryDragContext.Instance.Cancel();
    }


    //-----------------------------------
    // 工具：创建幽灵图
    //-----------------------------------
    private GameObject CreateDragGhost(Sprite icon)
    {
        GameObject go = new GameObject("DragGhost", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(m_GhostRoot, false);
        rect.localScale = Vector3.one;

        Image img = go.GetComponent<Image>();
        img.sprite = icon;
        img.raycastTarget = false;
        img.preserveAspect = true;
        Color c = img.color; c.a = m_GhostAlpha; img.color = c;
        return go;
    }

    // 结束拖拽：同面板
    public bool TrySwapItems(int srcIndex, int dstIndex)
    {
        if (!CanReceiveDrop())
            return false;

        if (!IsIndexValid(srcIndex) || !IsIndexValid(dstIndex) || srcIndex == dstIndex)
            return false;

        LootDataInstance srcItem = m_InventoryDataInstance.GetItemAt(srcIndex);
        LootDataInstance dstItem = m_InventoryDataInstance.GetItemAt(dstIndex);

        if (srcItem == null || !srcItem.GetStaticData().GetIcon())
            return false;

        if (!srcItem.IsSearched())
            return false;

        if (dstItem != null && !dstItem.IsSearched())
            return false;

        int moved = m_InventoryDataInstance.MannualPlace(srcItem, dstIndex);
        if (moved > 0)
        {
            RefreshSlot(srcIndex);
            RefreshSlot(dstIndex);
            RefreshFreeSlotCount();
            SelectIndex(dstIndex, false);
            return true;
        }

        return false;
    }
    //-----------------------------------
    // 跨面板转移（源→目标）
    //-----------------------------------

    public bool TryTransferTo(InventoryControl targetPanel, int srcIndex, int dstIndex)
    {
        if (targetPanel == null)
            return false;

        if (!CanStartDrag(srcIndex))
            return false;

        if (!targetPanel.CanReceiveDrop())
            return false;

        LootDataInstance srcItem = m_InventoryDataInstance.GetItemAt(srcIndex);
        if (srcItem == null || srcItem.GetStaticData() == null)
            return false;

        int moved = targetPanel.m_InventoryDataInstance.MannualPlace(srcItem, dstIndex);
        if (moved > 0)
        {
            RefreshSlot(srcIndex);
            targetPanel.RefreshSlot(dstIndex);
            RefreshFreeSlotCount();
            targetPanel.RefreshFreeSlotCount();

            ClearSelection(false);
            targetPanel.SelectIndex(dstIndex, false);

            RefreshSelectionVisual();
            targetPanel.RefreshSelectionVisual();
            return true;
        }

        return false;
    }
    //-----------------------------------
    // 槽位排他高亮（由格子指针事件驱动）
    //-----------------------------------
    public void HoverSlot(InventoryGridItem slot, bool hover)
    {
        if (InventoryDragContext.Instance == null || !InventoryDragContext.Instance.IsDragging())
            return;

        if (!CanReceiveDrop())
            return;

        for (int i = 0; i < m_Slots.Count; i++)
        {
            if (m_Slots[i] != null)
                m_Slots[i].SetHighlight(false);
        }

        if (hover && slot != null)
            slot.SetHighlight(true);
    }

    //-----------------------------------
    // 空位计数（null 或 IsEmpty() 计为空）
    //-----------------------------------
    private void RefreshFreeSlotCount()
    {
        if (m_FreeSlotTMP == null || m_InventoryDataInstance == null) return;
        int total = m_InventoryDataInstance.GetSlotCount();
        int free = 0;
        for (int i = 0; i < total; i++)
            if (m_InventoryDataInstance.GetItemAt(i) == null) free++;
        m_FreeSlotTMP.text = $"{free}/{total}";
    }

    // Tooltip：容器为准
    public void RequestShowTooltip(InventoryGridItem slot)
    {
        if (m_TooltipPanel == null || m_TooltipCanvas == null || slot == null || m_InventoryDataInstance == null) return;

        int index = slot.GetIndex();
        if (!IsIndexValid(index)) return;

        var data = m_InventoryDataInstance.GetItemAt(index);
        if (data == null || data.GetStaticData() == null) return;

        var stat = data.GetStaticData();
        m_TooltipPanel.Show(stat.GetDisplayName(), $"x{data.GetCount()}", slot.transform as RectTransform);
    }

    public void RequestHideTooltip()
    {
        if (m_TooltipPanel == null) 
            return;
        m_TooltipPanel.Hide();
    }
    //-----------------------------------
    // 工具
    //-----------------------------------
    public bool IsDragging() 
    {
        return InventoryDragContext.Instance != null 
            && InventoryDragContext.Instance.IsDragging();
    }


    private void Update()
    {
        // 正在拖拽 & 鼠标左键抬起 → 视作在空白处释放，取消拖拽
        if (InventoryDragContext.Instance != null && InventoryDragContext.Instance.IsDragging())
        {
            if (GlobalInputManager.Instance.m_LeftMouseButtonUp || GlobalInputManager.Instance.m_ESCKeyDown)
            {
                EndDragOutside(); // 内部会 Cleanup()
            }
        }
    }
    private void OnEnable()
    {
        StartSearchSequenceIfNeeded(); // Resume search when panel is opened again
    }
    private void OnDisable()
    {
        // 面板被隐藏/销毁时，若正拖拽，确保收尾
        if (InventoryDragContext.Instance != null && InventoryDragContext.Instance.IsDragging())
        {
            EndDragOutside();
        }
        StopSearchSequence(); // Stop search when panel is closed
    }
    private void OnApplicationFocus(bool hasFocus)
    {
        // 失去焦点时也取消，避免 Alt-Tab 等导致 ghost 悬挂
        if (!hasFocus && InventoryDragContext.Instance != null && InventoryDragContext.Instance.IsDragging())
        {
            EndDragOutside();
        }
    }
    public void OnSlotClick(InventoryGridItem inventoryGridItem, PointerEventData eventData)
    {
        if (inventoryGridItem == null)
            return;

        int index = inventoryGridItem.GetIndex();
        LootDataInstance dataInstance = GetItem(index);
        if (dataInstance == null || dataInstance.GetStaticData() == null)
            return;

        if (eventData != null && eventData.button == PointerEventData.InputButton.Left)
        {
            SelectIndex(index, true, eventData);
            return;
        }

        m_OnSlotPointerClickCB?.Invoke(this, index, dataInstance, eventData);
    }

    //-------------------------------------
    // 搜索
    //-------------------------------------
    public void StartSearchSequenceIfNeeded()
    {
        if (searchCoroutine != null) return;  // If already searching, do nothing

        searchCoroutine = StartCoroutine(SearchSequenceCoroutine());
    }

    public void StopSearchSequence()
    {
        if (searchCoroutine != null)
        {
            StopCoroutine(searchCoroutine);
            searchCoroutine = null;
        }
    }

    private IEnumerator SearchSequenceCoroutine()
    {
        if (m_InventoryDataInstance == null)
        {
            searchCoroutine = null;
            yield break;
        }

        int totalSlots = m_InventoryDataInstance.GetSlotCount();

        for (int i = 0; i < totalSlots; i++)
        {
            LootDataInstance item = m_InventoryDataInstance.GetItemAt(i);
            if (item == null || item.IsSearched())
                continue;

            InventoryGridItem gridItem = (i >= 0 && i < m_Slots.Count) ? m_Slots[i] : null;
            bool showSearchingUI = gridItem != null && gridItem.gameObject.activeInHierarchy;

            if (showSearchingUI)
            {
                gridItem.SetSearchMask(true);
                AttachMagnifierToSlot(gridItem);
                PlaySearchRotateTween(gridItem);
            }

            float duration = item.GetStaticData().GetSearchDuration();
            duration = Mathf.Max(GameConstants.MinSearchDuration, duration);

            yield return new WaitForSecondsRealtime(duration);

            item.SetSearched(true);

            if (showSearchingUI)
            {
                gridItem.SetSearchMask(false);
            }

            if (IsSlotInCurrentPage(i))
            {
                RefreshSlot(i);
            }
        }

        if (m_SearchOrbitTween != null && m_SearchOrbitTween.IsActive())
        {
            m_SearchOrbitTween.Kill(false);
            m_SearchOrbitTween = null;
        }

        if (m_SearchMagnifierRoot != null)
        {
            m_SearchMagnifierRoot.gameObject.SetActive(false);
        }

        searchCoroutine = null;
    }
    private void AttachMagnifierToSlot(InventoryGridItem gridItem)
    {
        if (m_SearchMagnifierRoot == null || gridItem == null) return;

        // parent the magnifier under a common UI canvas or optionally under the slot
        m_SearchMagnifierRoot.SetParent(gridItem.GetSearchAnchor(), false);

        // reset local position
        m_SearchMagnifierRoot.anchoredPosition = Vector2.zero;
        m_SearchMagnifierRoot.localScale = Vector3.one;
        m_SearchMagnifierRoot.gameObject.SetActive(true);
    }

    // Plays a circular orbit tween of the magnifier around the anchor
    private void PlaySearchRotateTween(InventoryGridItem gridItem)
    {
        if (m_SearchMagnifierRoot == null)
            return;

        if (m_SearchOrbitTween != null && m_SearchOrbitTween.IsActive())
        {
            m_SearchOrbitTween.Kill(false);
            m_SearchOrbitTween = null;
        }

        RectTransform rt = m_SearchMagnifierRoot;

        float radius = m_SearchOrbitRadius;
        rt.anchoredPosition = new Vector2(radius, 0f);

        m_SearchOrbitTween = DOVirtual.Float(0, 360, GameConstants.SearchRotateSpeed, angle =>
        {
            float rad = angle * Mathf.Deg2Rad;
            rt.anchoredPosition = new Vector2(Mathf.Cos(rad) * radius, Mathf.Sin(rad) * radius);
        })
        .SetEase(Ease.Linear)
        .SetSpeedBased(true)
        .SetLoops(-1, LoopType.Restart)
        .SetUpdate(UpdateType.Normal, true);   // 关键：ignore Time.timeScale
    }
    public InventoryDataInstance GetInventoryDataInstance()
    {
        return m_InventoryDataInstance;
    }

    //------------------------------
    //分页
    //------------------------------

    public int GetPageSlotLimit()
    {
        return Mathf.Max(1, m_PageSlotLimit);
    }

    public int GetPageCount()
    {
        if (m_InventoryDataInstance == null)
            return 1;

        int total = m_InventoryDataInstance.GetSlotCount();
        return Mathf.Max(1, Mathf.CeilToInt(total / (float)GetPageSlotLimit()));
    }

    public int GetCurrentPage()
    {
        return m_CurrentPage;
    }

    public void SetCurrentPage(int pageIndex)
    {
        int pageCount = GetPageCount();
        m_CurrentPage = Mathf.Clamp(pageIndex, 0, pageCount - 1);
        RefreshCurrentPage();
    }

    public void NextPage()
    {
        SetCurrentPage(m_CurrentPage + 1);
    }

    public void PrevPage()
    {
        SetCurrentPage(m_CurrentPage - 1);
    }

    private void ClampCurrentPage()
    {
        int pageCount = GetPageCount();
        m_CurrentPage = Mathf.Clamp(m_CurrentPage, 0, pageCount - 1);
    }

    private int GetCurrentPageStartIndex()
    {
        return m_CurrentPage * GetPageSlotLimit();
    }

    private int GetCurrentPageEndIndexExclusive()
    {
        if (m_InventoryDataInstance == null)
            return 0;

        return Mathf.Min(GetCurrentPageStartIndex() + GetPageSlotLimit(),
                         m_InventoryDataInstance.GetSlotCount());
    }

    private bool IsSlotInCurrentPage(int slotIndex)
    {
        int start = GetCurrentPageStartIndex();
        int end = GetCurrentPageEndIndexExclusive();
        return slotIndex >= start && slotIndex < end;
    }

    private void RefreshPageText()
    {
        if (m_PageTMP == null)
            return;

        m_PageTMP.text = $"{m_CurrentPage + 1}/{GetPageCount()}";
    }

    private void RefreshCurrentPage()
    {
        if (m_InventoryDataInstance == null)
            return;

        ClampCurrentPage();

        int total = m_InventoryDataInstance.GetSlotCount();
        int start = GetCurrentPageStartIndex();
        int end = Mathf.Min(start + GetPageSlotLimit(), total);

        for (int i = 0; i < m_Slots.Count; i++)
        {
            bool visible = i >= start && i < end && i < total;

            if (m_Slots[i] == null)
                continue;

            m_Slots[i].gameObject.SetActive(visible);

            if (visible)
            {
                RefreshSlot(i);
            }
        }

        RefreshPageText();
        RefreshFreeSlotCount();
        RefreshSelectionVisual();
        RequestHideTooltip();
        //RefreshSelectionVisual();
    }
    public int GetSelectedIndex()
    {
        return m_SelectedIndex;
    }
    public LootDataInstance GetSelectedItem()
    {
        if (!IsIndexValid(m_SelectedIndex))
            return null;

        return m_InventoryDataInstance.GetItemAt(m_SelectedIndex);
    }
    public void ClearSelection(bool notify = true, PointerEventData eventData = null)
    {
        bool changed = (m_SelectedIndex != -1);
        m_SelectedIndex = -1;
        RefreshSelectionVisual();
        if (changed && notify)
        {
            m_OnSlotPointerClickCB?.Invoke(this, -1, null, eventData);
        }
    }
    public void SelectIndex(int index, bool notify = true, PointerEventData eventData = null)
    {
        if (!IsIndexValid(index))
        {
            ClearSelection(notify, eventData);
            return;
        }

        LootDataInstance data = m_InventoryDataInstance.GetItemAt(index);
        if (data == null || data.GetStaticData() == null)
        {
            ClearSelection(notify, eventData);
            return;
        }

        if (m_SelectedIndex == index)
        {
            if (notify)
            {
                m_OnSlotPointerClickCB?.Invoke(this, index, data, eventData);
            }
            return;
        }

        m_SelectedIndex = index;
        RefreshSelectionVisual();

        if (notify)
        {
            m_OnSlotPointerClickCB?.Invoke(this, index, data, eventData);
        }
    }
    private void RefreshSelectionVisual()
    {
        for (int i = 0; i < m_Slots.Count; i++)
        {
            if (m_Slots[i] == null)
                continue;

            bool isSelected = (i == m_SelectedIndex);
            m_Slots[i].SetSelected(isSelected);
        }
    }

    //-----------------------------------------------
    // 拖拽
    //-----------------------------------------------
    public DragMode GetDragMode()
    {
        return m_DragMode;
    }

    public void SetDragMode(DragMode dragMode)
    {
        m_DragMode = dragMode;

        if (m_DragMode == DragMode.NoDrag && IsDragging())
        {
            EndDragOutside();
        }
    }

    public bool IsDragEnabled()
    {
        return m_DragMode == DragMode.Normal;
    }

    public bool CanReceiveDrop()
    {
        return m_DragMode == DragMode.Normal;
    }

    public bool CanStartDrag(int index)
    {
        if (m_DragMode != DragMode.Normal)
            return false;

        if (!IsIndexValid(index))
            return false;

        LootDataInstance item = m_InventoryDataInstance.GetItemAt(index);
        if (item == null || item.GetStaticData() == null)
            return false;

        if (!item.IsSearched())
            return false;

        return true;
    }
}
