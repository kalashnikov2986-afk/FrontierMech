using System;
using UnityEngine;

[Serializable]
public class CommonWeaponData
{
    public float m_FiringInterval;
    public float m_RangeMin;
    public float m_RangeMax;
    public float m_Damage;
    public GameConstants.CalculateWeaponType m_WeaponCalculateType = GameConstants.CalculateWeaponType.Weapon;

    [Header("Ammo")]
    public LootAmmoType m_AmmoType = LootAmmoType.None;
    
    [Header("连续/离散子弹每秒/每次消耗")]
    public int m_AmmoConsumePerFire = 1;
    [Header("Overheat（过热）")]
    public GameConstants.WeaponOverheatUIType m_OverheatUIType = GameConstants.WeaponOverheatUIType.Continuous;
    [Tooltip("<= 0 表示禁用过热系统")]
    public float m_OverheatMax = 0.0f;

    [Tooltip("每次有效开火增加的过热值（对外是“每发”概念）")]
    public float m_OverheatPerFire = 0.0f;

    [Tooltip("每秒冷却的过热值")]
    public float m_OverheatCoolPerSec = 0.0f;
}