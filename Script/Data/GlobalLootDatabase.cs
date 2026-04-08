//-----------------------------------
// LootStaticDatabase
//-----------------------------------
using System;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;

//-----------------------------------
// LootKeyAttribute
//-----------------------------------
public class LootKeyAttribute : PropertyAttribute
{
}


[CreateAssetMenu(fileName = "GlobalLootDatabase", menuName = "ScriptableObjects/Global/GlobalLootDatabase")]
public class GlobalLootDatabase : DatabaseBase<DataAssetLoot>
{
    protected override string GetGuid(DataAssetLoot data)
    {
        return data.AssetGuid;
    }
    //-----------------------------------
    // 编辑器方法：从指定目录填充列表（参考你的实现）
    //-----------------------------------
#if UNITY_EDITOR
    [Header("Editor Populate")]
    public string m_FolderPath = "Assets/ScriptableObjects/Loot/Item";   // 默认路径，可在 Inspector 修改
    public bool m_ClearBeforePopulate = true;
    public bool m_RebuildIndexAfterPopulate = true;

    public void PopulateFromFolder()
    {
        if (string.IsNullOrEmpty(m_FolderPath) || !AssetDatabase.IsValidFolder(m_FolderPath))
        {
            Debug.LogWarning("[LootStaticDatabase] FolderPath 无效（必须是 Assets 下的有效文件夹）：" + m_FolderPath);
            return;
        }

        if (m_ClearBeforePopulate)
        {
            m_DataList.Clear();
        }

        // 在指定目录 + 子目录内搜索（FindAssets 本身就会包含 child folders）:contentReference[oaicite:1]{index=1}
        string filter = "t:" + typeof(DataAssetLoot).Name;
        string[] guids = AssetDatabase.FindAssets(filter, new string[] { m_FolderPath });

        for (int i = 0; i < guids.Length; i++)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guids[i]); // GUID -> path :contentReference[oaicite:2]{index=2}
            if (string.IsNullOrEmpty(assetPath))
            {
                continue;
            }

            DataAssetLoot loot = AssetDatabase.LoadAssetAtPath<DataAssetLoot>(assetPath); // path -> asset :contentReference[oaicite:3]{index=3}
            if (loot == null)
            {
                continue;
            }

            if (!m_DataList.Contains(loot))
            {
                m_DataList.Add(loot);
            }
        }

        // 可选：排序，减少版本 diff 噪音
        m_DataList.Sort(CompareByName);

        if (m_RebuildIndexAfterPopulate)
        {
            BuildIndex();
        }

        // 标记脏并保存资产（你的参考代码也是这个套路）:contentReference[oaicite:4]{index=4}
        EditorUtility.SetDirty(this);
        AssetDatabase.SaveAssets();

        Debug.Log("[LootStaticDatabase] Populated " + m_DataList.Count + " items from folder '" + m_FolderPath + "'.");
    }

    private static int CompareByName(DataAssetLoot a, DataAssetLoot b)
    {
        if (a == null && b == null) return 0;
        if (a == null) return 1;
        if (b == null) return -1;
        return string.CompareOrdinal(a.name, b.name);
    }
#endif

}
