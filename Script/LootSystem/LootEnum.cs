using System;
//-----------------------------------
// 一级分类：容器大类筛选
//-----------------------------------
[Flags]
public enum LootItemCategory
{
    None = 0,
    Inventory = 1 << 1,
    Weapon = 1 << 2,
    Ammo =  1 << 3,
    Grenade =  1 << 4,
    Equipment = 1 << 5,
    RepairAugment = 1 << 6,
    AccessCard = 1 << 7,
    Tool = 1 << 8,
    TaskItem = 1 << 9,
    Misc = 1 << 10,
}
//-----------------------------------
//二级分类
//-----------------------------------
public enum LootInventoryType
{
    None = 0,       // 通用容器
    Backpack = 1,
    SecureBackpack = 2,
    Storage = 3,
    MechPack = 4,
    TrainPack = 5,
    TurretPack = 6,
    LootCrate = 7,
    Corpse = 8,
}
//-----------------------------------
// 武器槽位（只对 Weapon 类有效）
//-----------------------------------
//public enum LootWeaponSlot
//{
//    None = 0,
//    Primary = 1,
//    Secondary = 2,
//}
//-----------------------------------
// 武器族（“接口/弹药系统/动画系统”最常用的强类型）
//-----------------------------------
public enum LootWeaponType
{
    None = 0,
    AutoCannon = 1,
    MissileLauncher = 2,
    MachineGun = 3,
    Canon = 4,
    Artillery = 5,
    FlameThrower = 6,
    RocketLauncher = 7,
    TurretWeapon_MG_Lv1 = 8,
    TurretWeapon_MG_Lv2 = 9,
    TurretWeapon_MG_Lv3 = 10,
    TurretWeapon_Flame_Lv1 = 11,
    TurretWeapon_Flame_Lv2 = 12,
    TurretWeapon_Flame_Lv3 = 13,
    TurretWeapon_Canon_Lv1 = 14,
    TurretWeapon_Canon_Lv2 = 15,
    TurretWeapon_Canon_Lv3 = 16,
    TurretWeapon_Missile_Lv1 = 17,
    TurretWeapon_Missile_Lv2 = 18,
    TurretWeapon_Missile_Lv3 = 19,
    TurretWeapon_Artillery_Lv1 = 20,
    TurretWeapon_Artillery_Lv2 = 21,
    TurretWeapon_Artillery_Lv3 = 22,

}
//-----------------------------------
// 弹药族（对应 WeaponFamily 或独立口径体系）
//-----------------------------------
public enum LootAmmoType
{
    None = 0,
    AutoCannonAmmo = 1,
    MissileAmmo = 2,
    MachineGunAmmo = 3,
    CanonAmmo = 4,
    ArtilleryAmmo = 5,
    FlameThrowerAmmo = 6,
    RocketAmmo = 7,
}
//-----------------------------------
// 手雷类型
//-----------------------------------
public enum LootGrenadeType
{
    None = 0,
    HighExplosive = 1,
    Incendiary = 2,
}

//-----------------------------------
// 装备类型
//-----------------------------------
public enum LootEquipmentType
{
    None = 0,
    MechAmmorAugment = 1,
    MechBaseAugment = 2,
    MechWeaponAugment = 3,
    TurretWeaponAugment = 4,
    TrainAmmorAugment = 5,
    TrainBaseAugment = 6,
    TrainSkillModule = 7,//x2

}
//-----------------------------------
// 维修目标与等级
//-----------------------------------
public enum LootRepairAugmentType
{
    None = 0,
    MechHeal = 1,
    TrainHeal = 2,
    MechAtkAugment = 3,
    MechDefAugment = 4,
    MechSpeedAugment = 5,
    MechFireAugment = 6,
    TrainDefAugment = 7,
    Revive = 8,
}

//-----------------------------------
// 通行卡等级
//-----------------------------------
public enum LootAccessCardType
{
    None = 0,
    A = 1,
    B = 2,
    C = 3,
    //.....
}
//-----------------------------------
// 
//-----------------------------------
public enum LootToolType
{
    None = 0,
}
//-----------------------------------
// 
//-----------------------------------
public enum LootMiscType
{
    None = 0,
}
//-----------------------------------
// 三级分类（留作扩展）
//-----------------------------------
public enum LootEquipmentMechBaseAugment
{
    None = 0,
    ScoutBaseAugment = 1,
    RangerBaseAugment = 2,
    GuardianBaseAugment = 3,
    SniperBaseAugment = 4,
    ChargerBaseAugment = 5,
}
public enum LootEquipmentMechWeaponAugment
{
    None = 0,
    ScoutWeaponAugment = 1,
    RangerWeaponAugment = 2,
    GuardianWeaponAugment = 3,
    SniperWeaponAugment = 4,
    ChargerWeaponAugment = 5,
}
public enum LootEquipmentTurretWeaponAugment
{
    None = 0,
    MG_WeaponAugment = 1,
    Flame_WeaponAugment = 2,
    Canon_WeaponAugment = 3,
    Missile_WeaponAugment = 4,
    Artillery_WeaponAugment = 5,
}


//-----------------------------------
// 维修目标与等级
//-----------------------------------
public enum LootUseEffectType
{
    None = 0,
    HealMech,
    HealTrain,
    Toss,
    Revive,
}

