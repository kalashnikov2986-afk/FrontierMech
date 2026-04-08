using System.Collections.Generic;
using UnityEngine;
//-----------------------------------
//  …À∫¶π§æﬂ¿‡
//----------------------------------
public static class DamageUtility
{
    public static void MeleeHit(DamageTarget damageTarget, ProjectileBase meleeBullet, Collision collision)
    {
        DamageInfo damageInfo = new DamageInfo();

        float damageValue = meleeBullet.m_Params.m_MaxDamageValue;
        float impactSpeed = meleeBullet.GetVelocity().magnitude;

        damageInfo.m_DamageType = GameConstants.DamageType.Melee;
        damageInfo.m_DamageValue = 0;
        damageInfo.m_ShooterToTargetDirection = -collision.contacts[0].normal;
        damageInfo.m_Point = collision.contacts[0].point;
        damageInfo.m_DamageDealer = meleeBullet.GetUnitCore();
        damageInfo.m_DamageTarget = damageTarget;
        damageInfo.m_Weapon = null;
        damageInfo.m_BulletDamageType = meleeBullet.m_Params.m_BulletDamageType;
        damageTarget.TakeDamage(damageValue, damageInfo);
    }

    public static void BulletHit(DamageTarget damageTarget, ProjectileBase bullet, Collision collision)
    {
        DamageInfo damageInfo = new DamageInfo();

        float damageValue = bullet.m_Params.m_MaxDamageValue;

        damageInfo.m_DamageType = GameConstants.DamageType.Normal;
        damageInfo.m_DamageValue = 0;
        damageInfo.m_ShooterToTargetDirection = -collision.contacts[0].normal;
        damageInfo.m_Point = collision.contacts[0].point;
        damageInfo.m_DamageDealer = bullet.GetUnitCore();
        damageInfo.m_DamageTarget = damageTarget;
        damageInfo.m_Weapon = bullet.m_Params.m_Weapon;
        damageInfo.m_BulletDamageType = bullet.m_Params.m_BulletDamageType;
        damageTarget.TakeDamage(damageValue, damageInfo);
    }

    public static void FirearmRayHit(DamageTarget damageTarget, ProjectileBase bullet, RaycastHit hit)
    {
        DamageInfo damageInfo = new DamageInfo();

        float damageValue = bullet.m_Params.m_MaxDamageValue;
        
        damageInfo.m_DamageType = GameConstants.DamageType.Normal;
        damageInfo.m_DamageValue = 0;
        damageInfo.m_ShooterToTargetDirection = -hit.normal;
        damageInfo.m_Point = hit.point;
        damageInfo.m_DamageDealer = bullet.GetUnitCore();
        damageInfo.m_DamageTarget = damageTarget;
        damageInfo.m_Weapon = bullet.m_Params.m_Weapon;
        damageInfo.m_BulletDamageType = bullet.m_Params.m_BulletDamageType;
        damageTarget.TakeDamage(damageValue, damageInfo);
    }

    public static void RangedHit(DamageTarget damageTarget, ProjectileBase bullet, UnitCore dealer, Vector3 position, Vector3 forceDirection, float damage)
    {
        DamageInfo damageInfo = new DamageInfo();

        float damageValue = damage;

        damageInfo.m_DamageType = GameConstants.DamageType.Normal;
        damageInfo.m_DamageValue = 0;
        damageInfo.m_ShooterToTargetDirection = forceDirection;
        damageInfo.m_Point = position;
        damageInfo.m_DamageDealer = dealer;
        damageInfo.m_DamageTarget = damageTarget;
        damageInfo.m_Weapon = null;
        damageInfo.m_BulletDamageType = bullet.m_Params.m_BulletDamageType;
        damageTarget.TakeDamage(damageValue, damageInfo);
    }

    public static void SimpleHit(ProjectileBase bullet, UnitCore target, UnitCore dealer, float damage)
    {
        if (target == null || !target.GetBasicSystem().CanBeDamage())
        {
            return;
        }
        DamageTarget dt = target.GetCombatSystem().GetDefaultDamageTarget();
        if (dt)
        {
            DamageInfo damageInfo = new DamageInfo();

            float damageValue = damage;

            damageInfo.m_DamageType = GameConstants.DamageType.Normal;
            damageInfo.m_DamageValue = 0;
            damageInfo.m_ShooterToTargetDirection = Vector3.up;
            damageInfo.m_Point = target.GetPosition();
            damageInfo.m_DamageDealer = dealer;
            damageInfo.m_DamageTarget = dt;
            damageInfo.m_Weapon = bullet.m_Params.m_Weapon;
            damageInfo.m_BulletDamageType = bullet.m_Params.m_BulletDamageType;
            dt.TakeDamage(damageValue, damageInfo);
        }
    }

    public static void OnItemThrowHit(DamageTarget damageTarget, ProjectileBase bullet, float damage, UnitCore dealer, Vector3 firePt, Vector3 fireDir)
    {
        DamageInfo damageInfo = new DamageInfo();

        float damageValue = damage;

        damageInfo.m_DamageType = GameConstants.DamageType.Normal;
        damageInfo.m_DamageValue = 0;
        damageInfo.m_ShooterToTargetDirection = fireDir;
        damageInfo.m_Point = firePt;
        damageInfo.m_DamageDealer = dealer;
        damageInfo.m_DamageTarget = damageTarget;
        damageInfo.m_Weapon = null;
        damageInfo.m_BulletDamageType = bullet.m_Params.m_BulletDamageType;
        damageTarget.TakeDamage(damageValue, damageInfo);
    }
}
