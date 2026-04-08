//-----------------------------------
// InventoryDragContext
// - 全局拖拽上下文（跨 Panel 通信）
// - 用于在不同 InventoryControl 间传递拖拽数据
//-----------------------------------
using System;
using UnityEngine;

public class InventoryDragContext
{
    // 单例
    public static InventoryDragContext Instance { get; } = new InventoryDragContext();
    public Action m_OnDropCanceled; // 可选：取消回调
    // 拖拽会话状态
    private bool m_IsDragging = false;
    private InventoryControl m_SourcePanel;
    private int m_SourceIndex = -1;
    private LootDataInstance m_SourceItem;
    private GameObject m_GhostObj;

    // 回调：拖拽成功后触发（srcPanel, dstPanel, srcIndex, dstIndex）
    public Action<InventoryControl, InventoryControl, int, int> m_OnDropSuccess;
    public Action<InventoryControl, int, LootDataInstance, Vector2> m_OnDropToWorld;
    // 开始拖拽
    public void Begin(InventoryControl sourcePanel, int sourceIndex, LootDataInstance sourceItem, GameObject ghostObj)
    {
        m_IsDragging = true;
        m_SourcePanel = sourcePanel;
        m_SourceIndex = sourceIndex;
        m_SourceItem = sourceItem;
        m_GhostObj = ghostObj;
    }

    //-----------------------------------
    // 尝试完成拖拽
    //-----------------------------------
    public bool TryCompleteDrop(InventoryControl targetPanel, int targetIndex)
    {
        if (!m_IsDragging || m_SourcePanel == null || m_SourceItem == null)
            return false;

        bool success = false;

        if (targetPanel == m_SourcePanel)
        {
            success = m_SourcePanel.TrySwapItems(m_SourceIndex, targetIndex);
        }
        else
        {
            success = m_SourcePanel.TryTransferTo(targetPanel, m_SourceIndex, targetIndex);
        }

        if (success && m_OnDropSuccess != null)
        {
            m_OnDropSuccess.Invoke(m_SourcePanel, targetPanel, m_SourceIndex, targetIndex);
            GlobalAudioManager.Instance.PlayAudioByName("EndDragSucc");
            InventroyChangeEventData evt = new InventroyChangeEventData();
            evt.m_SrcLootInstance = m_SourcePanel.GetInventoryDataInstance();
            evt.m_DestLootInstance = targetPanel.GetInventoryDataInstance();
            if(LevelEventManager.Instance)
                LevelEventManager.Instance.SendAll(CustomEventData.EventType.InventroyChangeEvent, evt);
        }
            
        else
        {
            GlobalAudioManager.Instance.PlayAudioByName("EndDragFail");
        }
        Cleanup();
        return success;
    }

    //-----------------------------------
    // 清理 / 结束拖拽
    //-----------------------------------
    public void Cleanup()
    {
        m_IsDragging = false;
        m_SourcePanel = null;
        m_SourceItem = null;
        m_SourceIndex = -1;

        if (m_GhostObj != null)
            UnityEngine.Object.Destroy(m_GhostObj);

        m_GhostObj = null;
    }
    public void Cancel()
    {
        // 这里可以先触发取消回调，再清理
        if (m_IsDragging && m_OnDropCanceled != null)
            m_OnDropCanceled.Invoke();
        Cleanup();
    }
    public void HandleDropOnMask(Vector2 screenPos)
    {
        if (!m_IsDragging || m_SourceItem == null)
            return;

        // 触发行“丢弃”
        if (m_OnDropToWorld != null)
        {
            m_OnDropToWorld.Invoke(m_SourcePanel, m_SourceIndex, m_SourceItem, screenPos);
        }

        Cleanup();
    }

    //-----------------------------------
    // 工具接口
    //-----------------------------------
    public bool IsDragging() { return m_IsDragging; }
    public InventoryControl GetSourcePanel() { return m_SourcePanel; }
    public int GetSourceIndex() { return m_SourceIndex; }
    public LootDataInstance GetSourceItem() { return m_SourceItem; }
    public GameObject GetGhostObject()
    {
        return m_GhostObj;
    }

   
}
