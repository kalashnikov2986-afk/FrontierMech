using UnityEngine;
using System.Collections.Generic;
using UnityEngine.EventSystems;

public class GenericButtonGroup : MonoBehaviour
{
    // 按钮列表，包含在这个组内的所有按钮
    private List<GenericButton> m_ButtonList = new List<GenericButton>();

    //-----------------------------------
    // 按钮组管理
    //-----------------------------------
    public void RegisterButton(GenericButton button)
    {
        if (!m_ButtonList.Contains(button))
        {
            m_ButtonList.Add(button);
            button.m_OnSelect += OnButtonSelected;
            button.m_OnDeselect += OnButtonDeselected;
        }
    }

    public void UnregisterButton(GenericButton button)
    {
        if (m_ButtonList.Contains(button))
        {
            m_ButtonList.Remove(button);
            button.m_OnSelect -= OnButtonSelected;
            button.m_OnDeselect -= OnButtonDeselected;
        }
    }

    //-----------------------------------
    // 按钮选中与取消选中逻辑
    //-----------------------------------
    private void OnButtonSelected()
    {
        // 当一个按钮被选中时，取消其他按钮的选中状态
        GenericButton selectedButton = (GenericButton)EventSystem.current.currentSelectedGameObject.GetComponent<GenericButton>();

        foreach (GenericButton button in m_ButtonList)
        {
            if (button != selectedButton)
            {
                button.Deselect();  // 手动取消其他按钮的选中状态
            }
        }
    }

    private void OnButtonDeselected()
    {
        // 如果需要，可以添加 deselect 之后的额外逻辑
    }

    //-----------------------------------
    // 额外功能（可选）
    //-----------------------------------
    // 提供一个接口，用于重置所有按钮状态
    public void ResetAllButtons()
    {
        foreach (GenericButton button in m_ButtonList)
        {
            button.Deselect();
        }
    }

    // 通过按钮的索引来选择按钮
    public void SelectButtonAt(int index)
    {
        if (index >= 0 && index < m_ButtonList.Count)
        {
            m_ButtonList[index].SetBadge(true);  // 可选：提示层显示
            m_ButtonList[index].m_OnSelect?.Invoke();
        }
    }
}
