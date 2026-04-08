using System;
using System.Collections.Generic;

[Serializable]
public class SaveProfileDTO
{
    // 玩家档案基本属性
    public string m_ProfileName;
    public int m_ExperiencePoints;
    public DateTime m_LastPlayed;
    public int m_TotalPlayTimeSeconds;
    //账号货币
    public int m_Credits;        // 游戏基础货币
    public int m_RareCredits;    // 稀有货币 / 高级货币
    //世界进度
    public int m_StoryChapter;
    //账号的全局设置状态
    public bool m_TutorialCompleted;
    public bool m_FirstTimeSetupCompleted;
    public SystemUpgradeProgressState m_SystemUpgradeProgressState;
    public TaskProgressState m_TaskProgress;
    public ShopProgressState m_ShopProgress;
}

[Serializable]
public class SaveCurrencyDTO
{
    // 游戏基础货币
    public int m_Credits;

    // 稀有货币 / 高级货币
    public int m_RareCredits;
}

[Serializable]
public class SaveStatsDTO
{
    [Serializable]
    public class SaveStatEntry
    {
        public string m_Key;
        public int m_Value;
    }

    // 用 List 承载统计条目，方便 JsonUtility 序列化
    public List<SaveStatEntry> m_Stats = new List<SaveStatEntry>();
}

[Serializable]
public class SaveRaidDTO
{
    // 当前是否在进行中的 Raid（用于断线重连）
    public bool m_OnGoingRaid;

    // 上一次（或当前）Raid 所在地图 ID
    public string m_LastRaidMap;

    // 上一次 Raid 结束时间（UTC ticks）
    public long m_LastRaidTimeTicks;

    // 上一次 Raid 是否成功撤离
    public bool m_LastRaidExtracted;
}