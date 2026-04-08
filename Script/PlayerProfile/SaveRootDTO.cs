using System;
using System.Collections.Generic;

[Serializable]
public class SaveRootDTO
{

    // 存档版本号
    public int m_Version;

    // 玩家档案数据（基础信息）
    public SaveProfileDTO m_Profile;

    // 账号货币
    public SaveCurrencyDTO m_Currency;

    // 全局统计
    public SaveStatsDTO m_Stats;

    // EFT Raid 状态
    public SaveRaidDTO m_Raid;
    
    // 装备/背包列表
    public SaveInventoryDTO m_Backpack;
    public SaveInventoryDTO m_SecureBackpack;
    public SaveInventoryDTO m_Storage;
    public SaveInventoryDTO m_Mech;
    public SaveInventoryDTO m_Train;
    public SaveInventoryDTO m_Turrets;
    public SaveInventoryDTO m_Mailbox;

    public List<SaveInventoryDTO> m_SubInventories = new List<SaveInventoryDTO>();
    public SaveQuickbarDTO m_Quickbar;
}
