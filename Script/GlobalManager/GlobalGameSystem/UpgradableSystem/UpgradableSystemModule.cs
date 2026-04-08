using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// UpgradableSystemModule
//-----------------------------------
public partial class UpgradableSystemModule
{
    public enum SystemStatus
    {
        Locked,
        Unlocked,
    }
    public UpgradableSystemType m_SystemType;
    private DataAssetUpgradeTree m_Tree;
    private SystemStatus m_bStatus = SystemStatus.Locked;
    private int m_Level = 0;
    private Action<UpgradableSystemType, UpgradableSystemModule, UpgradeNodeDataAsset> m_OnUpgradeCB;
    private Func<UpgradableSystemModule, UpgradeNodeDataAsset, bool> m_OnCanPayCostCB;
    private Action<UpgradableSystemModule, UpgradeNodeDataAsset> m_OnPayCostCB;
    private Func<UpgradableSystemModule, UpgradeNodeDataAsset, bool> m_OnIsGateMetCB;
    public void Initialize(string treeGuid
        ,Action<UpgradableSystemType, UpgradableSystemModule, UpgradeNodeDataAsset> onUpgradeCB
        ,Func<UpgradableSystemModule, UpgradeNodeDataAsset, bool> OnCanPayCostCB
        ,Action<UpgradableSystemModule, UpgradeNodeDataAsset> OnPayCostCB
        ,Func<UpgradableSystemModule, UpgradeNodeDataAsset, bool> OnIsGateMetCB
        )
    {
        m_OnCanPayCostCB = OnCanPayCostCB;
        m_OnPayCostCB = OnPayCostCB;
        m_OnIsGateMetCB = OnIsGateMetCB;
        m_OnUpgradeCB = onUpgradeCB;
        m_Tree = GlobalStaticDataManager.Instance.m_GlobalUpgradeTreeDatabase.GetByGuid(treeGuid);
    }
    public DataAssetUpgradeTree GetTree()
    {
        return m_Tree;
    }
    //-----------------------------------
    // CanUpgrade
    //-----------------------------------
    public bool CanUpgrade(string nodeGuid, out string reason)
    {
        reason = string.Empty;
        if (m_Tree == null) { reason = "Tree is null."; Debug.Log(reason); return false; }
        if (string.IsNullOrEmpty(nodeGuid)) { reason = "NodeGuid is empty."; Debug.Log(reason); return false; }

        UpgradeNodeDataAsset node = m_Tree.GetNodeByGuid(nodeGuid);
        if (node == null) { reason = "Node not found."; Debug.Log(reason); return false; }
        // 已升级则不允许
        if (GlobalProfileManager.Instance.ActiveProfile.m_SystemUpgradeProgressState.HasApplied(m_SystemType, nodeGuid))
        {
            reason = "Already applied.";
            Debug.Log(reason);
            return false;
        }
        if(GetStatus() == SystemStatus.Locked)
        {
            reason = "System is locked.";
            Debug.Log(reason);
            return false;
        }
        // 多前置（ALL）
        UpgradeProgressState progress = GlobalProfileManager.Instance.ActiveProfile.m_SystemUpgradeProgressState.GetOrCreate(m_SystemType);
        HashSet<string> unlocked = new HashSet<string>(progress.m_AppliedNodeGuids);
        if (!node.ArePrerequisitesMet(unlocked))
        {
            reason = "Prerequisites not met.";
            Debug.Log(reason);
            return false;
        }

        // 2) gate
        if (m_OnIsGateMetCB != null && !m_OnIsGateMetCB(this, node))
        {
            reason = "Gate not met.";
            Debug.Log(reason);
            return false;
        }

        // 3) cost
        if (m_OnCanPayCostCB != null && !m_OnCanPayCostCB(this, node))
        {
            reason = "Not enough cost.";
            Debug.Log(reason);
            return false;
        }
        return true;
    }
    //-----------------------------------
    // Try Upgrade
    //-----------------------------------
    public bool TryUpgrade(string nodeGuid, out string reason)
    {
        if (!CanUpgrade(nodeGuid, out reason))
            return false;

        UpgradeNodeDataAsset node = m_Tree.GetNodeByGuid(nodeGuid);
        if (node == null) { reason = "Node not found."; return false; }

        // 1) pay
        if (m_OnPayCostCB != null)
            m_OnPayCostCB(this, node);

        // 2) apply effects
        ApplyUpgrade(node);
        reason = string.Empty;
        return true;
    }
    //-----------------------------------
    // Apply
    //-----------------------------------
    protected void ApplyUpgrade(UpgradeNodeDataAsset node)
    {
        if (node == null)
            return;
        string nodeGuid = node.NodeGuid;
        if (string.IsNullOrEmpty(nodeGuid))
        {
            Debug.LogError("[UpgradableSystemModule] node.NodeGuid is empty.");
            return;
        }
        // 1) 写入“该系统”的升级进度（存档字段）
        if (GlobalProfileManager.Instance.ActiveProfile.m_SystemUpgradeProgressState.HasApplied(m_SystemType, nodeGuid))
        {
            Debug.LogWarning($"[UpgradableSystemModule] Node already applied: {m_SystemType} / {nodeGuid}");
            return;
        }

        GlobalProfileManager.Instance.ActiveProfile.m_SystemUpgradeProgressState.MarkApplied(m_SystemType, nodeGuid);

        // 2) 执行所有效果
        List<UpgradeEffectBase> effects = node.m_Effects;
        if (effects != null)
        {
            for (int i = 0; i < effects.Count; i++)
            {
                UpgradeEffectBase e = effects[i];
                if (e != null)
                    e.ApplyEffect();
            }
        }
        // 3) 事件通知（你原来的 event 仍然保留）
        m_OnUpgradeCB?.Invoke(m_SystemType, this, node);
    }
    public SystemStatus GetStatus()
    {
        return m_bStatus;
    }
    public void SetStatus(SystemStatus status)
    {
        m_bStatus = status;
    }
    public int GetLevel()
    {
        return m_Level;
    }
    public void SetLevel(int level)
    {
        m_Level = level;
    }
}
