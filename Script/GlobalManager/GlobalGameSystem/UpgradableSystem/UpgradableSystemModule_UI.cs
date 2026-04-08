using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// UpgradableSystemModule
//-----------------------------------
public partial class UpgradableSystemModule
{
    //-----------------------------------
    // Query Helpers For UI
    //-----------------------------------
    public bool HasApplied(string nodeGuid)
    {
        return GlobalProfileManager.Instance.ActiveProfile.m_SystemUpgradeProgressState.HasApplied(m_SystemType, nodeGuid);
    }

    public UpgradeNodeDataAsset GetNode(string nodeGuid)
    {
        if (m_Tree == null || string.IsNullOrEmpty(nodeGuid))
            return null;

        return m_Tree.GetNodeByGuid(nodeGuid);
    }

    public bool ArePrerequisitesMetSilently(string nodeGuid)
    {
        UpgradeNodeDataAsset node = GetNode(nodeGuid);
        if (node == null)
            return false;

        UpgradeProgressState progress = GlobalProfileManager.Instance.ActiveProfile.m_SystemUpgradeProgressState.GetOrCreate(m_SystemType);
        HashSet<string> unlocked = new HashSet<string>(progress.m_AppliedNodeGuids);
        return node.ArePrerequisitesMet(unlocked);
    }

    public bool IsGateMetSilently(string nodeGuid)
    {
        UpgradeNodeDataAsset node = GetNode(nodeGuid);
        if (node == null)
            return false;

        if (m_OnIsGateMetCB == null)
            return true;

        return m_OnIsGateMetCB(this, node);
    }

    public bool CanPayCostSilently(string nodeGuid)
    {
        UpgradeNodeDataAsset node = GetNode(nodeGuid);
        if (node == null)
            return false;

        if (m_OnCanPayCostCB == null)
            return true;

        return m_OnCanPayCostCB(this, node);
    }

    public bool CanUpgradeSilently(string nodeGuid, out string reason)
    {
        reason = string.Empty;

        if (m_Tree == null)
        {
            reason = "Tree is null.";
            return false;
        }

        if (string.IsNullOrEmpty(nodeGuid))
        {
            reason = "NodeGuid is empty.";
            return false;
        }

        UpgradeNodeDataAsset node = m_Tree.GetNodeByGuid(nodeGuid);
        if (node == null)
        {
            reason = "Node not found.";
            return false;
        }

        if (HasApplied(nodeGuid))
        {
            reason = "Already applied.";
            return false;
        }

        if (GetStatus() == SystemStatus.Locked)
        {
            reason = "System is locked.";
            return false;
        }

        if (!ArePrerequisitesMetSilently(nodeGuid))
        {
            reason = "Prerequisites not met.";
            return false;
        }

        if (!IsGateMetSilently(nodeGuid))
        {
            reason = "Gate not met.";
            return false;
        }

        if (!CanPayCostSilently(nodeGuid))
        {
            reason = "Not enough cost.";
            return false;
        }

        return true;
    }
}