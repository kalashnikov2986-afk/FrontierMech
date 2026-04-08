using UnityEngine;

public class WeaponBodyPartProjectile : WeaponBodyPartBase
{
    public override ProjectileBase OnSubFire(FireParam param)
    {
        base.OnSubFire(param);

        Transform muzzle = GetMuzzleTransform(param);

        Vector3 direction = GetWeaponMuzzleDirection(muzzle);

        float recoilFactor = 1.0f;
        if (m_RecoilCalculator != null)
        {
            recoilFactor = m_RecoilCalculator.GetInvertCurrentRecoilRate();
            recoilFactor = Mathf.Clamp01(recoilFactor);
        }

        float accuracy = Mathf.Clamp01(GetWeaponCommon().m_WeaponData.m_Accuracy);
        float maxDeviation = 0.1f;
        float deviation = (1.0f - accuracy) * (1.0f - Mathf.Sqrt(recoilFactor)) * maxDeviation;

        Vector3 randomOffset = new Vector3(
            Random.Range(-deviation, deviation),
            Random.Range(-deviation, deviation),
            Random.Range(-deviation, deviation));

        direction += randomOffset;
        direction.Normalize();

        Vector3 spawnPos = muzzle.position;
        Quaternion spawnRot = Quaternion.LookRotation(direction);

        GenericObjectHandle handle = GenericPoolingManager.Instance.GetItem(
            GenericPoolingManager.GenericType.Projectile,
            GetWeaponCommon().m_WeaponData.m_BulletName);

        if (handle == null)
            return null;

        handle.transform.position = spawnPos;
        handle.transform.rotation = spawnRot;
        handle.transform.localScale = Vector3.one * GetWeaponCommon().m_WeaponData.m_BulletScale;
        handle.SetActive(true);

        ProjectileBase bullet = handle.GetComponent<ProjectileBase>();
        if (bullet == null)
            return null;

        ProjectileInitParam p = new ProjectileInitParam();

        p.m_Dealer = GetUnitCore();
        p.m_Side = GetUnitCore().GetBasicSystem().GetSide();

        p.m_InitialDirection = direction;
        p.m_InitialSpeed = GetWeaponCommon().m_WeaponData.m_FiringSpeed;
        p.m_Accelerate = GetWeaponCommon().m_WeaponData.m_Accelerate;
        p.m_MaxSpeed = GetWeaponCommon().m_WeaponData.m_MaxSpeed;
        p.m_Gravity = GetWeaponCommon().m_WeaponData.m_CustomGravity;

        p.m_bInheritVec = GetWeaponCommon().m_WeaponData.m_bInheritVec;
        p.m_InitialVelocity = GetUnitCore().GetBasicSystem().GetVelocity();

        p.m_MaxLifeTime = GetWeaponCommon().m_WeaponData.m_MaxLifeTime;
        p.m_TurnSpeed = 0f;
        p.m_Accuracy = GetWeaponCommon().m_WeaponData.m_Accuracy;

        p.m_MaxDamageValue = m_UnitCore.GetBasicSystem().GetWeaponDamage(GetWeaponCommon().m_WeaponData.m_CommonWeaponData) * param.m_ChargePower;
        p.m_DamageRadius = GetWeaponCommon().m_WeaponData.m_DamageRadius;
        p.m_MaxShootingRange = GetWeaponCommon().m_WeaponData.m_CommonWeaponData.m_RangeMax;
        p.m_DamageTimerInterval = Mathf.Infinity;
        p.m_RandomRotateSpeed = 0f;
        p.m_bHitStop = GetWeaponCommon().m_WeaponData.m_bHitStop;

        p.m_Muzzle = muzzle;
        p.m_Weapon = this;
        p.m_BulletDamageType = GetWeaponCommon().m_WeaponData.m_BulletDamageType;

        bullet.Initialize(p);
        return bullet;
    }
}
