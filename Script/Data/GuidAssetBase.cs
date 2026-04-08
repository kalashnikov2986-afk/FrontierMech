//-----------------------------------
// GuidAssetBase
//-----------------------------------
using System;
using UnityEngine;

#if UNITY_EDITOR
using System.IO;
using UnityEditor;
#endif

public abstract class GuidAssetBase : ScriptableObject
{
    public enum GuidInitPolicy
    {
        AssetFileName,      // 取文件名（你现在 TaskDataAsset 的行为）
        AssetDatabaseGuid,  // 取 Unity 资产的 GUID（更稳：移动/改名不影响）
        Random32            // Guid.NewGuid().ToString("N")：32 位无连字符
    }

    // 仅作为默认兜底存储；如果派生类要用自己的字段（如 m_TaskGuid），覆写 GuidField 即可。
    [SerializeField]
    private string m_Guid;

    //-----------------------------------
    // Override point: Guid 的真实存储位置
    //-----------------------------------
    protected virtual string GuidField
    {
        get { return m_Guid; }
        set { m_Guid = value; }
    }

    //-----------------------------------
    // Override point: Guid 初始化策略
    //-----------------------------------
    protected virtual GuidInitPolicy InitPolicy
    {
        get { return GuidInitPolicy.AssetFileName; }
    }

    //-----------------------------------
    // Public
    //-----------------------------------
    public string AssetGuid
    {
        get { return GuidField; }
    }

#if UNITY_EDITOR
    //-----------------------------------
    // Unity - OnValidate (Editor only)
    //-----------------------------------
    protected virtual void OnValidate()
    {
        ValidateGuid();
        ValidateAsset();
    }

    //-----------------------------------
    // Guid validation / init
    //-----------------------------------
    protected void ValidateGuid()
    {
        if (!string.IsNullOrEmpty(GuidField))
            return;

        string guid = null;

        if (InitPolicy == GuidInitPolicy.AssetDatabaseGuid)
        {
            guid = ResolveAssetDatabaseGuid();
        }
        else if (InitPolicy == GuidInitPolicy.AssetFileName)
        {
            guid = ResolveAssetFileName();
        }
        else // Random32
        {
            guid = Guid.NewGuid().ToString("N"); // "N" = 32 digits, no hyphens :contentReference[oaicite:2]{index=2}
        }

        if (string.IsNullOrEmpty(guid))
        {
            guid = Guid.NewGuid().ToString("N"); // fallback
        }

        GuidField = guid;
        EditorUtility.SetDirty(this); // 标记为已修改，确保保存 :contentReference[oaicite:3]{index=3}
    }

    private string ResolveAssetFileName()
    {
        string assetPath = AssetDatabase.GetAssetPath(this);
        if (string.IsNullOrEmpty(assetPath))
            return null;

        return Path.GetFileNameWithoutExtension(assetPath);
    }

    private string ResolveAssetDatabaseGuid()
    {
        // 方式 1：直接从对象取 GUID + local file id（更贴近 Unity 序列化引用结构）:contentReference[oaicite:4]{index=4}
        string guid;
        long localId;
        bool ok = AssetDatabase.TryGetGUIDAndLocalFileIdentifier(this, out guid, out localId);
        if (ok && !string.IsNullOrEmpty(guid))
            return guid;

        // 方式 2：从路径取 GUID（如果资产不存在会返回空）:contentReference[oaicite:5]{index=5}
        string assetPath = AssetDatabase.GetAssetPath(this);
        if (string.IsNullOrEmpty(assetPath))
            return null;

        return AssetDatabase.AssetPathToGUID(assetPath);
    }

    //-----------------------------------
    // Override point: 数据验证（派生类实现）
    //-----------------------------------
    protected virtual void ValidateAsset()
    {
        // default: do nothing
    }

    //-----------------------------------
    // Optional utilities
    //-----------------------------------
    [ContextMenu("Guid/Regenerate (DANGER)")]
    private void RegenerateGuidDanger()
    {
        GuidField = Guid.NewGuid().ToString("N");
        EditorUtility.SetDirty(this);
    }
#endif
}