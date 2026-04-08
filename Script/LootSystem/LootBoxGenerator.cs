//-----------------------------------
// LootBoxGenerator.cs
//-----------------------------------
using System;
using System.Collections.Generic;
using UnityEngine;

public static class LootBoxGenerator
{
    //-----------------------------------
    // GenerateAndFill
    //-----------------------------------
    public static LootBoxGenerateResult GenerateAndFill(
        DataAssetLootBoxTemplate template,
        InventoryDataInstance inventoryInstance,
        System.Random random)
    {
        LootBoxGenerateResult result = new LootBoxGenerateResult();

        if (template == null)
        {
            result.m_Success = false;
            result.m_ErrorMessage = "template is null.";
            return result;
        }

        if (inventoryInstance == null)
        {
            result.m_Success = false;
            result.m_ErrorMessage = "inventoryInstance is null.";
            return result;
        }

        if (random == null)
        {
            result.m_Success = false;
            result.m_ErrorMessage = "random is null.";
            return result;
        }

        DataAssetInventory inventoryStatic = template.GetInventoryStatic();
        if (inventoryStatic != null)
        {
            inventoryInstance.SetStaticData(inventoryStatic);
        }

        List<LootBoxSlotDefinition> slots = template.GetSlots();
        if (slots == null || slots.Count == 0)
        {
            result.m_Success = true;
            return result;
        }

        HashSet<string> pickedInBox = new HashSet<string>();
        int totalBudgetValue = 0;

        int slotCount = slots.Count;
        for (int i = 0; i < slotCount; i++)
        {
            LootBoxSlotDefinition slot = slots[i];
            if (slot == null)
            {
                continue;
            }

            DataAssetLootGroup sourceGroup = slot.GetSourceGroup();
            if (sourceGroup == null)
            {
                continue;
            }

            if (!ShouldRunSlot(slot, random))
            {
                continue;
            }

            int pickCount = ResolvePickCount(slot, random);
            if (pickCount <= 0)
            {
                continue;
            }

            HashSet<string> pickedInThisSlot = null;
            if (slot.NoDuplicateInThisSlot())
            {
                pickedInThisSlot = new HashSet<string>();
            }

            for (int pickIndex = 0; pickIndex < pickCount; pickIndex++)
            {
                DataAssetLootGroup.LootEntry entry = RollOneLootEntry(
                    sourceGroup,
                    slot,
                    random,
                    template.UniqueItemsInBox(),
                    pickedInBox,
                    pickedInThisSlot);

                if (entry == null)
                {
                    continue;
                }

                DataAssetLoot itemStatic = entry.m_ItemStatic;
                if (itemStatic == null)
                {
                    continue;
                }

                LootGeneratedEntry generatedEntry = BuildGeneratedEntry(slot, entry, itemStatic);
                if (generatedEntry == null)
                {
                    continue;
                }

                int itemBudgetValue = itemStatic.GetLootBudgetValue();
                int nextBudgetValue = totalBudgetValue + itemBudgetValue;

                if (template.GetMaxBudgetValue() > 0 && nextBudgetValue > template.GetMaxBudgetValue())
                {
                    continue;
                }

                LootDataInstance itemInstance = new LootDataInstance(
                    itemStatic,
                    generatedEntry.m_Count,
                    generatedEntry.m_Durability,
                    true);

                itemInstance.SetSearched(false);

                if (itemStatic.HasInnerInventory())
                {
                    itemInstance.GetOrCreateInnerInventory();
                }

                int moved = inventoryInstance.AutoPlace(itemInstance);
                if (moved <= 0)
                {
                    result.m_Success = true;
                    result.m_TotalBudgetValue = totalBudgetValue;
                    return result;
                }

                totalBudgetValue = nextBudgetValue;
                result.m_TotalGeneratedEntryCount++;
                result.m_Entries.Add(generatedEntry);

                string itemGuid = itemStatic.AssetGuid;
                if (!string.IsNullOrEmpty(itemGuid))
                {
                    if (template.UniqueItemsInBox() || itemStatic.NoDuplicateInSameBox())
                    {
                        pickedInBox.Add(itemGuid);
                    }

                    if (pickedInThisSlot != null)
                    {
                        pickedInThisSlot.Add(itemGuid);
                    }
                }
            }
        }

        result.m_Success = true;
        result.m_TotalBudgetValue = totalBudgetValue;
        return result;
    }

    //-----------------------------------
    // GenerateAndFillWithSeed
    //-----------------------------------
    public static LootBoxGenerateResult GenerateAndFillWithSeed(
        DataAssetLootBoxTemplate template,
        InventoryDataInstance inventoryInstance,
        int seed)
    {
        System.Random random = new System.Random(seed);
        return GenerateAndFill(template, inventoryInstance, random);
    }

    //-----------------------------------
    // ShouldRunSlot
    //-----------------------------------
    private static bool ShouldRunSlot(
        LootBoxSlotDefinition slot,
        System.Random random)
    {
        LootBoxSlotPickMode pickMode = slot.GetPickMode();

        if (pickMode == LootBoxSlotPickMode.GuaranteedPickOne ||
            pickMode == LootBoxSlotPickMode.GuaranteedPickMany)
        {
            return true;
        }

        double roll = random.NextDouble();
        return roll <= slot.GetChance();
    }

    //-----------------------------------
    // ResolvePickCount
    //-----------------------------------
    private static int ResolvePickCount(
        LootBoxSlotDefinition slot,
        System.Random random)
    {
        LootBoxSlotPickMode pickMode = slot.GetPickMode();

        if (pickMode == LootBoxSlotPickMode.GuaranteedPickOne ||
            pickMode == LootBoxSlotPickMode.OptionalPickOne)
        {
            return 1;
        }

        int minPickCount = slot.GetMinPickCount();
        int maxPickCount = slot.GetMaxPickCount();

        if (maxPickCount <= minPickCount)
        {
            return minPickCount;
        }

        return random.Next(minPickCount, maxPickCount + 1);
    }

    //-----------------------------------
    // RollOneLootEntry
    //-----------------------------------
    private static DataAssetLootGroup.LootEntry RollOneLootEntry(
        DataAssetLootGroup sourceGroup,
        LootBoxSlotDefinition slot,
        System.Random random,
        bool uniqueItemsInBox,
        HashSet<string> pickedInBox,
        HashSet<string> pickedInThisSlot)
    {
        if (sourceGroup == null || random == null)
        {
            return null;
        }

        List<DataAssetLootGroup.LootEntry> entries = sourceGroup.GetEntries();
        if (entries == null || entries.Count == 0)
        {
            return null;
        }

        List<DataAssetLootGroup.LootEntry> validEntries = new List<DataAssetLootGroup.LootEntry>();
        List<float> validWeights = new List<float>();

        float totalWeight = 0.0f;
        int entryCount = entries.Count;

        for (int i = 0; i < entryCount; i++)
        {
            DataAssetLootGroup.LootEntry entry = entries[i];
            if (entry == null)
            {
                continue;
            }

            DataAssetLoot itemStatic = entry.m_ItemStatic;
            if (itemStatic == null)
            {
                continue;
            }

            if (!itemStatic.AllowInRandomLoot())
            {
                continue;
            }

            if (entry.m_Weight <= 0.0f)
            {
                continue;
            }

            if (!PassSlotFilter(slot, itemStatic))
            {
                continue;
            }

            string itemGuid = itemStatic.AssetGuid;
            bool blockInBox = uniqueItemsInBox || itemStatic.NoDuplicateInSameBox();

            if (blockInBox && !string.IsNullOrEmpty(itemGuid) && pickedInBox != null && pickedInBox.Contains(itemGuid))
            {
                continue;
            }

            if (slot.NoDuplicateInThisSlot() && !string.IsNullOrEmpty(itemGuid) && pickedInThisSlot != null && pickedInThisSlot.Contains(itemGuid))
            {
                continue;
            }

            validEntries.Add(entry);
            validWeights.Add(entry.m_Weight);
            totalWeight += entry.m_Weight;
        }

        if (validEntries.Count == 0 || totalWeight <= 0.0f)
        {
            return null;
        }

        float roll = (float)(random.NextDouble() * totalWeight);
        float accum = 0.0f;

        int validCount = validEntries.Count;
        for (int i = 0; i < validCount; i++)
        {
            accum += validWeights[i];
            if (roll <= accum)
            {
                return validEntries[i];
            }
        }

        return validEntries[validCount - 1];
    }

    //-----------------------------------
    // PassSlotFilter
    //-----------------------------------
    private static bool PassSlotFilter(
        LootBoxSlotDefinition slot,
        DataAssetLoot itemStatic)
    {
        if (slot == null || itemStatic == null)
        {
            return false;
        }

        if (slot.UseFilterOverride())
        {
            if (!LootAcceptFilterUtility.CanAccept(itemStatic, slot.GetFilterOverride()))
            {
                return false;
            }
        }

        GameConstants.LootTagFlags requiredTags = slot.GetRequiredTags();
        if (requiredTags != GameConstants.LootTagFlags.None)
        {
            if ((itemStatic.GetLootTags() & requiredTags) == 0)
            {
                return false;
            }
        }

        GameConstants.LootTagFlags forbiddenTags = slot.GetForbiddenTags();
        if (forbiddenTags != GameConstants.LootTagFlags.None)
        {
            if ((itemStatic.GetLootTags() & forbiddenTags) != 0)
            {
                return false;
            }
        }

        return true;
    }

    //-----------------------------------
    // BuildGeneratedEntry
    //-----------------------------------
    private static LootGeneratedEntry BuildGeneratedEntry(
        LootBoxSlotDefinition slot,
        DataAssetLootGroup.LootEntry entry,
        DataAssetLoot itemStatic)
    {
        if (slot == null || entry == null || itemStatic == null)
        {
            return null;
        }

        LootGeneratedEntry generatedEntry = new LootGeneratedEntry();
        generatedEntry.m_ItemStatic = itemStatic;
        //generatedEntry.m_FromSlotKey = slot.GetSlotKey();

        int amountLevelOffset = slot.GetAmountLevelOffset();

        if (itemStatic.IsUseDurability())
        {
            generatedEntry.m_Count = 1;
            generatedEntry.m_Durability = LootAmountUtility.ResolveDurability(
                itemStatic,
                entry.m_AmountLv,
                amountLevelOffset);
        }
        else
        {
            generatedEntry.m_Count = LootAmountUtility.ResolveStackCount(
                itemStatic,
                entry.m_AmountLv,
                amountLevelOffset);

            generatedEntry.m_Durability = 0.0f;
        }

        return generatedEntry;
    }
}