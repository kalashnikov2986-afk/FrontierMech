using System.Collections.Generic;
using System.Text;
using UnityEngine;

public partial class GlobalDebugManager
{
    private void SendMail(string[] args)
    {
        GlobalGameMailboxManager mailbox = GlobalGameManager.Instance.m_GlobalGameMailboxManager;
        if (mailbox == null)
        {
            Debug.LogError("[MailboxTest] Mailbox manager is null.");
            return;
        }

        if (args == null || args.Length < 2)
        {
            Debug.LogError("[MailboxTest] Usage: sendmail <itemGuid> <amount>");
            return;
        }

        string itemGuid = args[0];
        if (string.IsNullOrEmpty(itemGuid))
        {
            Debug.LogError("[MailboxTest] itemGuid is null or empty.");
            return;
        }

        int amount;
        if (!int.TryParse(args[1], out amount))
        {
            Debug.LogError("[MailboxTest] amount parse failed. args[2]=" + args[1]);
            return;
        }

        if (amount <= 0)
        {
            Debug.LogError("[MailboxTest] amount must > 0.");
            return;
        }

        DataAssetLoot loot = GlobalStaticDataManager.Instance.m_GlobalLootDatabase.GetByGuid(itemGuid);
        if (loot == null)
        {
            Debug.LogError("[MailboxTest] Loot not found. guid=" + itemGuid);
            return;
        }

        int maxStack = loot.GetMaxStack();
        bool canStack = maxStack > 1;

        if (!canStack)
        {
            amount = 1;
        }

        int mailId = mailbox.AddItemMail(itemGuid, amount);

        Debug.Log(
            "[MailboxTest] Send mail. " +
            "mailId=" + mailId +
            " guid=" + itemGuid +
            " itemName=" + loot.GetDisplayName() +
            " canStack=" + canStack +
            " amount=" + amount);
    }
    private void ClaimMail(string[] args)
    {
        PlayerProfileRuntime profile = GlobalProfileManager.Instance.ActiveProfile;
        GlobalGameMailboxManager mailbox = GlobalGameManager.Instance.m_GlobalGameMailboxManager;

        if (profile == null || mailbox == null || profile.m_Mailbox == null)
        {
            Debug.LogError("[MailboxTest] Profile or mailbox is null.");
            return;
        }

        int mailId = -1;

        if (args != null && args.Length > 1)
        {
            int.TryParse(args[1], out mailId);
        }

        if (mailId < 0)
        {
            InventoryDataInstance mailboxInv = profile.m_Mailbox;
            for (int i = mailboxInv.GetSlotCount() - 1; i >= 0; i--)
            {
                LootDataInstance item = mailboxInv.GetItemAt(i);
                if (item != null)
                {
                    mailId = i;
                    break;
                }
            }
        }

        if (mailId < 0)
        {
            Debug.LogWarning("[MailboxTest] No mail item found in mailbox.");
            return;
        }

        bool ok = mailbox.TryClaim(mailId);
        Debug.Log("[MailboxTest] Claim mail. mailId=" + mailId + " ok=" + ok);
    }

    /*
     * add_loot <LootGuid> → 默认加到 backpack，数量=1

add_loot <LootGuid> <Count> → 默认加到 backpack

add_loot <bag> <LootGuid> <Count> → 指定背包
    */
    private void AddLootToPackage(string[] args)
    {
        // 用法提示
        if (args == null || args.Length <= 0)
        {
            Debug.Log("Usage: add_loot [backpack|secure|storage|mech|train|turrets] <LootGuid> [Count]");
            Debug.Log("Example: add_loot storage Loot_Medkit 5");
            return;
        }

        // 取 Profile
        PlayerProfileRuntime profile = null;
        if (GlobalProfileManager.Instance != null)
        {
            profile = GlobalProfileManager.Instance.ActiveProfile;
        }

        if (profile == null)
        {
            Debug.LogWarning("[AddLootToPackage] ActiveProfile is null.");
            return;
        }

        // -------- 解析参数 --------
        string invKey = "backpack";
        string lootGuid = null;
        int count = 1;

        if (args.Length == 1)
        {
            lootGuid = args[0];
        }
        else if (args.Length == 2)
        {
            lootGuid = args[0];

            string countStr = args[1];
            if (!string.IsNullOrEmpty(countStr) && (countStr[0] == 'x' || countStr[0] == 'X'))
            {
                countStr = countStr.Substring(1);
            }

            int parsed;
            if (int.TryParse(countStr, out parsed))
            {
                count = parsed;
            }
            else
            {
                Debug.LogWarning("[AddLootToPackage] Count parse failed, fallback to 1. arg=" + args[1]);
                count = 1;
            }
        }
        else
        {
            invKey = args[0];
            lootGuid = args[1];

            string countStr = args[2];
            if (!string.IsNullOrEmpty(countStr) && (countStr[0] == 'x' || countStr[0] == 'X'))
            {
                countStr = countStr.Substring(1);
            }

            int parsed;
            if (int.TryParse(countStr, out parsed))
            {
                count = parsed;
            }
            else
            {
                Debug.LogWarning("[AddLootToPackage] Count parse failed, fallback to 1. arg=" + args[2]);
                count = 1;
            }
        }

        if (string.IsNullOrEmpty(lootGuid))
        {
            Debug.LogWarning("[AddLootToPackage] LootGuid is empty.");
            return;
        }

        if (count <= 0)
        {
            Debug.LogWarning("[AddLootToPackage] Count <= 0, nothing to add.");
            return;
        }

        // -------- 找目标背包 --------
        InventoryDataInstance targetInv = null;
        string key = invKey != null ? invKey.Trim().ToLowerInvariant() : "backpack";

        if (key == "backpack" || key == "bp")
            targetInv = profile.m_Backpack;
        else if (key == "secure" || key == "sb" || key == "securebackpack")
            targetInv = profile.m_SecureBackpack;
        else if (key == "storage" || key == "st" || key == "warehouse")
            targetInv = profile.m_Storage;
        else if (key == "mech")
            targetInv = profile.m_Mech;
        else if (key == "train")
            targetInv = profile.m_Train;
        else if (key == "turrets" || key == "turret")
            targetInv = profile.m_Turrets;
        else
        {
            Debug.LogWarning("[AddLootToPackage] Unknown bag='" + invKey + "', fallback to backpack.");
            targetInv = profile.m_Backpack;
            key = "backpack";
        }

        if (targetInv == null)
        {
            Debug.LogWarning("[AddLootToPackage] Target inventory is null. bag=" + key);
            return;
        }

        // -------- 查静态数据 --------
        if (GlobalStaticDataManager.Instance == null || GlobalStaticDataManager.Instance.m_GlobalLootDatabase == null)
        {
            Debug.LogWarning("[AddLootToPackage] GlobalStaticDataManager or LootStaticDatabase is null.");
            return;
        }

        DataAssetLoot st = GlobalStaticDataManager.Instance.m_GlobalLootDatabase.GetByGuid(lootGuid);
        if (st == null)
        {
            Debug.LogWarning("[AddLootToPackage] Loot static not found. guid=" + lootGuid);
            return;
        }

        // -------- 执行加入（简单但不超堆叠上限）--------
        int maxStack = Mathf.Max(1, st.GetMaxStack());
        bool canStack = (maxStack > 1) && (st.GetMaxDurability() <= 0.0f);
        float durability = (st.GetMaxDurability() > 0.0f) ? st.GetMaxDurability() : 0.0f;

        int remain = count;
        int totalAdded = 0;

        while (remain > 0)
        {
            int make = canStack ? Mathf.Min(remain, maxStack) : 1;

            LootDataInstance inst = new LootDataInstance(st, make, durability, true);
            int moved = targetInv.AutoPlace(inst);

            totalAdded += moved;
            remain -= moved;

            // 放不进去/没空间：停止（调试功能不做复杂回滚）
            if (moved <= 0)
                break;

            // 部分堆叠但没空格开新堆：下一轮很可能 moved=0，直接停止
            if (moved < make)
                break;
        }

        if (totalAdded > 0)
        {
            if(LevelUIManager.Instance != null)
                LevelUIManager.Instance.m_CommonUI.m_ItemPromptPanel.RefreshAllVisibleInventoryControls();
            else if(SystemUIManager.Instance != null)
                SystemUIManager.Instance.m_SystemStoragePanel.m_ItemPromptPanel.RefreshAllVisibleInventoryControls();
            Debug.Log("[AddLootToPackage] Added " + totalAdded + "/" + count + " '" + lootGuid + "' -> " + key
                + (remain > 0 ? (" (remain=" + remain + ")") : ""));
        }
        else
        {
            Debug.LogWarning("[AddLootToPackage] Add failed (no space or filtered). guid=" + lootGuid + " bag=" + key);
        }
    }



    private void Dump_Package(string[] args)
    {
        PlayerProfileRuntime profile = GlobalProfileManager.Instance != null
            ? GlobalProfileManager.Instance.ActiveProfile
            : null;

        if (profile == null)
        {
            Debug.LogWarning("[dump_package] ActiveProfile is null.");
            return;
        }

        // dump one
        if (args != null && args.Length >= 1 && !string.IsNullOrEmpty(args[0]))
        {
            InventoryDataInstance inv = null;
            string invName = null;

            bool ok = TryGetInventoryByKey(profile, args[0], out inv, out invName);
            if (!ok || inv == null)
            {
                Debug.LogWarning("[dump_package] Unknown bagKey=" + args[0]);
                return;
            }

            DumpOneInventory(invName, inv);
            return;
        }

        // dump all
        DumpOneInventory("Backpack", profile.m_Backpack);
        DumpOneInventory("SecureBackpack", profile.m_SecureBackpack);
        DumpOneInventory("Storage", profile.m_Storage);
        DumpOneInventory("Mech", profile.m_Mech);
        DumpOneInventory("Train", profile.m_Train);
        DumpOneInventory("Turrets", profile.m_Turrets);
        DumpOneInventory("Mail", profile.m_Mailbox);
    }
    //-----------------------------------
    // helper: print inventory items name/slot/count
    //-----------------------------------
    private void DumpOneInventory(string name, InventoryDataInstance inv)
    {
        if (inv == null)
        {
            Debug.Log("[dump_package] " + name + ": <null>");
            return;
        }

        int slotCount = inv.GetSlotCount();
        int used = 0;

        StringBuilder sb = new StringBuilder(1024);
        sb.Append("[dump_package] ").Append(name)
          .Append(" slots=").Append(slotCount);

        sb.Append('\n');

        for (int i = 0; i < slotCount; i++)
        {
            LootDataInstance item = inv.GetItemAt(i);
            if (item == null) continue;

            DataAssetLoot st = item.GetStaticData();
            if (st == null) continue;

            used++;

            string displayName = st.GetDisplayName();
            if (string.IsNullOrEmpty(displayName)) displayName = st.name;

            string guid = st.AssetGuid;
            int count = item.GetCount();

            sb.Append("  #").Append(i)
              .Append(" ").Append(displayName);

            if (!string.IsNullOrEmpty(guid))
                sb.Append(" (").Append(guid).Append(")");

            sb.Append(" x").Append(count);

            // 需要的话也可以打开耐久：
            // float dura = item.GetDurability();
            // if (dura > 0.0f) sb.Append(" dura=").Append(dura.ToString("0.#"));

            sb.Append('\n');
        }

        int free = slotCount - used;
        if (free < 0) free = 0;

        sb.Append("  used=").Append(used)
          .Append(" free=").Append(free);

        Debug.Log(sb.ToString());
    }


    //-----------------------------------
    // helper: bagKey -> InventoryDataInstance
    //-----------------------------------
    private bool TryGetInventoryByKey(
        PlayerProfileRuntime profile,
        string bagKey,
        out InventoryDataInstance inv,
        out string invName)
    {
        inv = null;
        invName = null;

        if (profile == null || string.IsNullOrEmpty(bagKey))
            return false;

        string k = bagKey.Trim().ToLowerInvariant();

        if (k == "backpack")
        {
            inv = profile.m_Backpack;
            invName = "Backpack";
            return true;
        }
        if (k == "secure")
        {
            inv = profile.m_SecureBackpack;
            invName = "SecureBackpack";
            return true;
        }
        if (k == "storage")
        {
            inv = profile.m_Storage;
            invName = "Storage";
            return true;
        }
        if (k == "mech")
        {
            inv = profile.m_Mech;
            invName = "Mech";
            return true;
        }
        if (k == "train")
        {
            inv = profile.m_Train;
            invName = "Train";
            return true;
        }
        if (k == "turrets")
        {
            inv = profile.m_Turrets;
            invName = "Turrets";
            return true;
        }

        return false;
    }

    private void UnlockShopOffer(string[] args)
    {
        // 用法提示
        if (args == null || args.Length <= 1) return;
        GlobalGameManager.Instance.m_GlobalGameShopManager.UnlockShopOffer(args[0], args[1]);
        // 取 Profile
        //GlobalGameManager.Instance.m_GlobalGameComposeManager.UnlockRecipe(args[0]);
    }
}