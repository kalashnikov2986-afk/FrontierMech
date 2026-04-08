using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class ItemTooltipPanel : MonoBehaviour
{
    public RectTransform m_TooltipRoot;
    public TextMeshProUGUI m_NameText;
    public TextMeshProUGUI m_DescriptionText;
    public Image m_Icon;
    [SerializeField] private RectTransform m_PanelRoot;

    protected void Awake()
    {
        Hide();
    }

    public void Show(string name, string desc, RectTransform target)
    {
        gameObject.SetActive(true);
        m_NameText.text = name;
        m_DescriptionText.text = desc;
        PositionRelativeToItem(target);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    private void PositionRelativeToItem(RectTransform itemTransform)
    {
        if (itemTransform == null || m_TooltipRoot == null) return;

        RectTransform canvasRect = m_PanelRoot;
        if (canvasRect == null)
            canvasRect = m_TooltipRoot.root as RectTransform;

        Vector2 canvasSize = canvasRect.rect.size;
        Vector2 canvasPivotOffset = canvasRect.pivot * canvasSize;
        Vector2 tipSize = m_TooltipRoot.sizeDelta;

        // 获取 item 四角（世界空间）: 左下(0), 左上(1), 右上(2), 右下(3)
        Vector3[] worldCorners = new Vector3[4];
        itemTransform.GetWorldCorners(worldCorners);

        // 转为 canvas 本地坐标
        Vector2[] local = new Vector2[4];
        for (int i = 0; i < 4; ++i)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect,
                worldCorners[i],
                null,
                out local[i]);
        }

        // 默认：item 右下角 → tooltip 左上角（pivot = (0,1)）
        Vector2 targetLocal = local[3];  // item 右下
        Vector2 pivot = new Vector2(0f, 1f);
        Vector2 anchoredPos = targetLocal;  // 不再减 tipSize * pivot

        // 设定 tooltip 的 pivot
        m_TooltipRoot.pivot = pivot;
        m_TooltipRoot.anchoredPosition = anchoredPos;

        float minY = -canvasPivotOffset.y + tipSize.y;    // 因为 anchoredPos.y 是左上角，所以不能低于 tipHeight
        float maxY = canvasSize.y - canvasPivotOffset.y;
        // clamp anchoredPos.y between minY and maxY
        anchoredPos.y = Mathf.Clamp(anchoredPos.y, minY, maxY);

        // 钳制确保不出界
        float minX = -canvasPivotOffset.x + tipSize.x * pivot.x;
        float maxX = canvasSize.x - canvasPivotOffset.x - tipSize.x * (1f - pivot.x);

        anchoredPos.x = Mathf.Clamp(anchoredPos.x, minX, maxX);

        bool inside = (anchoredPos.x >= minX) &&
                      (anchoredPos.x + tipSize.x <= maxX + tipSize.x) &&
                      (anchoredPos.y - tipSize.y >= minY - tipSize.y) &&
                      (anchoredPos.y <= maxY);

        if (inside)
        {
            m_TooltipRoot.pivot = pivot;
            m_TooltipRoot.anchoredPosition = anchoredPos;
            return;
        }

        // 备用方案：item 左下 corner (local[0]) → tooltip 右上角（pivot = 1,1）
        targetLocal = local[0];
        pivot = new Vector2(1f, 1f);
        anchoredPos = targetLocal - Vector2.Scale(tipSize, pivot);

        anchoredPos.x = Mathf.Clamp(anchoredPos.x, minX, maxX);
        anchoredPos.y = Mathf.Clamp(anchoredPos.y, minY, maxY);

        m_TooltipRoot.pivot = pivot;
        m_TooltipRoot.anchoredPosition = anchoredPos;
    }


}
