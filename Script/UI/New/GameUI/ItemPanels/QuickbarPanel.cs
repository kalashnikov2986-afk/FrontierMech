using System.Collections.Generic;
using UnityEngine;

public class QuickbarPanel : GenericPanelBase
{
    [Header("Quickbar UI (8 slots)")]
    public List<QuickbarSlotDropTarget> m_QuickbarSlots = new List<QuickbarSlotDropTarget>();

    protected void Start()
    {
        RefreshAll();
        GlobalInputManager.Instance.m_On3KeyEvent += OnKey1;
        GlobalInputManager.Instance.m_On4KeyEvent += OnKey2;
        GlobalInputManager.Instance.m_On5KeyEvent += OnKey3;
        GlobalInputManager.Instance.m_On6KeyEvent += OnKey4;
        GlobalInputManager.Instance.m_On7KeyEvent += OnKey5;
        GlobalInputManager.Instance.m_On8KeyEvent += OnKey6;
        GlobalInputManager.Instance.m_On9KeyEvent += OnKey7;
        GlobalInputManager.Instance.m_On0KeyEvent += OnKey8;
    }
    public void RefreshAll()
    {
        if (m_QuickbarSlots == null)
            return;

        int count = m_QuickbarSlots.Count;
        for (int i = 0; i < count; i++)
        {
            QuickbarSlotDropTarget slot = m_QuickbarSlots[i];
            if (slot != null)
                slot.RefreshVisual();
        }
    }

    protected void OnDestroy()
    {
        GlobalInputManager.Instance.m_On3KeyEvent -= OnKey1;
        GlobalInputManager.Instance.m_On4KeyEvent -= OnKey2;
        GlobalInputManager.Instance.m_On5KeyEvent -= OnKey3;
        GlobalInputManager.Instance.m_On6KeyEvent -= OnKey4;
        GlobalInputManager.Instance.m_On7KeyEvent -= OnKey5;
        GlobalInputManager.Instance.m_On8KeyEvent -= OnKey6;
        GlobalInputManager.Instance.m_On9KeyEvent -= OnKey7;
        GlobalInputManager.Instance.m_On0KeyEvent -= OnKey8;
    }

    private void OnKey1(bool pressed) { if (pressed) TryUseSlot(0); }
    private void OnKey2(bool pressed) { if (pressed) TryUseSlot(1); }
    private void OnKey3(bool pressed) { if (pressed) TryUseSlot(2); }
    private void OnKey4(bool pressed) { if (pressed) TryUseSlot(3); }
    private void OnKey5(bool pressed) { if (pressed) TryUseSlot(4); }
    private void OnKey6(bool pressed) { if (pressed) TryUseSlot(5); }
    private void OnKey7(bool pressed) { if (pressed) TryUseSlot(6); }
    private void OnKey8(bool pressed) { if (pressed) TryUseSlot(7); }

    private void TryUseSlot(int slotIndex)
    {
        // 尝试使用
        bool used = QuickbarRuntime.Instance.TryUseSlot(slotIndex, LevelUIManager.Instance.m_CommonUI.m_ItemPromptPanel.GetQuickbarItemResolver(), RefreshAll);
        
    }
}
