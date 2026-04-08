using DG.Tweening;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

//-----------------------------------
// InventoryGridItem
// - 单个格子UI：图标/数量/名称(TMP)/耐久度条(Slider)
// - 拖拽：源格不变化；仅在 Panel EndDrop 时进行交换/放入
// - 高亮：拖拽经过该槽时排他点亮（由 Panel 控制）
// - 悬停：Lift/Scale Hover 动效（可开关） + 可选 Hover 高亮（避免与拖拽冲突）
//-----------------------------------
public class InventoryGridItem : MonoBehaviour,
    IBeginDragHandler, IDragHandler, IEndDragHandler,
    IDropHandler, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    //-----------------------------------
    // UI 引用
    //-----------------------------------
    [Header("UI")]
    [SerializeField] private RectTransform m_ContentParent;      // Hover 动画父节点（可指向格子内部 Content）
    [SerializeField] private Image m_IconImage;
    [SerializeField] private Image m_BackgroundImage;

    [SerializeField] private GameObject m_NameContent;
    [SerializeField] private TextMeshProUGUI m_NameText;         // 道具名（可为空）
    [SerializeField] private GameObject m_CountPanel;
    [SerializeField] private TextMeshProUGUI m_CountText;        // 叠堆数量

    [Header("Durability")]
    [SerializeField] private Slider m_DurabilitySlider;          // 0~1 使用 normalizedValue
    [SerializeField] private GameObject m_DurabilityRoot;        // 可选：容器开关

    [Header("悬停高亮")]
    [SerializeField] private GameObject m_HighlightGO;           // 槽位高亮
    
    [Header("选中高亮")]
    [SerializeField] private GameObject m_SelectedGO;

    [Header("Empty Visual")]
    [SerializeField] private GameObject m_EmptyPlaceholder;      // 空格子占位视觉（灰框/加号等）

    //-----------------------------------
    // 搜索遮罩（仅负责盖住本格子）
    //-----------------------------------
    [Header("Search Mask")]
    [SerializeField] private GameObject m_SearchMaskRoot;        // 本格子的搜索遮罩（半透明层）
    [SerializeField] private RectTransform m_SearchAnchor;       // 放大镜对齐锚点（一般就是 Content 或整个 Slot）
    //-----------------------------------
    // Hover 动画设置（参考 GenericGridItemUI）
    //-----------------------------------
    [Header("悬停设置（Hover）")]
    [SerializeField] private bool m_UsePointerHover = true;
    [SerializeField] private bool m_EnableLiftOnHover = true;
    [SerializeField] private float m_HoverLiftYPixels = 8f;
    [SerializeField] private bool m_EnableScaleOnHover = true;
    [SerializeField] private float m_HoverScale = 1.04f;

    //-----------------------------------
    // Hover 高亮设置（新增）
    //-----------------------------------
    [Header("悬停高亮")]
    [SerializeField] private bool m_EnableHighlightOnHover = true;     // 是否在 Hover 时显示高亮
    [SerializeField] private bool m_OnlyHighlightWhenHasContent = true;// 仅在有物品时才高亮

    [Header("通用动画")]
    [SerializeField] private float m_StateTweenTime = 0.12f;
    [SerializeField] private Ease m_StateTweenEase = Ease.OutQuad;

    [Header("Price")]
    [SerializeField] private GameObject m_PriceRoot;
    [SerializeField] private TextMeshProUGUI m_Credits;
    [SerializeField] private TextMeshProUGUI m_RareCredit;
    //-----------------------------------
    // 运行时
    //-----------------------------------
    [SerializeField] private int m_Index = -1;
    private InventoryControl m_Panel;
    private ShopBuyControl m_ShopPanel;
    private bool m_HasContent = false;
    private bool m_IsHovered = false;
    private bool m_IsSelected = false;
    private Vector2 m_ContentInitAnchoredPos;
    private Vector3 m_ContentInitScale;
    private Tween m_MoveTween;
    private Tween m_ScaleTween;

    //-----------------------------------
    // 生命周期
    //-----------------------------------
    private void Awake()
    {
        m_ContentInitAnchoredPos = m_ContentParent.anchoredPosition;
        m_ContentInitScale = m_ContentParent.localScale;
    }

    private void OnDisable()
    {
        KillAllTweens();
        // 防止失焦后残留高亮
        if (m_HighlightGO != null) m_HighlightGO.SetActive(false);
        m_IsHovered = false;
    }

    //-----------------------------------
    // 绑定
    //-----------------------------------
    public void BindPanel(InventoryControl panel, int index)
    {
        m_Panel = panel;
        m_ShopPanel = null;
        m_Index = index;
        SetHighlight(false);
        SetSelected(false);
        SetEmptyState(true);
    }
    public void BindShopPanel(ShopBuyControl panel, int index)
    {
        m_ShopPanel = panel;
        m_Panel = null;
        m_Index = index;

        SetHighlight(false);
        SetSelected(false);
        SetEmptyState(true);
    }
    public int GetIndex() { return m_Index; }

    //-----------------------------------
    // 内容刷新（由面板调用）
    //-----------------------------------
    public void SetContent(LootDataInstance data)
    {
        m_HasContent = (data != null);
        if(!m_HasContent)
        {
            SetEmptyState(!m_HasContent);
            return;
        }

        ApplyStaticContent(
        data.GetStaticData(),
        data.GetCount(),
        data.GetDurability(),
        !data.IsSearched());
        // 普通背包格子不显示价格
        SetPriceUI(false, 0, 0);
    }
    public void SetShopContent(ShopOfferRuntimeRecord entry)
    {
        DataAssetShopOffer offer = entry.GetShopOffer();
        DataAssetLoot staticData = entry.GetMainRewardStaticData();
        if (staticData == null)
        {
            SetContent(null);
            return;
        }

        ApplyStaticContent(
            staticData,
            Mathf.Max(1, staticData.GetDefaultCount()),
            staticData.GetMaxDurability(),
            false);
        //-----------------------------------
        // 1) 价格显示
        //-----------------------------------
        int credits = offer.m_Cost.m_Currency.m_Credits;
        int rareCredits = offer.m_Cost.m_Currency.m_RareCredits;
        SetPriceUI(true, credits, rareCredits);

        //-----------------------------------
        // 2) 剩余限购显示
        // m_CountText 改为显示当前剩余限购
        // -1 = 无限，不显示
        //-----------------------------------
        bool showLimit = offer.m_Limit >= 0;

        if (m_CountPanel != null)
            m_CountPanel.SetActive(showLimit);

        if (m_CountText != null)
        {
            if (showLimit)
            {
                m_CountText.gameObject.SetActive(true);
                m_CountText.text = entry.m_Remaining.ToString();
            }
            else
            {
                m_CountText.gameObject.SetActive(false);
            }
        }

        //-----------------------------------
        // 3) 商店格子不需要搜索遮罩
        //-----------------------------------
        if (m_SearchMaskRoot != null)
            m_SearchMaskRoot.SetActive(false);
    }
    private void ApplyStaticContent(
    DataAssetLoot staticData,
    int count,
    float durability,
    bool showSearchMask)
    {
        if (staticData == null)
        {
            m_HasContent = false;
            SetEmptyState(true);
            return;
        }

        m_HasContent = true;

        if (m_IconImage != null)
        {
            m_IconImage.sprite = staticData.GetIcon();
            m_IconImage.enabled = (staticData.GetIcon() != null);
            m_IconImage.color = staticData.GetRarityColor();
        }

        if (m_BackgroundImage != null)
            m_BackgroundImage.enabled = true;

        if (m_NameContent != null)
            m_NameContent.SetActive(true);

        if (m_NameText != null)
        {
            string displayName = staticData.GetDisplayName();
            if (!string.IsNullOrEmpty(displayName))
            {
                m_NameText.gameObject.SetActive(true);
                m_NameText.text = displayName;
            }
            else
            {
                m_NameText.gameObject.SetActive(false);
            }
        }

        bool isStackable = (staticData.GetMaxStack() > 1);
        bool showCountPanel = isStackable;
        bool showDurability = !isStackable
                              && (staticData.GetMaxDurability() > 0f)
                              && (durability >= 0f);

        if (m_CountPanel != null)
            m_CountPanel.SetActive(showCountPanel);

        if (m_CountText != null)
        {
            if (showCountPanel)
            {
                int shown = Mathf.Clamp(count, 1, Mathf.Max(1, staticData.GetMaxStack()));
                m_CountText.text = shown.ToString();
                m_CountText.gameObject.SetActive(true);
            }
            else
            {
                m_CountText.gameObject.SetActive(false);
            }
        }

        if (m_DurabilityRoot != null)
            m_DurabilityRoot.SetActive(showDurability);

        if (m_DurabilitySlider != null)
        {
            m_DurabilitySlider.normalizedValue = showDurability
                ? Mathf.Clamp01(durability / Mathf.Max(0.0001f, staticData.GetMaxDurability()))
                : 0f;
        }

        if (m_SearchMaskRoot != null)
            m_SearchMaskRoot.SetActive(showSearchMask);

        SetEmptyState(false);
    }
    private void SetEmptyState(bool empty)
    {
        m_IconImage.gameObject.SetActive(!empty);
        if (m_EmptyPlaceholder != null) 
            m_EmptyPlaceholder.SetActive(empty);
        if(empty)
        {
            m_NameContent.SetActive(false);
            m_DurabilityRoot.SetActive(false);
            m_CountPanel.SetActive(false);
            if (m_PriceRoot != null) m_PriceRoot.SetActive(false);
            // 空格时不显示搜索遮罩
            if (m_SearchMaskRoot != null)
                m_SearchMaskRoot.SetActive(false);
        }
    }

    public void SetHighlight(bool on)
    {
        if (m_HighlightGO != null) m_HighlightGO.SetActive(on);
    }

    //-----------------------------------
    // 拖拽
    //-----------------------------------
    public void OnBeginDrag(PointerEventData eventData)
    {
        if (m_Panel == null)
            return;

        if (!m_HasContent)
            return;

        if (!m_Panel.CanStartDrag(m_Index))
            return;

        m_Panel.ClearSelection(false);
        m_Panel.BeginDrag(this, m_IconImage != null ? m_IconImage.sprite : null);
        m_Panel.RequestHideTooltip();

        GlobalAudioManager.Instance.PlayAudioByName("BeginDrag");
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (m_Panel == null)
            return;
        if (!InventoryDragContext.Instance.IsDragging()) return;
        m_Panel.UpdateDrag(eventData.position);
    }
    public void OnEndDrag(PointerEventData eventData)
    {
        if (m_Panel == null)
            return;

        if (!InventoryDragContext.Instance.IsDragging())
            return;

        if (eventData != null && eventData.pointerCurrentRaycast.gameObject != null)
        {
            QuickbarSlotDropTarget quickbarTarget =
                eventData.pointerCurrentRaycast.gameObject.GetComponentInParent<QuickbarSlotDropTarget>();

            if (quickbarTarget != null)
            {
                return;
            }
        }

        InventoryGridItem target = null;
        if (eventData != null && eventData.pointerCurrentRaycast.gameObject != null)
        {
            target = eventData.pointerCurrentRaycast.gameObject.GetComponentInParent<InventoryGridItem>();
        }

        if (target != null)
        {
            InventoryControl targetPanel = target.GetPanel();
            if (targetPanel != null && targetPanel.CanReceiveDrop())
            {
                InventoryDragContext.Instance.TryCompleteDrop(targetPanel, target.GetIndex());
                return;
            }
        }

        m_Panel.EndDragOutside();
        GlobalAudioManager.Instance.PlayAudioByName("EndDragOut");
    }
    /*
    public void OnEndDrag(PointerEventData eventData)
    {
        if (m_Panel == null)
            return;

        // ⭐ 新增：如果落点是快捷栏 Slot，则不要走 EndDragOutside
        if (eventData != null && eventData.pointerCurrentRaycast.gameObject != null)
        {
            QuickbarSlotDropTarget quickbarTarget =
                eventData.pointerCurrentRaycast.gameObject.GetComponentInParent<QuickbarSlotDropTarget>();

            if (quickbarTarget != null)
            {
                // OnDrop 会在 QuickbarSlotDropTarget 里完成绑定并 Cleanup() drag context
                return;
            }
        }

        InventoryGridItem target = eventData.pointerCurrentRaycast.gameObject != null
            ? eventData.pointerCurrentRaycast.gameObject.GetComponentInParent<InventoryGridItem>()
            : null;
        if (target != null)
        {
            m_Panel.EndDragOnSlot(target);
            
        }
        else
        {
            m_Panel.EndDragOutside();
            GlobalAudioManager.Instance.PlayAudioByName("EndDragOut");
        }
    }
    */

    public void OnDrop(PointerEventData eventData)
    {
        if (m_Panel == null)
            return;

        if (!m_Panel.CanReceiveDrop())
            return;

        if (!InventoryDragContext.Instance.IsDragging())
            return;

        LootDataInstance tgtData = m_Panel.GetItem(m_Index);
        if (tgtData != null && !tgtData.IsSearched())
            return;

        InventoryDragContext.Instance.TryCompleteDrop(m_Panel, m_Index);
    }

    //-----------------------------------
    // 指针事件（Hover 动效 + 可选 Hover 高亮）
    //-----------------------------------
    public void OnPointerEnter(PointerEventData eventData)
    {
        // 拖拽期：交由 Panel 做排他高亮
        if (m_Panel != null && m_Panel.IsDragging())
        {
            if (m_Panel.CanReceiveDrop())
            {
                m_Panel.HoverSlot(this, true);
            }
        }
        else
        {
            if (m_EnableHighlightOnHover && (!m_OnlyHighlightWhenHasContent || m_HasContent))
                SetHighlight(true);

            if (m_HasContent)
            {
                if (m_Panel != null)
                    m_Panel.RequestShowTooltip(this);
                else if (m_ShopPanel != null)
                    m_ShopPanel.RequestShowTooltip(this);
            }
        }

        if (m_UsePointerHover)
            SetHover(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        // 拖拽期：交由 Panel 做排他高亮
        if (m_Panel != null && m_Panel.IsDragging())
        {
            m_Panel.HoverSlot(this, false);
        }
        else
        {
            if (m_EnableHighlightOnHover)
                SetHighlight(false);

            if (m_Panel != null)
                m_Panel.RequestHideTooltip();
            else if (m_ShopPanel != null)
                m_ShopPanel.RequestHideTooltip();
        }

        if (m_UsePointerHover) SetHover(false);
    }
    // 可供手柄/列表导航调用
    public void SetFocused(bool focused)
    {
        if (focused)
        {
            if (m_HasContent)
            {
                if (m_Panel != null)
                    m_Panel.RequestShowTooltip(this);
                else if (m_ShopPanel != null)
                    m_ShopPanel.RequestShowTooltip(this);
            }
            SetHover(true);
        }
        else
        {
            if (m_Panel != null)
                m_Panel.RequestHideTooltip();
            else if (m_ShopPanel != null)
                m_ShopPanel.RequestHideTooltip();
            SetHover(false);
        }
    }

    //-----------------------------------
    // Hover 视觉（Lift + Scale）
    //-----------------------------------
    private void SetHover(bool hover)
    {
        if (m_IsHovered == hover) return;
        m_IsHovered = hover;
        UpdateStateTween();
    }

    private void UpdateStateTween()
    {
        if (m_ContentParent == null) return;

        Vector2 targetPos = m_ContentInitAnchoredPos;
        if (m_EnableLiftOnHover && m_IsHovered)
        {
            targetPos.y += m_HoverLiftYPixels;
        }

        float scale = 1f;
        if (m_EnableScaleOnHover && m_IsHovered)
        {
            scale *= m_HoverScale;
        }
        Vector3 targetScale = m_ContentInitScale * scale;

        if (m_MoveTween != null && m_MoveTween.IsActive()) m_MoveTween.Kill(false);
        if (m_ScaleTween != null && m_ScaleTween.IsActive()) m_ScaleTween.Kill(false);

        m_MoveTween = m_ContentParent
            .DOAnchorPos(targetPos, m_StateTweenTime)
            .SetEase(m_StateTweenEase)
            .SetUpdate(true);

        m_ScaleTween = m_ContentParent
            .DOScale(targetScale, m_StateTweenTime)
            .SetEase(m_StateTweenEase)
            .SetUpdate(true);
    }

    private void KillAllTweens()
    {
        if (m_MoveTween != null && m_MoveTween.IsActive()) m_MoveTween.Kill(false);
        if (m_ScaleTween != null && m_ScaleTween.IsActive()) m_ScaleTween.Kill(false);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!m_HasContent)
            return;

        if (m_Panel != null)
        {
            LootDataInstance data = m_Panel.GetItem(m_Index);
            if (data == null || !data.IsSearched())
                return;

            m_Panel.OnSlotClick(this, eventData);
            return;
        }

        if (m_ShopPanel != null)
        {
            m_ShopPanel.OnSlotClick(this, eventData);
        }
    }

    //-----------------------------------
    // 搜索遮罩控制（由 Panel 调用）
    //-----------------------------------
    public void SetSearchMask(bool on)
    {
        if (m_SearchMaskRoot != null)
        {
            m_SearchMaskRoot.SetActive(on);
        }
    }

    public RectTransform GetSearchAnchor()
    {
        if (m_SearchAnchor != null)
        {
            return m_SearchAnchor;
        }
        return transform as RectTransform;
    }
    public void SetSelected(bool selected)
    {
        m_IsSelected = selected;
        if (m_SelectedGO != null)
            m_SelectedGO.SetActive(selected);
    }
    private void SetPriceUI(bool show, int credits, int rareCredits)
    {
        if (m_PriceRoot != null)
            m_PriceRoot.SetActive(show);

        if (!show)
            return;

        if (m_Credits != null)
        {
            bool hasCredits = credits > 0;
            m_Credits.gameObject.SetActive(hasCredits);
            if (hasCredits)
                m_Credits.text = credits.ToString();
        }

        if (m_RareCredit != null)
        {
            bool hasRare = rareCredits > 0;
            m_RareCredit.gameObject.SetActive(hasRare);
            if (hasRare)
                m_RareCredit.text = rareCredits.ToString();
        }
    }
    public InventoryControl GetPanel()
    {
        return m_Panel;
    }

    //-----------------------------------
    // InventoryGridItem - preview api
    //-----------------------------------
    public void SetPreviewContent(DataAssetLoot staticData, int count)
    {
        if (staticData == null)
        {
            m_HasContent = false;
            SetEmptyState(true);
            SetHighlight(false);
            SetSelected(false);
            SetPriceUI(false, 0, 0);
            return;
        }

        m_HasContent = true;

        ApplyStaticContent(
            staticData,
            Mathf.Max(1, count),
            staticData.GetMaxDurability(),
            false);

        SetHighlight(false);
        SetSelected(false);
        SetPriceUI(false, 0, 0);
    }

}
