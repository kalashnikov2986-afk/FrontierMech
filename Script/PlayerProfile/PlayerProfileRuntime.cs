using System;
using System.Collections.Generic;
using UnityEngine;
// -----------------------------
// PlayerProfileRuntime
// -----------------------------
public partial class PlayerProfileRuntime
{
    //玩家身份信息
    public string m_ProfileName;
    public int m_ExperiencePoints;
    public DateTime m_LastPlayed = DateTime.Now;
    public int m_TotalPlayTimeSeconds;
    //账号货币
    public int m_Credits;        // 游戏基础货币
    public int m_RareCredits;    // 稀有货币 / 高级货币(待定)

    //世界进度
    public int m_StoryChapter;
    //账号的全局设置状态
    public bool m_TutorialCompleted;
    public bool m_FirstTimeSetupCompleted;
    public SystemUpgradeProgressState m_SystemUpgradeProgressState = new SystemUpgradeProgressState();
    public TaskProgressState m_TaskProgress = new TaskProgressState();
    public ShopProgressState m_ShopProgress = new ShopProgressState();
    //public List<MailboxMail> m_Mails = new List<MailboxMail>();   // 玩家奖励邮箱
    //public int m_NextMailId; // 用于生成唯一邮件ID的计数器
    //背包子系统
    public ProfileTrain m_ProfileTrain;
    public ProfileMech m_ProfileMech;
    public ProfileTurret m_ProfileTurret;
    //全局统计
    public Dictionary<string, int> m_GlobalStats = new Dictionary<string, int>();
    //EFT
    public bool m_OnGoingRaid;
    public string m_LastRaidMap;
    public DateTime m_LastRaidTime;
    public bool m_LastRaidExtracted;
    // 装备/背包列表
    public InventoryDataInstance m_Backpack; // 玩家背包数据实例
    public InventoryDataInstance m_SecureBackpack; // 玩家背包数据实例
    public InventoryDataInstance m_Storage; // 玩家仓库数据实例
    public InventoryDataInstance m_Mech;
    public InventoryDataInstance m_Train;   //固定的列车对象（为了给列车道具的槽位安装部件，所以需要一个列车背包）
    public InventoryDataInstance m_Turrets;
    // 新邮箱：特殊背包
    public InventoryDataInstance m_Mailbox;

    private Dictionary<int, List<UpgradeEffectUnitStat.StatModRecord>> m_StatMod = new Dictionary<int, List<UpgradeEffectUnitStat.StatModRecord>>();
    private Dictionary<int, UpgradeEffectUnitUnlock.UnitUnlockRecord> m_UnitUnlockRecords = new Dictionary<int, UpgradeEffectUnitUnlock.UnitUnlockRecord>();
    

    public PlayerProfileRuntime(string profileName)
    {
        m_ProfileName = profileName;
    }
    public void AddExperiencePoints(int amount)
    {
        m_ExperiencePoints += amount;
    }
    public int GetExperiencePoints()
    {
        return m_ExperiencePoints;
    }
    public void InitializeDefaultContainers()
    {
        m_Backpack = new InventoryDataInstance();
        m_Backpack.SetStaticData(GlobalProfileManager.Instance.m_BackpackDataTemplate);
        m_SecureBackpack = new InventoryDataInstance();
        m_SecureBackpack.SetStaticData(GlobalProfileManager.Instance.m_SecureBackpackDataTemplate);
        m_Storage = new InventoryDataInstance();
        m_Storage.SetStaticData(GlobalProfileManager.Instance.m_StorageDataTemplate);
        m_Mech = new InventoryDataInstance();
        m_Mech.SetStaticData(GlobalProfileManager.Instance.m_MechDataTemplate);
        m_Train = new InventoryDataInstance();
        m_Train.SetStaticData(GlobalProfileManager.Instance.m_TrainDataTemplate);
        m_Turrets = new InventoryDataInstance();
        m_Turrets.SetStaticData(GlobalProfileManager.Instance.m_TurretDataTemplate);
        
        m_Mailbox = new InventoryDataInstance();
        m_Mailbox.SetStaticData(GlobalProfileManager.Instance.m_MailboxDataTemplate);
    }
    public void ClearStatMods()
    {
        if (m_StatMod != null) m_StatMod.Clear();
        if (m_UnitUnlockRecords != null) m_UnitUnlockRecords.Clear();
    }

    public void AddStatMod(UpgradeEffectUnitStat.StatModRecord r)
    {
        if (m_StatMod == null) m_StatMod = new Dictionary<int, List<UpgradeEffectUnitStat.StatModRecord>>(256);
        //int key = MakeStatKey(r.m_Category, r.m_UnitType, r.m_Stat);
        int key = (int)r.m_Category;
        List<UpgradeEffectUnitStat.StatModRecord> list;
        if (!m_StatMod.TryGetValue(key, out list))
        {
            list = new List<UpgradeEffectUnitStat.StatModRecord>(8);
            m_StatMod.Add(key, list);
        }
        list.Add(r);
    }

    public List<UpgradeEffectUnitStat.StatModRecord> GetStatMods(UpgradeEffectBase.UpgradeUnitCategory cat, UpgradeEffectBase.UpgradeStatType stat)
    {
        if (m_StatMod == null) return null;
        //int key = MakeStatKey(cat, unitType, stat);
        int key = (int)cat;
        List<UpgradeEffectUnitStat.StatModRecord> list;
        if (m_StatMod.TryGetValue(key, out list)) return list;
        return null;
    }

    public void AddUnitUnlockRecord(UpgradeEffectUnitUnlock.UnitUnlockRecord r)
    {
        if (m_UnitUnlockRecords == null) m_UnitUnlockRecords = new Dictionary<int, UpgradeEffectUnitUnlock.UnitUnlockRecord>(64);
        int key = (int)r.m_UnitType;
        m_UnitUnlockRecords[key] = r;
    }
    public UpgradeEffectUnitUnlock.UnitUnlockRecord GetUnitUnlock(GameConstants.PlayerUnitType cat, UpgradeEffectUnitUnlock.UnitUnlockRecord stat)
    {
        if (m_UnitUnlockRecords == null) return null;
        int key = (int)cat;
        UpgradeEffectUnitUnlock.UnitUnlockRecord ret;
        if (m_UnitUnlockRecords.TryGetValue(key, out ret)) return ret;
        return null;
    }
    public List<UpgradeEffectUnitUnlock.UnitUnlockRecord> GetUnitUnlocks()
    {
        List<UpgradeEffectUnitUnlock.UnitUnlockRecord> ret = new List<UpgradeEffectUnitUnlock.UnitUnlockRecord>();
        foreach (KeyValuePair<int, UpgradeEffectUnitUnlock.UnitUnlockRecord> kv in m_UnitUnlockRecords)
        {
            ret.Add(kv.Value);
        }
        return ret;
    }
}
// -----------------------------
// Train
// -----------------------------
[Serializable]
public class ProfileTrain
{
    // 仓储相关
    public int m_StorageLevel;           // 总仓库容量等级
    public int m_BackpackLevel;          // 出击背包模板等级
    public int m_SecureBackpackLevel;    // 安全仓/保险箱等级
    public int m_LoadWeightLevel;       // 负重上限等级
    public int m_StorageCapacityLevel;       // 负重上限等级

    // 车体与防护
    public int m_ArmorLevel;             // 装甲强度等级
    public int m_HullHpRegenLevel;       // 回复等级

    // 功能车厢 & 电力
    public int m_TurretSlotUnlockLevel;  // 可用炮塔槽位总等级（用来控制最多几门炮）
}
// -----------------------------
// Mech
// -----------------------------
[Serializable]
public class ProfileMech
{
    // 机体与生存
    public int m_FrameLevel;             // 机体等阶
    public int m_ArmorLevel;             // 装甲等级
    public int m_ShieldLevel;            // 护盾等级（若有）

    // 能源与机动
    public int m_ChargeLevel;        // 能量核心等级
    public int m_MobilityLevel;          // 机动性等级
    public int m_ChargeRegenerageLevel;   // 过热与冷却等级
}
// -----------------------------
// Turret
// -----------------------------
[Serializable]
public class ProfileTurret
{
    // 全局炮塔科技
    public int m_AIBehaviorLevel;        // AI 智能科技
}