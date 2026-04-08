using UnityEngine;
using UnityEngine.EventSystems;

public class DropMaskHandler : MonoBehaviour, IDropHandler
{
    public void OnDrop(PointerEventData eventData)
    {
        if (InventoryDragContext.Instance != null && InventoryDragContext.Instance.IsDragging())
        {
            // 发生拖拽中的物品在此处松手 → 丢弃
            Vector2 screenPos = eventData.position;
            InventoryDragContext.Instance.HandleDropOnMask(screenPos);
        }
    }
}