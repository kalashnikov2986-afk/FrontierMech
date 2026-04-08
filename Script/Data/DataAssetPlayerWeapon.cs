using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "DataAssetPlayerWeapon_", menuName = "ScriptableObjects/PlayerWeapon/DataAssetPlayerWeapon", order = 1)]
public class DataAssetPlayerWeapon : GuidAssetBase
{
    public GameConstants.PlayerWeaponType m_WeaponType; // 武器类型ID
    public GameObject m_ModelPrefab;                    //武器模型预制体
    public LootAmmoType m_AmmoType;
}
