using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class ItemPromptPanel : GenericPanelBase
{
    public BackpackPanel m_BackpackPanel;
    public LootContainerPanel m_LootContainerPanel;
    public EquipPanel m_EquipPanel;
    public SubContainerPanel m_SubContainerPanel;
    public ItemContextMenuPanel m_ItemContextMenuPanel;
    public StoragePanel m_StoragePanel;
    private ItemPromptMode m_CurWorkingMode;

    private readonly PlayerQuickbarItemResolver m_QuickbarResolver = new PlayerQuickbarItemResolver();

    public ItemPromptMode CurWorkingMode
    {
        get => m_CurWorkingMode;
    }



    protected override void Awake()
    {
        base.Awake();
        m_BackpackPanel.m_InventoryControl.m_OnSlotPointerClickCB += OnClickLootItem;
        m_LootContainerPanel.m_InventoryControl.m_OnSlotPointerClickCB += OnClickLootItem;
        m_StoragePanel.m_InventoryControl.m_OnSlotPointerClickCB += OnClickLootItem;
        m_EquipPanel.m_InventoryMech.m_OnSlotPointerClickCB += OnClickLootItem;
        m_EquipPanel.m_InventoryTrain.m_OnSlotPointerClickCB += OnClickLootItem;
        m_EquipPanel.m_InventorySecure.m_OnSlotPointerClickCB += OnClickLootItem;
        m_EquipPanel.m_InventoryTurrets.m_OnSlotPointerClickCB += OnClickLootItem;
        m_SubContainerPanel.m_InventoryControl.m_OnSlotPointerClickCB += OnClickLootItem;

        if (InventoryDragContext.Instance != null)
        {
            InventoryDragContext.Instance.m_OnDropSuccess += OnInventoryDropSuccess;
        }
    }
    private void OnDestroy()
    {
        if (InventoryDragContext.Instance != null)
        {
            InventoryDragContext.Instance.m_OnDropSuccess -= OnInventoryDropSuccess;
        }
    }
    private void OnInventoryDropSuccess(InventoryControl src, InventoryControl dst, int srcIndex, int dstIndex)
    {
        if (src != null && src != dst)
        {
            src.ClearSelection(false);
        }

        if (m_BackpackPanel != null && m_BackpackPanel.m_InventoryControl != null && m_BackpackPanel.m_InventoryControl != dst)
            m_BackpackPanel.m_InventoryControl.ClearSelection(false);

        if (m_LootContainerPanel != null && m_LootContainerPanel.m_InventoryControl != null && m_LootContainerPanel.m_InventoryControl != dst)
            m_LootContainerPanel.m_InventoryControl.ClearSelection(false);

        if (m_StoragePanel != null && m_StoragePanel.m_InventoryControl != null && m_StoragePanel.m_InventoryControl != dst)
            m_StoragePanel.m_InventoryControl.ClearSelection(false);

        if (m_SubContainerPanel != null && m_SubContainerPanel.m_InventoryControl != null && m_SubContainerPanel.m_InventoryControl != dst)
            m_SubContainerPanel.m_InventoryControl.ClearSelection(false);

        if (m_EquipPanel != null)
        {
            if (m_EquipPanel.m_InventoryMech != null && m_EquipPanel.m_InventoryMech != dst)
                m_EquipPanel.m_InventoryMech.ClearSelection(false);

            if (m_EquipPanel.m_InventoryTrain != null && m_EquipPanel.m_InventoryTrain != dst)
                m_EquipPanel.m_InventoryTrain.ClearSelection(false);

            if (m_EquipPanel.m_InventorySecure != null && m_EquipPanel.m_InventorySecure != dst)
                m_EquipPanel.m_InventorySecure.ClearSelection(false);

            if (m_EquipPanel.m_InventoryTurrets != null && m_EquipPanel.m_InventoryTurrets != dst)
                m_EquipPanel.m_InventoryTurrets.ClearSelection(false);
        }

        if (dst != null)
        {
            dst.SelectIndex(dstIndex, false);
        }

        QuickbarRuntime.Instance.ValidateAll(m_QuickbarResolver);
        OnQuickbarChanged();
    }
    public void OnQuickbarChanged()
    {
        if(LevelUIManager.Instance)
            LevelUIManager.Instance.m_CommonUI.m_QuickbarPanel.RefreshAll();
        else if (SystemUIManager.Instance)
        {
            SystemUIManager.Instance.m_SystemStoragePanel.m_QuickbarPanel.RefreshAll();
        }
    }
    private void OnClickLootItem(InventoryControl inventoryControl, int index, LootDataInstance dataInstance, PointerEventData eventData)
    {
        if (eventData == null)
        {
            return;
        }

        if (dataInstance == null)
        {
            return;
        }

        if (eventData.button == PointerEventData.InputButton.Left)
        {
            SelectExclusive(inventoryControl, index);

            if (m_ItemContextMenuPanel != null)
            {
                m_ItemContextMenuPanel.HideMenu();
            }

            // 双击：背包 <-> 已打开箱子 之间快速转移
            if (eventData.clickCount >= 2)
            {
                if (TryQuickTransfer(inventoryControl, index, dataInstance))
                {
                    return;
                }
            }

            // 单击：正常显示详情
            Show_SubContainerPanel(dataInstance);
            return;
        }

        if (eventData.button == PointerEventData.InputButton.Right)
        {
            SelectExclusive(inventoryControl, index);
            ShowItemContextMenu(inventoryControl, index, dataInstance, eventData.position);
            return;
        }
    }
    public enum ItemPromptMode
    {
        Backpack,
        Backpack_To_LootContainer,
        Backpack_To_Trade,
        Backpack_To_Storage,
        BackpackStorage_To_Trade,
        BackpackStorage_To_Blueprint,
        BackpackStorage_To_Decompose,
        BackpackStorage_To_Compose,
        BackpackStorage_To_Repair,
    }

    public void Show_Backpack_To_LootContainer(InventoryDataInstance inventoryDataInstance)
    {
        m_CurWorkingMode = ItemPromptMode.Backpack_To_LootContainer;
        m_BackpackPanel.m_InventoryControl.BindData(GlobalProfileManager.Instance.ActiveProfile.m_Backpack);
        m_BackpackPanel.ShowInstant();

        m_EquipPanel.m_InventoryMech.BindData(GlobalProfileManager.Instance.ActiveProfile.m_Mech);
        m_EquipPanel.m_InventoryTrain.BindData(GlobalProfileManager.Instance.ActiveProfile.m_Train);
        m_EquipPanel.m_InventorySecure.BindData(GlobalProfileManager.Instance.ActiveProfile.m_SecureBackpack);
        m_EquipPanel.m_InventoryTurrets.BindData(GlobalProfileManager.Instance.ActiveProfile.m_Turrets);
        m_EquipPanel.ShowInstant();

        m_LootContainerPanel.m_InventoryControl.BindData(inventoryDataInstance);
        m_LootContainerPanel.ShowInstant();

        m_StoragePanel.HideInstant();
        //m_SubContainerPanel.HideInstant();
        TryShowDefaultSubContainerForCurrentControlledUnit();

        RebuildQuickbarResolverFromProfile();
    }
    public void Show_Storage()
    {
        m_CurWorkingMode = ItemPromptMode.Backpack_To_Storage;
        m_BackpackPanel.m_InventoryControl.BindData(GlobalProfileManager.Instance.ActiveProfile.m_Backpack);
        m_BackpackPanel.ShowInstant();

        m_StoragePanel.m_InventoryControl.BindData(GlobalProfileManager.Instance.ActiveProfile.m_Storage);
        m_StoragePanel.ShowInstant();

        m_EquipPanel.m_InventoryMech.BindData(GlobalProfileManager.Instance.ActiveProfile.m_Mech);
        m_EquipPanel.m_InventoryTrain.BindData(GlobalProfileManager.Instance.ActiveProfile.m_Train);
        m_EquipPanel.m_InventorySecure.BindData(GlobalProfileManager.Instance.ActiveProfile.m_SecureBackpack);
        m_EquipPanel.m_InventoryTurrets.BindData(GlobalProfileManager.Instance.ActiveProfile.m_Turrets);
        m_EquipPanel.ShowInstant();

        //m_SubContainerPanel.HideInstant();
        TryShowDefaultSubContainerForCurrentControlledUnit();
        m_LootContainerPanel.HideInstant();

        RebuildQuickbarResolverFromProfile();
    }
    public void Show_Backpack()
    {
        m_CurWorkingMode = ItemPromptMode.Backpack_To_LootContainer;
        m_BackpackPanel.m_InventoryControl.BindData(GlobalProfileManager.Instance.ActiveProfile.m_Backpack);
        m_BackpackPanel.ShowInstant();

        m_EquipPanel.m_InventoryMech.BindData(GlobalProfileManager.Instance.ActiveProfile.m_Mech);
        m_EquipPanel.m_InventoryTrain.BindData(GlobalProfileManager.Instance.ActiveProfile.m_Train);
        m_EquipPanel.m_InventorySecure.BindData(GlobalProfileManager.Instance.ActiveProfile.m_SecureBackpack);
        m_EquipPanel.m_InventoryTurrets.BindData(GlobalProfileManager.Instance.ActiveProfile.m_Turrets);
        m_EquipPanel.ShowInstant();

        m_StoragePanel.HideInstant();

        //m_SubContainerPanel.HideInstant();
        TryShowDefaultSubContainerForCurrentControlledUnit();
        m_LootContainerPanel.HideInstant();

        RebuildQuickbarResolverFromProfile();
    }

    private void TryShowDefaultSubContainerForCurrentControlledUnit()
    {
        if(LevelUnitManager.Instance != null)
        {
            UnitCore uc = LevelUnitManager.Instance.GetCurrentControl();
            LootBindSystem lootBindSys = uc.GetLootBindSystem();
            if (lootBindSys != null)
            {
                Show_SubContainerPanel(lootBindSys.GetMechDataInstance());
            }
        }
    }

    public void Show_SubContainerPanel(LootDataInstance lootDataInstance)
    {
        m_SubContainerPanel.ShowItem(lootDataInstance);
    }

    //-----------------------------------
    // 显示当前模式下的 Item 右键菜单
    //-----------------------------------
    private void ShowItemContextMenu(
        InventoryControl panel,
        int slotIndex,
        LootDataInstance item,
        Vector2 screenPos)
    {
        if (m_ItemContextMenuPanel == null)
        {
            Debug.LogWarning("ItemPromptPanel: m_ItemContextMenuPanel 未绑定。");
            return;
        }

        if (item == null || item.GetStaticData() == null)
        {
            return;
        }

        List<ContextMenuEntry> entries = new List<ContextMenuEntry>();

        // 1) 使用
        if (item.CanUse())
        {
            ContextMenuEntry useEntry = new ContextMenuEntry(
                "使用",
                true,
                delegate
                {
                    item.Use(() => 
                    { // 数据已经在 LevelCombatItemEffect 里完成消耗，这里只负责刷新 UI
                        if (panel != null)
                        {
                            panel.RefreshAll();
                        }
                        if (LevelUIManager.Instance)
                            LevelUIManager.Instance.m_CommonUI.m_QuickbarPanel.RefreshAll();
                        else if (SystemUIManager.Instance)
                        {
                            SystemUIManager.Instance.m_SystemStoragePanel.m_QuickbarPanel.RefreshAll();
                        }
                    });
                });
            entries.Add(useEntry);
        }

        // 2) 丢弃
        if (item.CanDrop())
        {
            ContextMenuEntry dropEntry = new ContextMenuEntry(
                "丢弃",
                true,
                delegate
                {
                    item.Drop(panel, slotIndex);
                });
            entries.Add(dropEntry);
        }

        // 3) 分裂
        if (item.CanSplit())
        {
            ContextMenuEntry splitEntry = new ContextMenuEntry(
                "分裂",
                true,
                delegate
                {
                    item.SplitMenu(panel, slotIndex);
                });
            entries.Add(splitEntry);
        }
        // 4) 绑定到快捷栏（只对 CanUse 且必须是玩家拥有的物品开放）
        if (item.CanUse() && m_QuickbarResolver.IsPlayerOwnedItem(item))
        {
            // slot0..7 对应显示键 3..0
            for (int slot = 0; slot < QuickbarRuntime.SlotCount; slot++)
            {
                int capturedSlot = slot;
                string label = GetQuickbarSlotLabel(slot); // "绑定到快捷栏 3"...
                ContextMenuEntry bindEntry = new ContextMenuEntry(
                    label,
                    true,
                    delegate
                    {
                        bool ok = QuickbarRuntime.Instance.BindItem(capturedSlot, item, m_QuickbarResolver);
                        if (ok)
                        {
                            // 绑定后刷新（如果你有快捷栏 UI，这里也一起刷新）
                            RefreshAllVisibleInventoryControls();
                        }
                    });
                entries.Add(bindEntry);
            }
        }
        if (entries.Count == 0)
        {
            return;
        }

        m_ItemContextMenuPanel.ShowMenu(screenPos, entries);
    }

    protected override void OnShow(bool v)
    {
        /*
        if(!v)
        {
            m_ItemContextMenuPanel.HideInstant();
        }
        RebuildQuickbarResolverFromProfile();
        */
        base.OnShow(v);

        if (v)
        {
            RebuildQuickbarResolverFromProfile();
            OnQuickbarChanged();
        }
        else
        {
            if (m_ItemContextMenuPanel != null)
                m_ItemContextMenuPanel.HideInstant();
        }
    }
    public void InitQuickbarFromProfile()
    {
        RebuildQuickbarResolverFromProfile();
        OnQuickbarChanged();
    }
    private void RebuildQuickbarResolverFromProfile()
    {
        List<InventoryDataInstance> roots = new List<InventoryDataInstance>();

        if (GlobalProfileManager.Instance != null && GlobalProfileManager.Instance.ActiveProfile != null)
        {
            roots.Add(GlobalProfileManager.Instance.ActiveProfile.m_Backpack);
            roots.Add(GlobalProfileManager.Instance.ActiveProfile.m_SecureBackpack);
            roots.Add(GlobalProfileManager.Instance.ActiveProfile.m_Mech);
            roots.Add(GlobalProfileManager.Instance.ActiveProfile.m_Train);
            roots.Add(GlobalProfileManager.Instance.ActiveProfile.m_Turrets);
        }

        m_QuickbarResolver.SetPlayerRootInventories(roots);

        // 打开窗口时做一次校验（同类续绑）
        QuickbarRuntime.Instance.ValidateAll(m_QuickbarResolver);
        if (LevelUIManager.Instance)
        {
            // 注入到 UI slot
            int count = Mathf.Min(LevelUIManager.Instance.m_CommonUI.m_QuickbarPanel.m_QuickbarSlots.Count, QuickbarRuntime.SlotCount);
            for (int i = 0; i < count; i++)
            {
                if (LevelUIManager.Instance.m_CommonUI.m_QuickbarPanel.m_QuickbarSlots[i] != null)
                    LevelUIManager.Instance.m_CommonUI.m_QuickbarPanel.m_QuickbarSlots[i].BindRuntime(this, m_QuickbarResolver, i);
            }
        }
        else if (SystemUIManager.Instance)
        {
            // 注入到 UI slot
            int count = Mathf.Min(SystemUIManager.Instance.m_SystemStoragePanel.m_QuickbarPanel.m_QuickbarSlots.Count, QuickbarRuntime.SlotCount);
            for (int i = 0; i < count; i++)
            {
                if (SystemUIManager.Instance.m_SystemStoragePanel.m_QuickbarPanel.m_QuickbarSlots[i] != null)
                    SystemUIManager.Instance.m_SystemStoragePanel.m_QuickbarPanel.m_QuickbarSlots[i].BindRuntime(this, m_QuickbarResolver, i);
            }
        }
    }

    public void Update()
    {
        if (!m_IsShown)
            return;

        if (GlobalInputManager.Instance.m_FKeyDown)
        {
            TryQuickTransferSelected();
        }
    }

    public void RefreshAllVisibleInventoryControls()
    {
        if (m_BackpackPanel != null && m_BackpackPanel.gameObject.activeInHierarchy)
            m_BackpackPanel.m_InventoryControl.RefreshAll();

        if (m_LootContainerPanel != null && m_LootContainerPanel.gameObject.activeInHierarchy)
            m_LootContainerPanel.m_InventoryControl.RefreshAll();

        if (m_StoragePanel != null && m_StoragePanel.gameObject.activeInHierarchy)
            m_StoragePanel.m_InventoryControl.RefreshAll();

        if (m_SubContainerPanel != null && m_SubContainerPanel.gameObject.activeInHierarchy)
            m_SubContainerPanel.m_InventoryControl.RefreshAll();

        if (m_EquipPanel != null && m_EquipPanel.gameObject.activeInHierarchy)
        {
            m_EquipPanel.m_InventoryMech.RefreshAll();
            m_EquipPanel.m_InventoryTrain.RefreshAll();
            m_EquipPanel.m_InventorySecure.RefreshAll();
            m_EquipPanel.m_InventoryTurrets.RefreshAll();
        }
    }

    private string GetQuickbarSlotLabel(int slotIndex)
    {
        // 0..6 => 3..9, 7 => 0
        int keyNum = slotIndex + 3;
        if (keyNum == 10) keyNum = 0;
        return "绑定到快捷栏 " + keyNum;
    }
    public PlayerQuickbarItemResolver GetQuickbarItemResolver() { return m_QuickbarResolver; }

    private void SelectExclusive(InventoryControl targetControl, int index)
    {
        ClearSelectionsExcept(targetControl);

        if (targetControl != null)
        {
            targetControl.SelectIndex(index, false);
        }
    }

    private void ClearSelectionsExcept(InventoryControl exceptControl)
    {
        if (m_BackpackPanel != null && m_BackpackPanel.m_InventoryControl != null && m_BackpackPanel.m_InventoryControl != exceptControl)
            m_BackpackPanel.m_InventoryControl.ClearSelection(false);

        if (m_LootContainerPanel != null && m_LootContainerPanel.m_InventoryControl != null && m_LootContainerPanel.m_InventoryControl != exceptControl)
            m_LootContainerPanel.m_InventoryControl.ClearSelection(false);

        if (m_StoragePanel != null && m_StoragePanel.m_InventoryControl != null && m_StoragePanel.m_InventoryControl != exceptControl)
            m_StoragePanel.m_InventoryControl.ClearSelection(false);

        if (m_SubContainerPanel != null && m_SubContainerPanel.m_InventoryControl != null && m_SubContainerPanel.m_InventoryControl != exceptControl)
            m_SubContainerPanel.m_InventoryControl.ClearSelection(false);

        if (m_EquipPanel != null)
        {
            if (m_EquipPanel.m_InventoryMech != null && m_EquipPanel.m_InventoryMech != exceptControl)
                m_EquipPanel.m_InventoryMech.ClearSelection(false);

            if (m_EquipPanel.m_InventoryTrain != null && m_EquipPanel.m_InventoryTrain != exceptControl)
                m_EquipPanel.m_InventoryTrain.ClearSelection(false);

            if (m_EquipPanel.m_InventorySecure != null && m_EquipPanel.m_InventorySecure != exceptControl)
                m_EquipPanel.m_InventorySecure.ClearSelection(false);

            if (m_EquipPanel.m_InventoryTurrets != null && m_EquipPanel.m_InventoryTurrets != exceptControl)
                m_EquipPanel.m_InventoryTurrets.ClearSelection(false);
        }
    }
    private bool IsLootContainerTransferOpen()
    {
        return m_CurWorkingMode == ItemPromptMode.Backpack_To_LootContainer
            && m_BackpackPanel != null
            && m_BackpackPanel.m_InventoryControl != null
            && m_BackpackPanel.m_InventoryControl.GetInventoryDataInstance() != null
            && m_LootContainerPanel != null
            && m_LootContainerPanel.gameObject.activeInHierarchy
            && m_LootContainerPanel.m_InventoryControl != null
            && m_LootContainerPanel.m_InventoryControl.GetInventoryDataInstance() != null;
    }

    private bool TryQuickTransferSelected()
    {
        if (!IsLootContainerTransferOpen())
            return false;

        if (TryQuickTransferFromSelected(m_LootContainerPanel.m_InventoryControl))
            return true;

        if (TryQuickTransferFromSelected(m_BackpackPanel.m_InventoryControl))
            return true;

        return false;
    }

    private bool TryQuickTransferFromSelected(InventoryControl srcControl)
    {
        if (srcControl == null)
            return false;

        int srcIndex = srcControl.GetSelectedIndex();
        LootDataInstance item = srcControl.GetSelectedItem();

        if (srcIndex < 0 || item == null || item.GetStaticData() == null)
            return false;

        return TryQuickTransfer(srcControl, srcIndex, item);
    }

    private bool TryQuickTransfer(InventoryControl srcControl, int srcIndex, LootDataInstance item)
    {
        if (!IsLootContainerTransferOpen())
            return false;

        if (srcControl == null || item == null)
            return false;

        InventoryControl dstControl = null;

        if (srcControl == m_BackpackPanel.m_InventoryControl)
        {
            dstControl = m_LootContainerPanel.m_InventoryControl;
        }
        else if (srcControl == m_LootContainerPanel.m_InventoryControl)
        {
            dstControl = m_BackpackPanel.m_InventoryControl;
        }
        else
        {
            return false;
        }

        if (dstControl == null)
            return false;

        if (!srcControl.CanStartDrag(srcIndex))
            return false;

        int moved = dstControl.GetInventoryDataInstance().AutoPlace(item);
        if (moved <= 0)
        {
            GlobalAudioManager.Instance.PlayAudioByName("EndDragFail");
            return false;
        }

        srcControl.RefreshAll();
        dstControl.RefreshAll();

        dstControl.ClearSelection(false);

        if (srcControl.GetItem(srcIndex) != null)
            srcControl.SelectIndex(srcIndex, false);
        else
            srcControl.ClearSelection(false);

        QuickbarRuntime.Instance.ValidateAll(m_QuickbarResolver);
        OnQuickbarChanged();

        InventroyChangeEventData evt = new InventroyChangeEventData();
        evt.m_SrcLootInstance = srcControl.GetInventoryDataInstance();
        evt.m_DestLootInstance = dstControl.GetInventoryDataInstance();
        if (LevelEventManager.Instance)
            LevelEventManager.Instance.SendAll(CustomEventData.EventType.InventroyChangeEvent, evt);

        GlobalAudioManager.Instance.PlayAudioByName("EndDragSucc");
        return true;
    }
}
