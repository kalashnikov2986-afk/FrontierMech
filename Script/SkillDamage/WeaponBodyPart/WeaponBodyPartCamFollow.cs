using UnityEngine;

public class WeaponBodyPartCamFollow : WeaponBodyPartBase
{
    public override ProjectileBase OnSubFire(FireParam fireParam)
    {
        base.OnSubFire(fireParam);

        Transform muzzle = GetMuzzleTransform(fireParam);

        muzzle.forward =
            (LevelCameraManager.Instance.GetCameraCenterPt(out bool bValide)
             - muzzle.position).normalized;

        Vector3 direction = muzzle.forward;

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

        ProjectileInitParam param = new ProjectileInitParam();

        param.m_Dealer = GetUnitCore();
        param.m_Side = GetUnitCore().GetBasicSystem().GetSide();

        param.m_InitialDirection = direction;
        param.m_InitialSpeed = GetWeaponCommon().m_WeaponData.m_FiringSpeed;
        param.m_Accelerate = GetWeaponCommon().m_WeaponData.m_Accelerate;
        param.m_MaxSpeed = GetWeaponCommon().m_WeaponData.m_MaxSpeed;
        param.m_Gravity = GetWeaponCommon().m_WeaponData.m_CustomGravity;

        param.m_bInheritVec = GetWeaponCommon().m_WeaponData.m_bInheritVec;
        param.m_InitialVelocity = GetUnitCore().GetBasicSystem().GetVelocity();

        param.m_MaxLifeTime = GetWeaponCommon().m_WeaponData.m_MaxLifeTime;
        param.m_TurnSpeed = 0f;
        param.m_Accuracy = GetWeaponCommon().m_WeaponData.m_Accuracy;

        param.m_MaxDamageValue = GetUnitCore().GetBasicSystem().GetWeaponDamage(GetWeaponCommon().m_WeaponData.m_CommonWeaponData) * fireParam.m_ChargePower;
        param.m_DamageRadius = GetWeaponCommon().m_WeaponData.m_DamageRadius;
        param.m_MaxShootingRange = GetWeaponCommon().m_WeaponData.m_CommonWeaponData.m_RangeMax;
        param.m_DamageTimerInterval = Mathf.Infinity;
        param.m_RandomRotateSpeed = 0f;
        param.m_bHitStop = GetWeaponCommon().m_WeaponData.m_bHitStop;

        param.m_Muzzle = muzzle;
        param.m_Weapon = this;
        param.m_BulletDamageType = GetWeaponCommon().m_WeaponData.m_BulletDamageType;

        bullet.Initialize(param);
        return bullet;
    }
}
