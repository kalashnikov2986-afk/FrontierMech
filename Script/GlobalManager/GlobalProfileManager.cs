//-----------------------------------
// GlobalProfileManager.cs
// 负责玩家档案管理 + 存档/读档流程
//-----------------------------------
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class GlobalProfileManager : MonoBehaviour
{
    //-----------------------------------
    // 常量与配置
    //-----------------------------------
    private const int SAVE_FILE_VERSION = 1;
    private const string SAVE_FOLDER = "Profiles";
    private const string SAVE_FILE_PREFIX = "profile_";
    private const string SAVE_FILE_EXTENSION = ".json";

    public DataAssetInventory m_BackpackDataTemplate;
    public DataAssetInventory m_SecureBackpackDataTemplate;
    public DataAssetInventory m_StorageDataTemplate;
    public DataAssetInventory m_MechDataTemplate;
    public DataAssetInventory m_TrainDataTemplate;
    public DataAssetInventory m_TurretDataTemplate;
    public DataAssetInventory m_MailboxDataTemplate;

    //-----------------------------------
    // 单例实例（根据你工程惯例，可改为非单例或服务注入）
    //-----------------------------------
    public static GlobalProfileManager Instance { get; private set; } // 单例模式

    void Awake()
    {
        // 初始化单例
        if (Instance == null)
        {
            Instance = this;
            Initialize();
        }
        else
        {
            Instance.Initialize();
        }
    }
    //-----------------------------------
    // 当前激活的玩家档案对象
    //-----------------------------------
    private PlayerProfileRuntime m_ActiveProfile;
    public PlayerProfileRuntime ActiveProfile
    {
        get { return m_ActiveProfile; }
    }

    //-----------------------------------
    // 初始化方法
    //-----------------------------------
    private void Initialize()
    {
        // 确保保存目录存在
        string fullPath = Path.Combine(Application.persistentDataPath, SAVE_FOLDER);
        if (!Directory.Exists(fullPath))
        {
            Directory.CreateDirectory(fullPath);
        }
    }

    //-----------------------------------
    // 创建新档案
    //-----------------------------------
    public PlayerProfileRuntime CreateNewProfile(string profileName)
    {
        // 可扩展：检查同名档案是否存在
        PlayerProfileRuntime profile = new PlayerProfileRuntime(profileName);
        m_ActiveProfile = profile;

        // 初始化默认容器、默认仓库、背包、机甲、列车、炮塔槽位 etc.
        // 现在你的 InitializeDefaultContainers 还未实现，为避免运行时异常，建议暂时注释或加 try/catch。
        try
        {
            profile.InitializeDefaultContainers();
        }
        catch (NotImplementedException)
        {
            Debug.LogWarning("[GlobalProfileManager] InitializeDefaultContainers 尚未实现，目前新档案只初始化基本字段。");
        }
        GlobalGameManager.Instance.PostLoadProfile();

        RebuildRuntimeFromUpgrades(m_ActiveProfile);
        return profile;
    }

    //-----------------------------------
    // 切换激活档案（从磁盘加载）
    //-----------------------------------
    public bool LoadProfile(string profileName)
    {
        string filePath = GetSaveFilePath(profileName);

        if (!File.Exists(filePath))
        {
            Debug.LogWarning("[GlobalProfileManager] 想要加载的档案不存在: " + filePath);
            return false;
        }

        try
        {
            string json = File.ReadAllText(filePath);
            SaveRootDTO rootDto = JsonUtility.FromJson<SaveRootDTO>(json);
            if (rootDto == null)
            {
                Debug.LogError("[GlobalProfileManager] 读取的 JSON 反序列化为 SaveRootDTO 失败。");
                return false;
            }

            if (rootDto.m_Version != SAVE_FILE_VERSION)
            {
                Debug.LogWarning("[GlobalProfileManager] 存档版本不匹配：文件版本 "
                                 + rootDto.m_Version + "，当前版本 " + SAVE_FILE_VERSION + "。需要迁移。");
                // TODO: 实现迁移逻辑
            }

            // 创建一个 PlayerProfileRuntime 实例
            PlayerProfileRuntime profile = new PlayerProfileRuntime(profileName);
            m_ActiveProfile = profile;

            // 使用 FromDTO 填充 profile
            FromDTO(rootDto, profile);

            if (LevelUIManager.Instance != null && LevelUIManager.Instance.m_CommonUI != null)
            {
                ItemPromptPanel ipp = LevelUIManager.Instance.m_CommonUI.m_ItemPromptPanel;
                if (ipp != null)
                    ipp.InitQuickbarFromProfile();
            }
            GlobalGameManager.Instance.PostLoadProfile();

            RebuildRuntimeFromUpgrades(m_ActiveProfile);
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError("[GlobalProfileManager] 加载档案失败：" + ex);
            return false;
        }
    }

    //-----------------------------------
    // 保存当前激活档案
    //-----------------------------------
    public bool SaveActiveProfile()
    {
        if (m_ActiveProfile == null)
        {
            Debug.LogError("[GlobalProfileManager] 无激活档案，无法保存。");
            return false;
        }

        try
        {
            SaveRootDTO rootDto = ToDTO(m_ActiveProfile);
            string json = JsonUtility.ToJson(rootDto, true);
            string filePath = GetSaveFilePath(m_ActiveProfile.m_ProfileName);

            // 写入临时文件 -> 替换原文件 的安全流程
            string tmpPath = filePath + ".tmp";
            File.WriteAllText(tmpPath, json);
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }
            File.Move(tmpPath, filePath);

            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError("[GlobalProfileManager] 保存档案失败：" + ex);
            return false;
        }
    }

    //-----------------------------------
    // 得到存档路径
    //-----------------------------------
    private string GetSaveFilePath(string profileName)
    {
        string folder = Path.Combine(Application.persistentDataPath, SAVE_FOLDER);
        string fileName = SAVE_FILE_PREFIX + profileName + SAVE_FILE_EXTENSION;
        return Path.Combine(folder, fileName);
    }

    //-----------------------------------
    // ToDTO：将运行时 Profile 转成存档 DTO（顶层）
    //-----------------------------------
    private SaveRootDTO ToDTO(PlayerProfileRuntime profile)
    {
        SaveRootDTO root = new SaveRootDTO();
        root.m_Version = SAVE_FILE_VERSION;

        //-----------------------------------
        // 1. Profile 概要字段（SaveProfileDTO）
        //-----------------------------------
        SaveProfileDTO profileDto = new SaveProfileDTO();
        profileDto.m_ProfileName = profile.m_ProfileName;
        profileDto.m_ExperiencePoints = profile.m_ExperiencePoints;

        // 这些 Level/Unlocked 字段目前运行时还没有具体对应，先填 0 或后续再扩展
        profile.m_LastPlayed = DateTime.Now;
        profileDto.m_LastPlayed = profile.m_LastPlayed;
        profileDto.m_TotalPlayTimeSeconds = profile.m_TotalPlayTimeSeconds;
        profileDto.m_Credits = profile.m_Credits;
        profileDto.m_RareCredits = profile.m_RareCredits;
        profileDto.m_StoryChapter = profile.m_StoryChapter;
        profileDto.m_TutorialCompleted = profile.m_TutorialCompleted;
        profileDto.m_FirstTimeSetupCompleted = profile.m_FirstTimeSetupCompleted;
        profileDto.m_SystemUpgradeProgressState = profile.m_SystemUpgradeProgressState;
        profileDto.m_TaskProgress = profile.m_TaskProgress;
        profileDto.m_ShopProgress = profile.m_ShopProgress;
        root.m_Profile = profileDto;

        //-----------------------------------
        // 2. 账号货币（SaveCurrencyDTO）
        //-----------------------------------
        SaveCurrencyDTO currencyDto = new SaveCurrencyDTO();
        currencyDto.m_Credits = profile.m_Credits;
        currencyDto.m_RareCredits = profile.m_RareCredits;
        root.m_Currency = currencyDto;

        //-----------------------------------
        // 4. 全局统计（SaveStatsDTO） Dictionary<string,int> → List<SaveStatEntry>
        //-----------------------------------
        SaveStatsDTO statsDto = new SaveStatsDTO();
        if (profile.m_GlobalStats != null)
        {
            foreach (KeyValuePair<string, int> kv in profile.m_GlobalStats)
            {
                SaveStatsDTO.SaveStatEntry entry = new SaveStatsDTO.SaveStatEntry();
                entry.m_Key = kv.Key;
                entry.m_Value = kv.Value;
                statsDto.m_Stats.Add(entry);
            }
        }
        root.m_Stats = statsDto;

        //-----------------------------------
        // 5. EFT Raid 状态（SaveRaidDTO）
        //-----------------------------------
        SaveRaidDTO raidDto = new SaveRaidDTO();
        raidDto.m_OnGoingRaid = profile.m_OnGoingRaid;
        raidDto.m_LastRaidMap = profile.m_LastRaidMap;
        raidDto.m_LastRaidTimeTicks = profile.m_LastRaidTime.Ticks;
        raidDto.m_LastRaidExtracted = profile.m_LastRaidExtracted;
        root.m_Raid = raidDto;

        //-----------------------------------
        // 6. 容器字段（Backpack / SecureBackpack / Storage / Mech / Train）
        //-----------------------------------
        root.m_Backpack = MapInventory(profile.m_Backpack, "Backpack", root.m_SubInventories);
        root.m_SecureBackpack = MapInventory(profile.m_SecureBackpack, "SecureBackpack", root.m_SubInventories);
        root.m_Storage = MapInventory(profile.m_Storage, "Storage", root.m_SubInventories);
        root.m_Mech = MapInventory(profile.m_Mech, "Mech", root.m_SubInventories);
        root.m_Train = MapInventory(profile.m_Train, "Train", root.m_SubInventories);
        root.m_Turrets = MapInventory(profile.m_Turrets, "Turrets", root.m_SubInventories);

        root.m_Mailbox = MapInventory(profile.m_Mailbox, "Mailbox", root.m_SubInventories);


        //-----------------------------------
        // 7. Quickbar 绑定
        //-----------------------------------
        root.m_Quickbar = new SaveQuickbarDTO();
        root.m_Quickbar.m_Bindings = new SaveQuickbarDTO.SaveQuickbarBindingDTO[QuickbarRuntime.SlotCount];

        for (int i = 0; i < QuickbarRuntime.SlotCount; i++)
        {
            QuickbarRuntime.BindingData b = QuickbarRuntime.Instance.GetBinding(i);

            SaveQuickbarDTO.SaveQuickbarBindingDTO e = new SaveQuickbarDTO.SaveQuickbarBindingDTO();
            e.m_ItemInstanceGuid = b.m_ItemInstanceGuid;
            e.m_PreferredStaticGuid = b.m_PreferredStaticGuid;

            root.m_Quickbar.m_Bindings[i] = e;
        }

        return root;
    }

    //-----------------------------------
    // FromDTO：将存档 DTO 填回运行时 Profile（顶层）
    //-----------------------------------
    private void FromDTO(SaveRootDTO rootDto, PlayerProfileRuntime profile)
    {
        if (rootDto == null)
        {
            Debug.LogError("[GlobalProfileManager] FromDTO 收到的 SaveRootDTO 为 null。");
            return;
        }

        //-----------------------------------
        // 1. Profile 概要回填
        //-----------------------------------
        if (rootDto.m_Profile != null)
        {
            profile.m_ProfileName = rootDto.m_Profile.m_ProfileName;
            profile.m_ExperiencePoints = rootDto.m_Profile.m_ExperiencePoints;

            // 以前是从 m_UnlockedChapter 回填 StoryChapter，现在有单独的 m_StoryChapter
            profile.m_StoryChapter = rootDto.m_Profile.m_StoryChapter;

            profile.m_TotalPlayTimeSeconds = rootDto.m_Profile.m_TotalPlayTimeSeconds;
            profile.m_TutorialCompleted = rootDto.m_Profile.m_TutorialCompleted;
            profile.m_FirstTimeSetupCompleted = rootDto.m_Profile.m_FirstTimeSetupCompleted;
            profile.m_SystemUpgradeProgressState = rootDto.m_Profile.m_SystemUpgradeProgressState;
            profile.m_TaskProgress = rootDto.m_Profile.m_TaskProgress;
            profile.m_ShopProgress = rootDto.m_Profile.m_ShopProgress;
        }

        //-----------------------------------
        // 2. 账号货币回填
        //-----------------------------------
        if (rootDto.m_Currency != null)
        {
            profile.m_Credits = rootDto.m_Currency.m_Credits;
            profile.m_RareCredits = rootDto.m_Currency.m_RareCredits;
        }

        //-----------------------------------
        // 4. 全局统计回填 List<SaveStatEntry> → Dictionary<string,int>
        //-----------------------------------
        if (profile.m_GlobalStats == null)
        {
            profile.m_GlobalStats = new Dictionary<string, int>();
        }
        else
        {
            profile.m_GlobalStats.Clear();
        }

        if (rootDto.m_Stats != null && rootDto.m_Stats.m_Stats != null)
        {
            for (int i = 0; i < rootDto.m_Stats.m_Stats.Count; i++)
            {
                SaveStatsDTO.SaveStatEntry entry = rootDto.m_Stats.m_Stats[i];
                if (!string.IsNullOrEmpty(entry.m_Key))
                {
                    if (!profile.m_GlobalStats.ContainsKey(entry.m_Key))
                    {
                        profile.m_GlobalStats.Add(entry.m_Key, entry.m_Value);
                    }
                    else
                    {
                        profile.m_GlobalStats[entry.m_Key] = entry.m_Value;
                    }
                }
            }
        }

        //-----------------------------------
        // 5. EFT Raid 状态回填
        //-----------------------------------
        if (rootDto.m_Raid != null)
        {
            profile.m_OnGoingRaid = rootDto.m_Raid.m_OnGoingRaid;
            profile.m_LastRaidMap = rootDto.m_Raid.m_LastRaidMap;

            if (rootDto.m_Raid.m_LastRaidTimeTicks > 0)
            {
                profile.m_LastRaidTime = new DateTime(rootDto.m_Raid.m_LastRaidTimeTicks);
            }
            else
            {
                profile.m_LastRaidTime = DateTime.MinValue;
            }

            profile.m_LastRaidExtracted = rootDto.m_Raid.m_LastRaidExtracted;
        }

        //-----------------------------------
        // 6. 容器回填（按对应字段）
        //-----------------------------------
        profile.m_Backpack = BuildInventoryFromDTO(rootDto.m_Backpack, "Backpack", rootDto.m_SubInventories);
        profile.m_Backpack.SetSearched(true);
        profile.m_SecureBackpack = BuildInventoryFromDTO(rootDto.m_SecureBackpack, "SecureBackpack", rootDto.m_SubInventories);
        profile.m_SecureBackpack.SetSearched(true);
        profile.m_Storage = BuildInventoryFromDTO(rootDto.m_Storage, "Storage", rootDto.m_SubInventories);
        profile.m_Storage.SetSearched(true);
        profile.m_Mech = BuildInventoryFromDTO(rootDto.m_Mech, "Mech", rootDto.m_SubInventories);
        profile.m_Mech.SetSearched(true);
        profile.m_Train = BuildInventoryFromDTO(rootDto.m_Train, "Train", rootDto.m_SubInventories);
        profile.m_Train.SetSearched(true);
        profile.m_Turrets = BuildInventoryFromDTO(rootDto.m_Turrets, "Turrets", rootDto.m_SubInventories);
        profile.m_Turrets.SetSearched(true);

        profile.m_Mailbox = BuildInventoryFromDTO(rootDto.m_Mailbox, "Mailbox", rootDto.m_SubInventories);
        profile.m_Mailbox.SetSearched(true);

        //-----------------------------------
        // 7. Quickbar 绑定回填
        //-----------------------------------
        QuickbarRuntime.Instance.Reset();

        if (rootDto.m_Quickbar != null && rootDto.m_Quickbar.m_Bindings != null)
        {
            int count = Mathf.Min(rootDto.m_Quickbar.m_Bindings.Length, QuickbarRuntime.SlotCount);
            for (int i = 0; i < count; i++)
            {
                SaveQuickbarDTO.SaveQuickbarBindingDTO e = rootDto.m_Quickbar.m_Bindings[i];
                if (e == null)
                {
                    QuickbarRuntime.Instance.SetBindingForLoad(i, null, null);
                    continue;
                }

                QuickbarRuntime.Instance.SetBindingForLoad(i, e.m_ItemInstanceGuid, e.m_PreferredStaticGuid);
            }
        }
    }

    //-----------------------------------
    // MapInventory：运行时 Inventory → SaveInventoryDTO
    //-----------------------------------
    private SaveInventoryDTO MapInventory(InventoryDataInstance inv, string role, List<SaveInventoryDTO> subInventories)
    {
        if (inv == null)
        {
            return null;
        }

        SaveInventoryDTO dto = new SaveInventoryDTO();
        dto.m_InstanceGuid = inv.GetInstanceGuid();
        dto.m_StaticInventoryGuid = inv.GetStaticData().AssetGuid;
        dto.m_Role = role;
        dto.m_ExtraSlotCount = inv.GetExtraSlotCount();
        dto.m_ExtraWeightLimit = inv.GetExtraWeightLimit();
        dto.m_IsSearched = inv.IsSearched();
        int slotCount = inv.GetSlotCount();
        dto.m_Slots = new SaveLootDTO[slotCount];

        for (int i = 0; i < slotCount; i++)
        {
            LootDataInstance item = inv.GetItemAt(i);
            dto.m_Slots[i] = MapLoot(item, subInventories);
        }

        return dto;
    }
    //-----------------------------------
    // LootDataInstance → SaveLootDTO（递归包含插槽）
    //-----------------------------------
    private SaveLootDTO MapLoot(LootDataInstance item, List<SaveInventoryDTO> subInventories)
    {
        if (item == null)
        {
            return null;
        }

        SaveLootDTO dto = new SaveLootDTO();
        dto.m_InstanceGuid = item.GetInstanceGuid();
        dto.m_StaticLootGuid = item.GetStaticData().AssetGuid;
        dto.m_Count = item.GetCount();
        dto.m_Durability = item.GetDurability();
        dto.m_IsSearched = item.IsSearched();
        // === 新增：如果这个 Loot 有内嵌 Inventory，就递归保存 ===
        if (item.HasInnerInventory())
        {
            InventoryDataInstance innerInv = item.GetInnerInventory();
            if (innerInv != null)
            {
                // 这里 role 纯属调试用，你可以用 "Inner" 或 "Inner_" + 静态名
                SaveInventoryDTO subInventory = MapInventory(innerInv, "Inner_" + item.GetStaticData().GetDisplayName(), subInventories);
                dto.m_InnerInventoryGuid = subInventory.m_InstanceGuid;
                subInventories.Add(subInventory);
            }
            else
            {
                dto.m_InnerInventoryGuid = "";
            }
        }
        else
        {
            dto.m_InnerInventoryGuid = "";
        }
        return dto;
    }
    //-----------------------------------
    // BuildInventoryFromDTO：SaveInventoryDTO → 运行时 InventoryDataInstance
    //-----------------------------------
    private InventoryDataInstance BuildInventoryFromDTO(SaveInventoryDTO dto, string expectedRole, List<SaveInventoryDTO> subInventories)
    {
        if (dto == null)
        {
            return null;
        }

        InventoryDataInstance inv = new InventoryDataInstance(dto.m_InstanceGuid);

        DataAssetInventory staticInv =
            GlobalStaticDataManager.Instance.m_GlobalInventoryDatabase.GetByGuid(dto.m_StaticInventoryGuid);
        if (staticInv == null)
        {
            Debug.LogWarning("[GlobalProfileManager] 找不到 InventoryDataStatic: "
                             + dto.m_StaticInventoryGuid + "，角色 " + dto.m_Role + " 将使用空容器。");
            return inv;
        }
        inv.SetStaticData(staticInv);
        inv.SetExtraSlotCount(dto.m_ExtraSlotCount);
        inv.SetExtraWeightLimit(dto.m_ExtraWeightLimit);
        inv.SetSearched(dto.m_IsSearched);

        // 复原槽位 + 插槽树
        if (dto.m_Slots != null)
        {
            int slotCount = dto.m_Slots.Length;
            for (int i = 0; i < slotCount; i++)
            {
                SaveLootDTO lootDto = dto.m_Slots[i];
                if (lootDto == null)
                {
                    inv.RawSet(i, null);
                }
                else
                {
                    LootDataInstance item = BuildLootFromDTO(lootDto, subInventories);
                    inv.RawSet(i, item);
                }
            }
        }

        return inv;
    }

    //-----------------------------------
    // SaveLootDTO → LootDataInstance（递归恢复插槽）
    //-----------------------------------
    private LootDataInstance BuildLootFromDTO(SaveLootDTO dto, List<SaveInventoryDTO> subInventories)
    {
        if (dto == null || String.IsNullOrEmpty(dto.m_StaticLootGuid))
        {
            return null;
        }

        DataAssetLoot staticLoot =
            GlobalStaticDataManager.Instance.m_GlobalLootDatabase.GetByGuid(dto.m_StaticLootGuid);
        if (staticLoot == null)
        {
            Debug.LogWarning("[GlobalProfileManager] 找不到 LootDataStatic: "
                             + dto.m_StaticLootGuid + "，对应物品将被跳过。");
            return null;
        }

        // 注意：这里假定 LootDataInstance 构造函数里已经调用了 InitializeSocketsFromStatic()
        LootDataInstance item =
            new LootDataInstance(staticLoot, dto.m_Count, dto.m_Durability, true);

        item.SetSearched(dto.m_IsSearched);
        item.SetSearched(true);
        // 还原 InstanceGuid（老档可能没有，做个兜底）
        if (!string.IsNullOrEmpty(dto.m_InstanceGuid))
        {
            item.SetInstanceGuidForLoad(dto.m_InstanceGuid);
        }
        else
        {
            item.EnsureGuid();
        }
        // 处理内嵌容器（兼容旧版本）
        bool staticHasInner = staticLoot.HasInnerInventory();

        if(staticHasInner)
        {
            for (int i = 0; i < subInventories.Count; ++i)
            {
                if (subInventories[i].m_InstanceGuid == dto.m_InnerInventoryGuid)
                {
                    InventoryDataInstance innerInv = BuildInventoryFromDTO(subInventories[i], subInventories[i].m_Role, subInventories);
                    item.SetInnerInventoryForLoad(innerInv);
                    break;
                }
            }
        }
        return item;
    }

    public void RebuildRuntimeFromUpgrades(PlayerProfileRuntime profile)
    {
        if (profile == null) return;

        // 1) 清空运行时派生缓存
        profile.ClearStatMods();

        // 2) 重置那些“会被升级改动”的基础值（很关键）
        ResetUpgradeableBases(profile);

        // 3) 遍历所有系统的已点亮节点，执行所有 effect（不再 MarkApplied）
        SystemUpgradeProgressState prog = profile.m_SystemUpgradeProgressState;
        if (prog == null || prog.m_Entries == null) return;

        for (int i = 0; i < prog.m_Entries.Count; i++)
        {
            SystemUpgradeProgressEntry e = prog.m_Entries[i];
            if (e == null || e.m_Progress == null) continue;

            UpgradableSystemType systemType = e.m_SystemType;
            UpgradableSystemModule module = GlobalGameManager.Instance.m_GlobalGameUpgradeManager.GetModuleByType(systemType);
            DataAssetUpgradeTree tree = module.GetTree();
            if (tree == null) continue;

            List<string> applied = e.m_Progress.m_AppliedNodeGuids;
            if (applied == null) continue;

            for (int n = 0; n < applied.Count; n++)
            {
                string nodeGuid = applied[n];
                UpgradeNodeDataAsset node = tree.GetNodeByGuid(nodeGuid);
                if (node == null) continue;

                ApplyNodeEffectsOnly(systemType, nodeGuid, node);
            }
        }
    }
    private void ApplyNodeEffectsOnly(UpgradableSystemType systemType, string nodeGuid, UpgradeNodeDataAsset node)
    {
        if (node == null) return;

        List<UpgradeEffectBase> effects = node.m_Effects;
        if (effects == null) return;

        try
        {
            //UpgradeEffectContext.CurrentNodeGuid = nodeGuid;
            //UpgradeEffectContext.CurrentSystemType = systemType;

            for (int i = 0; i < effects.Count; i++)
            {
                UpgradeEffectBase e = effects[i];
                if (e != null) e.ApplyEffect();
            }
        }
        finally
        {
            //UpgradeEffectContext.CurrentNodeGuid = null;
            //UpgradeEffectContext.CurrentSystemType = UpgradableSystemType.None;
        }
    }
    private void ResetUpgradeableBases(PlayerProfileRuntime profile)
    {
        // 背包类：把 extra slots 回到 0 或模板默认
        if (profile.m_Backpack != null) profile.m_Backpack.SetExtraSlotCount(0);
        if (profile.m_SecureBackpack != null) profile.m_SecureBackpack.SetExtraSlotCount(0);
        if (profile.m_Storage != null) profile.m_Storage.SetExtraSlotCount(0);
        if (profile.m_Turrets != null) profile.m_Turrets.SetExtraSlotCount(0);

        // 系统等级：如果你打算“等级也由升级重算”，那这里先归零/默认值
        // 如果等级是存档字段(例如 ProfileTrain 内)，那你要决定：是重算覆盖，还是保留存档值。
    }
}
