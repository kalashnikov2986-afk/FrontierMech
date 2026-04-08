using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

//-----------------------------------
// QuickbarSlotDropTarget
// - 既是 Drop 目标，也是 Drag 源（用于“拖出解除绑定/拖到别的快捷格覆盖替换”）
// - 显示信息尽量与 InventoryGridItem 保持一致：图标/名称/数量/耐久（剩余/总量）
//-----------------------------------
public class QuickbarSlotDropTarget : MonoBehaviour,
    IDropHandler,
    IBeginDragHandler, IDragHandler, IEndDragHandler,
    IPointerEnterHandler, IPointerExitHandler
{
    [Header("Index (0..7)")]
    [SerializeField] private int m_SlotIndex = 0;

    [Header("Optional Highlight")]
    [SerializeField] private GameObject m_HighlightGO;

    //-----------------------------------
    // UI（对齐 InventoryGridItem 的展示元素）
    //-----------------------------------
    [Header("UI (Match InventoryGridItem)")]
    [SerializeField] private Image m_Icon;
    [SerializeField] private Image m_BackgroundImage;

    [SerializeField] private GameObject m_NameContent;
    [SerializeField] private TextMeshProUGUI m_NameText;

    [SerializeField] private GameObject m_CountPanel;
    [SerializeField] private TextMeshProUGUI m_CountText;

    [Header("Durability")]
    [SerializeField] private GameObject m_DurabilityRoot;
    [SerializeField] private Slider m_DurabilitySlider;
    [SerializeField] private TextMeshProUGUI m_DurabilityText; // “剩余/总量”（可不绑）

    [Header("Empty Visual")]
    [SerializeField] private GameObject m_EmptyGO;

    // 由窗口控制器注入（ItemPromptPanel）
    private PlayerQuickbarItemResolver m_Resolver;
    private ItemPromptPanel m_OwnerPanel;

    // quickbar 自己拖拽时用
    private bool m_IsDraggingSelf = false;
    private GameObject m_GhostObj;

    private void Awake()
    {
        // 初始隐藏高亮
        if (m_HighlightGO != null) m_HighlightGO.SetActive(false);
    }

    public int GetSlotIndex() { return m_SlotIndex; }

    public void BindRuntime(ItemPromptPanel ownerPanel, PlayerQuickbarItemResolver resolver, int slotIndex)
    {
        m_OwnerPanel = ownerPanel;
        m_Resolver = resolver;
        m_SlotIndex = slotIndex;
        RefreshVisual();
    }

    //-----------------------------------
    // UI 刷新
    //-----------------------------------
    public void RefreshVisual()
    {
        if (m_Resolver == null)
        {
            SetEmpty();
            return;
        }

        // 先校验一下，避免显示失效绑定
        QuickbarRuntime.Instance.ValidateSlot(m_SlotIndex, m_Resolver);

        QuickbarRuntime.BindingData b = QuickbarRuntime.Instance.GetBinding(m_SlotIndex);
        if (string.IsNullOrEmpty(b.m_ItemInstanceGuid))
        {
            SetEmpty();
            return;
        }

        LootDataInstance item = m_Resolver.ResolveByInstanceGuid(b.m_ItemInstanceGuid);
        if (item == null || item.GetStaticData() == null || !item.CanUse() || !m_Resolver.IsPlayerOwnedItem(item))
        {
            SetEmpty();
            return;
        }

        SetContent(item);
    }

    private void SetContent(LootDataInstance data)
    {
        if (data == null || data.GetStaticData() == null)
        {
            SetEmpty();
            return;
        }

        if (m_EmptyGO != null) m_EmptyGO.SetActive(false);

        // 图标/背景（对齐 InventoryGridItem）
        if (m_Icon != null)
        {
            m_Icon.gameObject.SetActive(true);
            m_Icon.sprite = data.GetStaticData().GetIcon();
            m_Icon.enabled = (m_Icon.sprite != null);

            // 稀有度色（InventoryGridItem 有做）
            m_Icon.color = data.GetStaticData().GetRarityColor();
        }

        //if (m_BackgroundImage != null)
        //    m_BackgroundImage.enabled = true;

        // 名称（InventoryGridItem 里写的是 name，这里用 StaticData.name 更合理）
        string displayName = data.GetStaticData().name;
        bool hasName = !string.IsNullOrEmpty(displayName);

        if (m_NameContent != null) m_NameContent.SetActive(hasName);
        if (m_NameText != null)
        {
            m_NameText.gameObject.SetActive(hasName);
            if (hasName) m_NameText.text = displayName;
        }

        // 数量（仅可堆叠时显示）
        int maxStack = data.GetStaticData().GetMaxStack();
        bool isStackable = (maxStack > 1);
        bool showCountPanel = isStackable;

        if (m_CountPanel != null) m_CountPanel.SetActive(showCountPanel);
        if (m_CountText != null)
        {
            m_CountText.gameObject.SetActive(showCountPanel);
            if (showCountPanel)
            {
                int shown = Mathf.Clamp(data.GetCount(), 1, Mathf.Max(1, maxStack));
                m_CountText.text = shown.ToString();
            }
        }

        // 耐久（可堆叠则不显示耐久）
        float maxDur = data.GetStaticData().GetMaxDurability();
        float curDur = data.GetDurability();

        bool showDurability = (!isStackable) && (maxDur > 0f) && (curDur >= 0f);

        if (m_DurabilityRoot != null) m_DurabilityRoot.SetActive(showDurability);
        if (m_DurabilitySlider != null)
        {
            m_DurabilitySlider.normalizedValue = showDurability
                ? Mathf.Clamp01(curDur / Mathf.Max(0.0001f, maxDur))
                : 0f;
        }

        if (m_DurabilityText != null)
        {
            m_DurabilityText.gameObject.SetActive(showDurability);
            if (showDurability)
            {
                int curInt = Mathf.RoundToInt(curDur);
                int maxInt = Mathf.RoundToInt(maxDur);
                m_DurabilityText.text = curInt.ToString() + "/" + maxInt.ToString();
            }
        }
    }

    private void SetEmpty()
    {
        if (m_EmptyGO != null) m_EmptyGO.SetActive(true);

        if (m_Icon != null)
        {
            m_Icon.sprite = null;
            m_Icon.enabled = false;
            m_Icon.gameObject.SetActive(false);
        }

        //if (m_BackgroundImage != null)
        //    m_BackgroundImage.enabled = false;

        if (m_NameContent != null) m_NameContent.SetActive(false);
        if (m_NameText != null) m_NameText.gameObject.SetActive(false);

        if (m_CountPanel != null) m_CountPanel.SetActive(false);
        if (m_CountText != null) m_CountText.gameObject.SetActive(false);

        if (m_DurabilityRoot != null) m_DurabilityRoot.SetActive(false);
        if (m_DurabilityText != null) m_DurabilityText.gameObject.SetActive(false);
        if (m_DurabilitySlider != null) m_DurabilitySlider.normalizedValue = 0f;
    }

    //-----------------------------------
    // 接收：从 Inventory 拖到快捷栏 -> 绑定
    //-----------------------------------
    public void OnDrop(PointerEventData eventData)
    {
        // 1) 优先处理：InventoryDragContext（背包/装备拖过来的）
        if (InventoryDragContext.Instance != null && InventoryDragContext.Instance.IsDragging())
        {
            LootDataInstance item = InventoryDragContext.Instance.GetSourceItem();
            if (item == null || item.GetStaticData() == null)
            {
                InventoryDragContext.Instance.Cleanup();
                return;
            }

            if (!item.CanUse())
            {
                InventoryDragContext.Instance.Cleanup();
                return;
            }

            if (m_Resolver == null || !m_Resolver.IsPlayerOwnedItem(item))
            {
                InventoryDragContext.Instance.Cleanup();
                return;
            }

            bool ok = QuickbarRuntime.Instance.BindItem(m_SlotIndex, item, m_Resolver);

            // ⭐ 这里必须 Cleanup，不然 ghost 会残留
            InventoryDragContext.Instance.Cleanup();

            if (ok)
            {
                RefreshVisual();
                if (m_OwnerPanel != null) m_OwnerPanel.OnQuickbarChanged();
            }
            return;
        }

        // 2) Quickbar 自己拖到 Quickbar -> 在 OnEndDrag 里统一处理（覆盖替换/移动）
    }

    //-----------------------------------
    // 快捷栏自身拖拽：用于覆盖替换/解除绑定
    //-----------------------------------
    public void OnBeginDrag(PointerEventData eventData)
    {
        if (m_Resolver == null)
            return;

        QuickbarRuntime.BindingData b = QuickbarRuntime.Instance.GetBinding(m_SlotIndex);
        if (string.IsNullOrEmpty(b.m_ItemInstanceGuid))
            return;

        LootDataInstance item = m_Resolver.ResolveByInstanceGuid(b.m_ItemInstanceGuid);
        if (item == null || item.GetStaticData() == null)
            return;

        if (!item.CanUse())
            return;

        m_IsDraggingSelf = true;

        // 创建一个最简 ghost（避免依赖 InventoryControl 的 CreateDragGhost）
        CreateGhost(item, eventData.position);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!m_IsDraggingSelf)
            return;

        if (m_GhostObj != null)
            m_GhostObj.transform.position = eventData.position;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!m_IsDraggingSelf)
            return;

        QuickbarSlotDropTarget targetSlot = null;

        if (eventData != null)
        {
            // 优先用 pointerCurrentRaycast
            if (eventData.pointerCurrentRaycast.gameObject != null)
            {
                targetSlot = eventData.pointerCurrentRaycast.gameObject.GetComponentInParent<QuickbarSlotDropTarget>();
            }

            // 兜底：有些 UI 层级会导致 currentRaycast 为空，用 pointerEnter 再取一次
            if (targetSlot == null && eventData.pointerEnter != null)
            {
                targetSlot = eventData.pointerEnter.GetComponentInParent<QuickbarSlotDropTarget>();
            }
        }

        if (targetSlot != null)
        {
            int dropSlotIndex = targetSlot.GetSlotIndex();

            if (dropSlotIndex == m_SlotIndex)
            {
                // 自己拖回自己：视为“重新拖入”，不做任何修改
            }
            else
            {
                // 覆盖替换：把“源格绑定的物品”绑定到目标格，并清空源格（移动绑定）
                QuickbarRuntime.BindingData b = QuickbarRuntime.Instance.GetBinding(m_SlotIndex);
                LootDataInstance srcItem = !string.IsNullOrEmpty(b.m_ItemInstanceGuid)
                    ? m_Resolver.ResolveByInstanceGuid(b.m_ItemInstanceGuid)
                    : null;

                if (srcItem != null && srcItem.GetStaticData() != null && srcItem.CanUse() && m_Resolver.IsPlayerOwnedItem(srcItem))
                {
                    bool ok = QuickbarRuntime.Instance.BindItem(dropSlotIndex, srcItem, m_Resolver);
                    if (ok)
                    {
                        QuickbarRuntime.Instance.ClearSlot(m_SlotIndex);
                        targetSlot.RefreshVisual();
                        if (m_OwnerPanel != null) m_OwnerPanel.OnQuickbarChanged();
                    }
                }
            }

            DestroyGhost();
            m_IsDraggingSelf = false;

            RefreshVisual();
            return;
        }

        // 快捷栏 -> 任何非快捷栏区域：解除绑定（不影响物品本体）
        QuickbarRuntime.Instance.ClearSlot(m_SlotIndex);

        if (m_OwnerPanel != null)
            m_OwnerPanel.OnQuickbarChanged();

        DestroyGhost();
        m_IsDraggingSelf = false;

        RefreshVisual();
    }

    //-----------------------------------
    // Pointer highlight
    //-----------------------------------
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (m_HighlightGO != null) m_HighlightGO.SetActive(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (m_HighlightGO != null) m_HighlightGO.SetActive(false);
    }

    //-----------------------------------
    // Ghost
    //-----------------------------------
    private void CreateGhost(LootDataInstance item, Vector2 screenPos)
    {
        DestroyGhost();

        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
            return;

        GameObject go = new GameObject("QuickbarDragGhost");
        go.transform.SetParent(canvas.transform, false);
        go.transform.position = screenPos;

        Image img = go.AddComponent<Image>();
        img.sprite = item.GetStaticData().GetIcon();
        img.raycastTarget = false; // 不要挡住 UI 射线

        CanvasGroup cg = go.AddComponent<CanvasGroup>();
        cg.blocksRaycasts = false;
        cg.interactable = false;

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(64f, 64f);

        m_GhostObj = go;
    }

    private void DestroyGhost()
    {
        if (m_GhostObj != null)
            Destroy(m_GhostObj);
        m_GhostObj = null;
    }
}
