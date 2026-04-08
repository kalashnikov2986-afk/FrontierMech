using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// RecipeStaticDatabase
//-----------------------------------
[CreateAssetMenu(
    fileName = "RecipeStaticDatabase",
    menuName = "ScriptableObjects/Global/RecipeStaticDatabase")]
public class GlobalRecipeStaticDatabase : ScriptableObject
{
    [SerializeField]
    private List<DataAssetRecipe> m_AllRecipes = new List<DataAssetRecipe>();

    [NonSerialized]
    private Dictionary<string, DataAssetRecipe> m_RecipeByGuid =
        new Dictionary<string, DataAssetRecipe>();

    //-----------------------------------
    // 构建索引
    //-----------------------------------
    public void BuildIndex()
    {
        if (m_RecipeByGuid == null)
        {
            m_RecipeByGuid = new Dictionary<string, DataAssetRecipe>();
        }
        else
        {
            m_RecipeByGuid.Clear();
        }

        for (int i = 0; i < m_AllRecipes.Count; i++)
        {
            DataAssetRecipe asset = m_AllRecipes[i];
            if (asset == null)
            {
                continue;
            }

            // 这里的 guid 实际就是“资产文件名ID”
            string guid = asset.AssetGuid;
            if (string.IsNullOrEmpty(guid))
            {
                Debug.LogWarning("[RecipeStaticDatabase] RecipeStaticDatabase ID 为空：" + asset.name);
                continue;
            }

            if (m_RecipeByGuid.ContainsKey(guid))
            {
                Debug.LogWarning("[RecipeStaticDatabase] 重复 ID（通常是资产重名）：" + guid + "，对象：" + asset.name);
                continue;
            }

            m_RecipeByGuid.Add(guid, asset);
        }
    }

    //-----------------------------------
    // GUID/ID 查找接口
    //-----------------------------------
    public DataAssetRecipe GetByGuid(string guid)
    {
        if (string.IsNullOrEmpty(guid))
        {
            Debug.LogWarning("[RecipeStaticDatabase] guid/id 为空。");
            return null;
        }

        if (m_RecipeByGuid == null || m_RecipeByGuid.Count == 0)
        {
            BuildIndex();
        }

        DataAssetRecipe result;
        if (m_RecipeByGuid.TryGetValue(guid, out result))
        {
            return result;
        }

        Debug.LogWarning("[RecipeStaticDatabase] 未找到 RecipeStaticDatabase，ID=" + guid);
        return null;
    }

    public List<DataAssetRecipe> GetAllRecipes()
    {
        return m_AllRecipes;
    }
}
