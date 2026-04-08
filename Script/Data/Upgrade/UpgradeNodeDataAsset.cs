//-----------------------------------
// UpgradeNodeDataAsset
// - 支持“多前置节点”(多个父节点)
// - 前置默认规则：ALL（所有 prerequisites 都激活，才可激活本节点）
// - 不再序列化 Children：Children 属于可推导/可缓存数据，避免重复数据不同步
//-----------------------------------
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

[CreateAssetMenu(menuName = "ScriptableObjects/Upgrade/UpgradeNode")]
public class UpgradeNodeDataAsset : ScriptableObject
{
    [Header("Identity")]
    [SerializeField] private string m_NodeGuid;

    [Header("Cost")]
    public TransferBundle m_UpgradeCost;

    [Header("Prerequisites (Parents)")]
    public List<UpgradeNodeDataAsset> m_Prerequisites = new List<UpgradeNodeDataAsset>();

    [Header("Gate")]
    public UnlockGate m_Gate;

    [Header("Effects")]
    public List<UpgradeEffectBase> m_Effects = new List<UpgradeEffectBase>();

    public string NodeGuid
    {
        get { return m_NodeGuid; }
    }

    /// <summary>
    /// 是否满足“所有前置节点均已解锁”的条件（仅检查 prerequisites）。
    /// Gate/Cost 是否满足，建议放到更高层的 UpgradeSystem 里统一判断。
    /// </summary>
    public bool ArePrerequisitesMet(HashSet<string> unlockedNodeGuids)
    {
        if (m_Prerequisites == null || m_Prerequisites.Count == 0)
            return true;

        if (unlockedNodeGuids == null)
            return false;

        int count = m_Prerequisites.Count;
        for (int i = 0; i < count; i++)
        {
            UpgradeNodeDataAsset pre = m_Prerequisites[i];
            if (pre == null)
                return false;

            string preGuid = pre.m_NodeGuid;
            if (string.IsNullOrEmpty(preGuid))
                return false;

            if (!unlockedNodeGuids.Contains(preGuid))
                return false;
        }

        return true;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {

        if (!string.IsNullOrEmpty(m_NodeGuid))
            return;

        string assetPath = AssetDatabase.GetAssetPath(this);
        if (!string.IsNullOrEmpty(assetPath))
        {
            // 用文件名（不含扩展名）作为“GUID”
            m_NodeGuid = Path.GetFileNameWithoutExtension(assetPath);
            EditorUtility.SetDirty(this);
            return;
        }

        // 兜底：如果还不是 asset（比如临时对象），再生成
        m_NodeGuid = System.Guid.NewGuid().ToString("N");
        EditorUtility.SetDirty(this);
    }
#endif
}
