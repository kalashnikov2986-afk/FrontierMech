using UnityEngine;

//-----------------------------------
// LootAmountUtility
//-----------------------------------
public static class LootAmountUtility
{
    public static int ResolveStackCount(DataAssetLoot itemStatic, DataAssetLootGroup.LootEntry.AmountLevel amountLevel, int amountLevelOffset)
    {
        if (itemStatic == null)
        {
            return 1;
        }

        int finalLevel = Mathf.Clamp((int)amountLevel + amountLevelOffset, 1, 4);
        float rate = GetRate((DataAssetLootGroup.LootEntry.AmountLevel)finalLevel);

        int maxStack = Mathf.Max(1, itemStatic.GetMaxStack());
        int result = Mathf.CeilToInt(maxStack * rate);
        return Mathf.Clamp(result, 1, maxStack);
    }

    public static float ResolveDurability(DataAssetLoot itemStatic, DataAssetLootGroup.LootEntry.AmountLevel amountLevel, int amountLevelOffset)
    {
        if (itemStatic == null)
        {
            return 0.0f;
        }

        int finalLevel = Mathf.Clamp((int)amountLevel + amountLevelOffset, 1, 4);
        float rate = GetRate((DataAssetLootGroup.LootEntry.AmountLevel)finalLevel);

        float maxDurability = Mathf.Max(0.0f, itemStatic.GetMaxDurability());
        if (maxDurability <= 0.0f)
        {
            return 0.0f;
        }

        return Mathf.Clamp(maxDurability * rate, 1.0f, maxDurability);
    }

    public static float GetRate(DataAssetLootGroup.LootEntry.AmountLevel amountLevel)
    {
        switch (amountLevel)
        {
            case DataAssetLootGroup.LootEntry.AmountLevel.Lv1:
                return 0.3f;
            case DataAssetLootGroup.LootEntry.AmountLevel.Lv2:
                return 0.7f;
            case DataAssetLootGroup.LootEntry.AmountLevel.Lv3:
                return 1.0f;
            case DataAssetLootGroup.LootEntry.AmountLevel.LvMax:
                return 1.0f;
            default:
                return 1.0f;
        }
    }
}