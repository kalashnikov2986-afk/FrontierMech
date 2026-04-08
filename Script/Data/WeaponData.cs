using System;
using UnityEngine;

[CreateAssetMenu(fileName = "New Weapon Data", menuName = "ScriptableObjects/Unit/WeaponData", order = 1)]
public class WeaponData : ScriptableObject
{
    [Header("General Settings")]
    [Header("武器通用数据")]
    public CommonWeaponData m_CommonWeaponData;
    [Header("创建的子弹对象")]
    [GenericObjectDropdown(GenericPoolingManager.GenericType.Projectile)]
    public string m_BulletName;
    [Header("子弹缩放")]
    public float m_BulletScale = 1.0f;
    [Header("子弹准确度")]
    public float m_Accuracy;
    [Header("子弹速度")]
    public float m_FiringSpeed;
    [Header("子弹最终速度")]
    public float m_MaxSpeed;
    [Header("子弹加速度")]
    public float m_Accelerate;
    [Header("子弹最大生命周期")]
    public float m_MaxLifeTime;
    [Header("导弹最大转弯速度")]
    public float m_TurnSpeed;
    [Header("子弹伤害半径")]
    public float m_DamageRadius;
    [Header("持续激光伤害间隔")]
    public float m_DamageTimerInteral;
    [Header("随机角速度旋转模拟抛射桶装物")]
    public float m_RandomRotateSpeed;
    [Header("子弹技能发射者速度")]
    public bool m_bInheritVec = true;
    [Header("子弹伤害类型")]
    public GameConstants.BulletDamageType m_BulletDamageType = GameConstants.BulletDamageType.Bullet;
    [Header("子弹重力")]
    public float m_CustomGravity = -9.8f;
    [Header("子弹短连发数量")]
    public int m_BurstCount;
    [Header("发射延迟")]
    public float m_FireDelay = 0;
    [Header("枪口与屏幕准心角度超过这个插值就按枪口方向发射子弹")]
    public float MuzzleScreenAngleThreshold = 30.0f;
    //public float m_CoolDownConsume;
    //public float m_CoolDownTotal;
    //public float m_CoolDownRecover;
    [Header("Recoil")]
    public float m_RecoilAmount = 8f; // How much the lines spread per shot
    public float m_RecoilSpeed = 80f; // Speed at which the recoil spreads
    public float m_ReturnSpeed = 80f; // Speed at which the lines return to original position
    public float m_MaxRecoilOffset = 50f; // Maximum spread limit

    [Header("命中后是否时间暂停")]
    public bool m_bHitStop = false;
    [Header("图标")]
    public Sprite m_WeaponUI;
    
}
