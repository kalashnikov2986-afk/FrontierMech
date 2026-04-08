using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct TransferBundle
{
    public Currency m_Currency;
    public List<ItemAmount> m_Items; // 用物品支付：材料/中间产物/道具都行
}

[Serializable]
public struct Currency
{
    public int m_Credits;
    public int m_RareCredits;
}
[Serializable]
public struct ItemAmount
{
    public string m_ItemGuid;
    //public LootItemTypeKey m_LootItemTypeKey;
    public int m_Amount;
}
public enum CraftShopCategory
{
    General = 0,
    Medical = 1,
    Equipment = 2,
    Ammo = 3
}

[Serializable]
public class UnlockGate
{
    public int m_RequireStoryChapter;   //
    public int m_RequireSystemLevel;    //
    public List<string> m_PrerequisiteMainTasks = new List<string>();//解锁需要完成的主线任务
}

public enum ShopType
{
    Supply = 0,     // 补给商店：便宜、基础稳定供给、升级解锁范围
    BlackMarket = 1 // 黑市：更贵、置换+限购+动态刷新、升级影响随机池范围
}
public enum ShopRefreshPolicy
{
    None = 0,          // 不刷新
    OnQuestCompleted = 1, // 完成任务刷新一次（你黑市需求）
}

[Serializable]
public class MailboxMail
{
    public int m_MailId;
    public DateTime m_CreateUtc;
    public TransferBundle m_Reward;
}
public enum UpgradableSystemType
{
    None = 0,
    // SystemUpgrade
    GlobalSystemUpgrade = 201,
    // Workshops
    WorkshopGeneral = 301,
    WorkshopMedical = 302,
    WorkshopEquipment = 303,
    WorkshopWeapon = 304,
    // Shops
    ShopGeneral = 400,
    ShopMedical = 401,
    ShopEquipment = 402,
    ShopWeapon = 403,
    // BlackMarket
    BlackMarket_A = 500,
    BlackMarket_B = 501,
    BlackMarket_C = 502,
    BlackMarket_D = 503,
}