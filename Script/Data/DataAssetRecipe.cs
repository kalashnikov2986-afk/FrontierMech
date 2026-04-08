using UnityEngine;

//-----------------------------------
// RecipeStaticData
//-----------------------------------
[CreateAssetMenu(fileName = "DataAssetRecipe_", menuName = "ScriptableObjects/Recipes/DataAssetRecipe")]
public class DataAssetRecipe : GuidAssetBase
{
    public TransferBundle m_Cost;//合成消耗（包含货币和物品）
    public TransferBundle m_Decompose;//分解获得（包含货币和物品）
    public ItemAmount m_Output;
}