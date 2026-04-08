using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
//-----------------------------------
// 通用右键菜单：单个按钮配置结构
//-----------------------------------
public struct ContextMenuEntry
{
    public string m_Label;        // 按钮文字
    public bool m_Interactable;   // 是否可点击
    public Action m_OnClick;      // 点击回调

    public ContextMenuEntry(string label, bool interactable, Action onClick)
    {
        m_Label = label;
        m_Interactable = interactable;
        m_OnClick = onClick;
    }
}
//-----------------------------------
// ItemContextMenuPanel
// 通用右键菜单（全局共用）
// - 继承自 GenericPanelBase：用 ShowPop / HideFade 等动画
// - 外部调用 ShowMenu(screenPos, entries)
//-----------------------------------
public class ItemContextMenuPanel : GenericPanelBase
{
    [Header("Buttons")]
    [SerializeField] private RectTransform m_ButtonContainer;   // 按钮父节点（有 VerticalLayoutGroup 之类）
    [SerializeField] private List<GenericButton> m_Buttons = new List<GenericButton>(); // 预制好的按钮（在 Inspector 拖 5 个进来）
    [Header("Canvas")]
    [SerializeField] private Canvas m_Canvas;    // 所在 Canvas，用于屏幕坐标转换                     // 所在 Canvas，用于屏幕坐标转换

    //-----------------------------------
    // 生命周期
    //-----------------------------------
    protected override void Awake()
    {
        base.Awake();

        // 如果没有在 Inspector 手动指定按钮列表，则自动从子节点中抓 GenericButton（兜底）
        if ((m_Buttons == null || m_Buttons.Count == 0) && m_ButtonContainer != null)
        {
            GenericButton[] buttons = m_ButtonContainer.GetComponentsInChildren<GenericButton>(true);
            if (buttons != null && buttons.Length > 0)
            {
                for (int i = 0; i < buttons.Length && i < 5; i++)
                {
                    m_Buttons.Add(buttons[i]);
                }
            }
        }

        ClearButtons();
        HideInstant();
    }

    //-----------------------------------
    // 对外接口：显示菜单
    //-----------------------------------
    public void ShowMenu(Vector2 screenPos, IList<ContextMenuEntry> entries)
    {
        ClearButtons();

        if (entries == null || entries.Count == 0)
        {
            HideInstant();
            return;
        }

        if (m_ButtonContainer == null || m_Buttons == null || m_Buttons.Count == 0)
        {
            Debug.LogWarning("ItemContextMenuPanel: m_ButtonContainer 或 m_Buttons 未设置。");
            return;
        }

        int capacity = m_Buttons.Count;
        int needed = entries.Count;
        if (needed > capacity)
        {
            needed = capacity;
            Debug.LogWarning("ItemContextMenuPanel: 右键菜单按钮数量超过预制上限，超出部分被忽略。");
        }

        //-----------------------------------
        // 计算菜单位置：ScreenPos -> Parent Rect 的 localPos
        //-----------------------------------
        if (m_Root != null)
        {
            RectTransform parentRect = m_Root.parent as RectTransform;

            if (parentRect != null)
            {
                Vector2 localPos;
                Camera cam = null;
                if (m_Canvas != null && m_Canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                {
                    cam = m_Canvas.worldCamera;
                }

                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    parentRect,
                    screenPos,
                    cam,
                    out localPos);

                // 把 anchoredPosition 设到鼠标位置附近
                m_Root.anchoredPosition = localPos;

                // ⭐ 核心：更新 GenericPanelBase 使用的“显示位置”
                // 避免 ShowPop / EndShow 把它重置回 Awake 记录的初始位置（通常是屏幕中心）
                m_ShownAnchoredPos = localPos;
            }
            else
            {
                // 没有父 RectTransform 时退化为直接用世界坐标
                m_Root.position = screenPos;
                m_ShownAnchoredPos = m_Root.anchoredPosition;
            }
        }

        //-----------------------------------
        // 按 entries 配置预制好的按钮
        //-----------------------------------
        for (int i = 0; i < needed; i++)
        {
            ContextMenuEntry entry = entries[i];
            GenericButton genericButton = m_Buttons[i];
            if (genericButton == null)
            {
                continue;
            }

            GameObject go = genericButton.gameObject;
            go.SetActive(true);

            Button button = go.GetComponentInChildren<Button>(true);
            TextMeshProUGUI label = go.GetComponentInChildren<TextMeshProUGUI>(true);

            if (label != null)
            {
                label.text = entry.m_Label;
            }

            if (button != null)
            {
                button.interactable = entry.m_Interactable;
                button.onClick.RemoveAllListeners();

                ContextMenuEntry capturedEntry = entry;
                button.onClick.AddListener(delegate
                {
                    if (capturedEntry.m_OnClick != null)
                    {
                        capturedEntry.m_OnClick.Invoke();
                    }
                    HideMenu();
                });
            }
        }

        // 把没有用到的按钮隐藏
        for (int i = needed; i < m_Buttons.Count; i++)
        {
            if (m_Buttons[i] != null)
            {
                m_Buttons[i].gameObject.SetActive(false);
            }
        }

        // 使用 GenericPanelBase 的弹出动画
        ShowPop();
    }

    //-----------------------------------
    // 对外接口：隐藏菜单
    //-----------------------------------
    public void HideMenu()
    {
        ClearButtons();
        // 使用淡出动画（也可以改成 HideInstant() 不要动画）
        HideFade();
    }

    //-----------------------------------
    // 清理按钮：只清监听 & 隐藏，不 Destroy
    //-----------------------------------
    private void ClearButtons()
    {
        if (m_Buttons == null)
        {
            return;
        }

        int count = m_Buttons.Count;
        for (int i = 0; i < count; i++)
        {
            GenericButton genericButton = m_Buttons[i];
            if (genericButton == null)
            {
                continue;
            }

            GameObject go = genericButton.gameObject;
            Button button = go.GetComponentInChildren<Button>(true);
            if (button != null)
            {
                button.onClick.RemoveAllListeners();
            }

            go.SetActive(false);
        }
    }

    //-----------------------------------
    // 背景遮罩点击回调（可选在 Overlay 上绑这个）
    //-----------------------------------
    public void OnClickBackground()
    {
        HideMenu();
    }
    private void Update()
    {
        // 菜单没显示 / 正在动画中 → 不处理
        if (!m_IsShown || m_IsAnimating)
        {
            return;
        }

        // 兜底输入：左键抬起 / 右键抬起 / ESC
        bool leftUp = false;
        bool rightUp = false;
        bool escDown = false;

        leftUp = GlobalInputManager.Instance.m_LeftMouseButtonUp;
            // 如果你有右键的标记，这里加上；没有就先注掉这一行
        rightUp = GlobalInputManager.Instance.m_RightMouseButtonUp;
        escDown = GlobalInputManager.Instance.m_ESCKeyDown;

        // 没有相关输入 → 不处理
        if (!leftUp && !rightUp && !escDown)
        {
            return;
        }

        // ESC 直接关
        if (escDown)
        {
            HideMenu();
            return;
        }

        // 鼠标位置是否在菜单矩形内？
        Vector2 screenPos = GlobalInputManager.Instance.m_MousePos;

        Camera cam = null;
        if (m_Canvas != null && m_Canvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            cam = m_Canvas.worldCamera;
        }

        bool inside = RectTransformUtility.RectangleContainsScreenPoint(m_Root, screenPos, cam);

        // 在菜单外点击 → 关闭菜单
        if (!inside)
        {
            HideMenu();
        }
    }
}
