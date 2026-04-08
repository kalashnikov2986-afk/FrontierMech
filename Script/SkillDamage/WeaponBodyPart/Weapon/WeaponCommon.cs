using System;
using UnityEngine;

//-----------------------------------
// WeaponCommon
// - 取消弹夹：直接从 Unit 的背包中扣弹
// - 负责：开火模式调度（Single/Burst/Continuous/Charge/BulletCam 等）
// - 已简化：去掉 WeaponSub 概念（默认一个武器只有一个炮口/发射点）
//-----------------------------------
public class FireParam
{
    public int m_SubIndex;
    public float m_Dist;
    //public WeaponSub m_WeaponSub;
    public float m_ChargePower = 1.0f;
}

public class WeaponCommon : MonoBehaviour
{
    //-----------------------------------
    // 枚举 · 设置/模式
    //-----------------------------------
    public enum BarrelFiringMode
    {
        SemiAutomatic,
        Automatic,
        Continuous,
    }

    public enum WeaponFiringMode
    {
        Single,
        AllAtOnce,   // 单炮口下等同 Single（保留枚举兼容旧数据）
        Burst,
        Continuous,
        Charge,
        BulletCam,
        OneInTurn,   // 单炮口下等同 Single（保留枚举兼容旧数据）
    }

    //-----------------------------------
    // 序列化字段 · 数据/组件
    //-----------------------------------
    [Header("数据")]
    public WeaponData m_WeaponData;
    private int m_SubFireCursor = 0;
    [Header("发射模式（炮管/整体）")]
    [SerializeField] protected BarrelFiringMode m_BarrelFiringMode = BarrelFiringMode.SemiAutomatic;
    [SerializeField] protected WeaponFiringMode m_WeaponFiringMode = WeaponFiringMode.Single;

    [Header("归属武器外壳")]
    [SerializeField] protected WeaponBodyPartBase m_Weapon;

    [Header("表现/反馈")]
    [SerializeField] protected FeedbackPlayer m_AcitveFeedback;
    [SerializeField] protected FeedbackPlayer m_DeacitveFeedback;
    [SerializeField] protected FeedbackPlayer m_ChargingFeedback;

    //-----------------------------------
    // 过热
    //-----------------------------------
    [SerializeField] private float m_CurOverheat = 0.0f;
    [SerializeField] private bool m_bOverheated = false;
    private float m_OverheatNoCoolTimer = 0.0f;

    //-----------------------------------
    // 运行时字段 · 状态/计时
    //-----------------------------------
    protected float m_CurBurstTimer = 0.0f;
    protected int m_CurBurstCount = 0;
    protected bool m_Bursting = false;
    protected bool m_bEnableFire = true;

    private bool m_bTriggerDown = false;
    private bool m_bLastTriggerDown = false;

    private bool m_IsCharging = false;
    public float m_ChargeTime = 0f;
    public float m_MaxChargeTime = 1.7f;

    // Continuous：按秒扣弹的累积器（避免 dt * rate 取整为 0）
    private float m_ContinuousAmmoAcc = 0f;

    //-----------------------------------
    // 委托 · 事件/回调
    //-----------------------------------
    public delegate void OnBurstFinish();
    private OnBurstFinish m_BrustCallbackFunc;

    //-----------------------------------
    // Getter / 外部只读访问
    //-----------------------------------
    public BarrelFiringMode GetBarrelFiringMode() { return m_BarrelFiringMode; }
    public WeaponBodyPartBase GetWeapon() { return m_Weapon; }
    public bool IsEnableFire() { return m_bEnableFire; }

    //-----------------------------------
    // 取消弹夹：这里返回“背包总弹量”（用于 UI/判定）
    //-----------------------------------
    public int GetAmmo()
    {
        if (m_Weapon == null)
            return 0;

        UnitCore uc = m_Weapon.GetUnitCore();
        if (uc == null)
            return 0;

        LootBindSystem lbs = uc.GetLootBindSystem();
        if (lbs == null)
            return 0;

        GameConstants.BodyPartIndex slot = m_Weapon.GetSlotIndex();
        return lbs.GetWeaponAmmoTotal(slot);
    }

    private bool ConsumeAmmo(int amount)
    {
        if (amount <= 0)
            return true;

        if (m_Weapon == null)
            return false;

        UnitCore uc = m_Weapon.GetUnitCore();
        if (uc == null)
            return false;

        LootBindSystem lbs = uc.GetLootBindSystem();
        if (lbs == null)
            return false;

        GameConstants.BodyPartIndex slot = m_Weapon.GetSlotIndex();
        int consumed = lbs.ConsumeWeaponAmmo(slot, amount);
        return consumed >= amount;
    }

    private int GetAmmoNeedPerFire()
    {
        if (m_WeaponData == null || m_WeaponData.m_CommonWeaponData == null)
            return 0;

        return m_WeaponData.m_CommonWeaponData.m_AmmoConsumePerFire;
    }

    //-----------------------------------
    // Unity 生命周期
    //-----------------------------------
    protected void Update()
    {
        float dt = Time.deltaTime;
        m_CurBurstTimer += dt;
        TickOverheat(dt);

        //-----------------------------------
        // 充能维持
        //-----------------------------------
        if (m_bTriggerDown)
        {
            if (m_WeaponFiringMode == WeaponFiringMode.Charge && m_IsCharging)
            {
                m_ChargeTime += dt;
                m_ChargeTime = Mathf.Min(m_ChargeTime, m_MaxChargeTime);
            }

            //-----------------------------------
            // 扳机按下时的开火节流（根据炮管模式）
            //-----------------------------------
            if (GetBarrelFiringMode() == BarrelFiringMode.Continuous
                || (GetBarrelFiringMode() == BarrelFiringMode.SemiAutomatic && m_bLastTriggerDown == false)
                || GetBarrelFiringMode() == BarrelFiringMode.Automatic)
            {
                float minInterval = 0.0f;
                float interval = GetFiringInterval(out minInterval);

                if (m_CurBurstTimer >= interval)
                {
                    Fire();
                }
            }

            m_bLastTriggerDown = true;
        }
        else
        {
            m_bLastTriggerDown = false;
        }

        //-----------------------------------
        // Burst 连发推进
        //-----------------------------------
        if (m_Bursting)
        {
            if (m_WeaponData == null)
            {
                m_Bursting = false;
                return;
            }

            if (m_CurBurstCount < m_WeaponData.m_BurstCount)
            {
                float minInterval = 0.0f;
                float interval = GetFiringInterval(out minInterval);

                if (m_CurBurstTimer >= interval)
                {
                    int ammoNeed = GetAmmoNeedPerFire();
                    if (!CanFire(false, true) || !ConsumeAmmo(ammoNeed))
                    {
                        // 弹药不足：直接结束 burst
                        m_Bursting = false;
                        if (m_BrustCallbackFunc != null)
                            m_BrustCallbackFunc();
                        return;
                    }

                    m_CurBurstCount++;
                    m_CurBurstTimer = 0;

                    if (m_Weapon != null && m_Weapon.WeaponCanFire())
                    {
                        FireParam param = new FireParam();
                        param.m_SubIndex = GetNextSubIndex();
                        m_Weapon.PlaySubStartFeedback(param);
                        m_Weapon.OnSubStartFire(param);
                        m_Weapon.OnFire(param);
                        m_Weapon.PlaySubFireFeedback(param);
                        m_Weapon.OnSubFire(param);
                        m_Weapon.PlaySubEndFeedback(param);
                        m_Weapon.OnSubEndFire(param);
                        AddOverheat(m_WeaponData.m_CommonWeaponData.m_OverheatPerFire);
                    }
                }
            }
            else
            {
                if (m_BrustCallbackFunc != null)
                    m_BrustCallbackFunc();

                m_Bursting = false;
            }
        }

        //-----------------------------------
        // Continuous：持续模式的“收尾”判定（条件不满足即通知 EndFire）
        //-----------------------------------
        if (m_WeaponFiringMode == WeaponFiringMode.Continuous)
        {
            if (!CanFire(true, true))
            {
                if (m_Weapon != null)
                {
                    FireParam param = new FireParam();
                    m_Weapon.OnSubEndFire(param);
                    //AddOverheat(m_WeaponData.m_CommonWeaponData.m_OverheatPerFire);
                }
            }
        }
    }

    public float GetFiringInterval(out float minInterval)
    {
        minInterval = 0.0f;

        if (m_Weapon == null)
            return 0.0f;

        UnitCore unitCore = m_Weapon.GetUnitCore();
        if (unitCore == null)
            return 0.0f;

        if (m_WeaponData == null || m_WeaponData.m_CommonWeaponData == null)
            return 0.0f;

        float interval = unitCore.GetBasicSystem().GetWeaponFireInterval(m_WeaponData.m_CommonWeaponData);

        return Mathf.Max(0.0f, interval);
    }

    //-----------------------------------
    // 输入/触发 · 扳机/使能
    //-----------------------------------
    public void TriggerDown(int bTriggerDown)
    {
        if (!m_bEnableFire)
            return;

        if (bTriggerDown == 0)
        {
            if (m_WeaponFiringMode == WeaponFiringMode.Charge && m_IsCharging)
            {
                ReleaseChargeShot();
            }

            m_bTriggerDown = false;
            m_bLastTriggerDown = false;

            OnTriggerUp();
        }
        else if (bTriggerDown == 1)
        {
            m_bTriggerDown = true;
            m_bLastTriggerDown = false;

            if (bTriggerDown == 1)
            {
                if (m_Weapon != null)
                {
                    m_Weapon.OnTriggerDown();
                }
            }

            if (m_WeaponFiringMode == WeaponFiringMode.Charge)
            {
                StartCharge();
            }

            if (m_WeaponFiringMode == WeaponFiringMode.Continuous)
            {
                if (CanFire(true, true) && m_Weapon != null)
                {
                    FireParam param = new FireParam();
                    m_Weapon.OnSubStartFire(param);
                }
            }
        }
    }

    public void EnableFire(bool v)
    {
        m_bEnableFire = v;
        if (!v)
            OnTriggerUp();
    }

    public void ManuallyFire()
    {
        Fire();
    }

    public void ResetState()
    {
        m_SubFireCursor = 0;
        m_bTriggerDown = false;
        m_bLastTriggerDown = false;
        m_IsCharging = false;
        m_ChargeTime = 0f;
        m_ContinuousAmmoAcc = 0f;
        m_Bursting = false;
        m_CurBurstCount = 0;
        m_CurBurstTimer = 0.0f;
        ResetOverheat();
    }

    //-----------------------------------
    // 开火总线 · 根据 WeaponFiringMode 分派（单炮口版）
    //-----------------------------------
    protected bool Fire()
    {
        if (m_Weapon == null)
            return false;

        if (m_WeaponData == null || m_WeaponData.m_CommonWeaponData == null)
            return false;

        //-----------------------------------
        // 1) Continuous（持续）：每次调用推进一次（原逻辑使用 Time.deltaTime 累积扣弹）
        //-----------------------------------
        if (m_WeaponFiringMode == WeaponFiringMode.Continuous)
        {
            int ammoRate = GetAmmoNeedPerFire(); // Continuous 下当“每秒消耗”
            if (ammoRate > 0)
            {
                m_ContinuousAmmoAcc += Time.deltaTime * (float)ammoRate;
            }

            int consumeThisFrame = 0;
            if (m_ContinuousAmmoAcc >= 1.0f)
            {
                consumeThisFrame = Mathf.FloorToInt(m_ContinuousAmmoAcc);
                m_ContinuousAmmoAcc -= (float)consumeThisFrame;
            }

            if (!CanFire(true, true))
                return false;

            if (consumeThisFrame > 0)
            {
                if (!ConsumeAmmo(consumeThisFrame))
                    return false;
            }

            if (m_Weapon.WeaponCanFire())
            {
                FireParam param = new FireParam();
                m_Weapon.OnFire(param);
                m_Weapon.OnSubFire(param);
                AddOverheat(m_WeaponData.m_CommonWeaponData.m_OverheatPerFire);
                return true;
            }

            return false;
        }

        //-----------------------------------
        // 2) Burst：首发只在“未 bursting”时触发，后续由 Update() 推进
        //-----------------------------------
        if (m_WeaponFiringMode == WeaponFiringMode.Burst)
        {
            if (m_Bursting)
                return false;

            if (!CanFire(false, true))
            {
                if (m_BrustCallbackFunc != null)
                    m_BrustCallbackFunc();
                return false;
            }

            int ammoNeed = GetAmmoNeedPerFire();
            if (!ConsumeAmmo(ammoNeed))
            {
                if (m_BrustCallbackFunc != null)
                    m_BrustCallbackFunc();
                return false;
            }

            m_CurBurstCount = 1;
            m_CurBurstTimer = 0;
            m_Bursting = true;

            if (m_Weapon.WeaponCanFire())
            {
                FireParam param = new FireParam();
                param.m_SubIndex = GetNextSubIndex();
                m_Weapon.PlaySubStartFeedback(param);
                m_Weapon.OnSubStartFire(param);
                m_Weapon.OnFire(param);
                m_Weapon.PlaySubFireFeedback(param);
                m_Weapon.OnSubFire(param);
                m_Weapon.PlaySubEndFeedback(param);
                m_Weapon.OnSubEndFire(param);
                AddOverheat(m_WeaponData.m_CommonWeaponData.m_OverheatPerFire);
                return true;
            }

            return false;
        }

        //-----------------------------------
        // 3) Charge：发射在 ReleaseChargeShot() 内，这里不处理
        //-----------------------------------
        if (m_WeaponFiringMode == WeaponFiringMode.Charge)
        {
            return false;
        }

        //-----------------------------------
        // 4) BulletCam / Single / AllAtOnce / OneInTurn（单炮口下同一套发射）
        //-----------------------------------
        if (!CanFire(false, true))
            return false;

        if (!m_Weapon.WeaponCanFire())
            return false;

        int ammoNeedPerFire = GetAmmoNeedPerFire();
        if (!ConsumeAmmo(ammoNeedPerFire))
            return false;

        m_CurBurstTimer = 0;

        FireParam fireParam = new FireParam();
        fireParam.m_SubIndex = GetNextSubIndex();
        if (m_WeaponFiringMode == WeaponFiringMode.BulletCam)
        {
            m_Weapon.PlaySubStartFeedback(fireParam);
            m_Weapon.OnSubStartFire(fireParam);
            m_Weapon.OnFire(fireParam);
            m_Weapon.PlaySubFireFeedback(fireParam);
            ProjectileBase bullet = m_Weapon.OnSubFire(fireParam);
            m_Weapon.PlaySubEndFeedback(fireParam);
            m_Weapon.OnSubEndFire(fireParam);

            if (bullet != null)
            {
                ActivateBulletCam(bullet.gameObject);
            }

            AddOverheat(m_WeaponData.m_CommonWeaponData.m_OverheatPerFire);
            return true;
        }

        // Single / AllAtOnce / OneInTurn：统一单炮口发射一次
        m_Weapon.PlaySubStartFeedback(fireParam);
        m_Weapon.OnSubStartFire(fireParam);
        m_Weapon.OnFire(fireParam);
        m_Weapon.PlaySubFireFeedback(fireParam);
        m_Weapon.OnSubFire(fireParam);
        m_Weapon.PlaySubEndFeedback(fireParam);
        m_Weapon.OnSubEndFire(fireParam);
        AddOverheat(m_WeaponData.m_CommonWeaponData.m_OverheatPerFire);
        return true;
    }

    //-----------------------------------
    // Charge 模式 · 充能起止与发射
    //-----------------------------------
    private void StartCharge()
    {
        m_IsCharging = true;
        m_ChargeTime = 0f;

        bool controlledByPlayer = false;
        if (m_Weapon != null && m_Weapon.GetUnitCore() != null)
        {
            controlledByPlayer = m_Weapon.GetUnitCore().GetBasicSystem().IsControlledByPlayer();
        }

        if (m_ChargingFeedback != null)
        {
            m_ChargingFeedback.PlayFeedback(new FeedbackParam() { m_bIsPlayerControl = controlledByPlayer });
        }
    }

    private void ReleaseChargeShot()
    {
        m_IsCharging = false;

        float chargePercentage = Mathf.Clamp01(m_ChargeTime / Mathf.Max(0.0001f, m_MaxChargeTime));
        // 获取发射间隔
        float minInterval = 0.0f;
        float interval = GetFiringInterval(out minInterval);
        // 判断是否已经过了发射间隔
        if (m_ChargingFeedback != null)
        {
            m_ChargingFeedback.Stop();
        }
        m_ChargeTime = 0;
        if (m_CurBurstTimer >= interval)
        {
            FireChargeShot(chargePercentage);
        }
      
    }

    private void FireChargeShot(float chargePower)
    {
        int ammoNeed = GetAmmoNeedPerFire();
        if (!CanFire(false, true) || !ConsumeAmmo(ammoNeed))
            return;

        if (m_Weapon == null || !m_Weapon.WeaponCanFire())
            return;

        m_CurBurstTimer = 0;

        FireParam param = new FireParam();
        param.m_SubIndex = GetNextSubIndex();
        param.m_ChargePower = chargePower;
        m_Weapon.PlaySubStartFeedback(param);
        m_Weapon.OnSubStartFire(param);
        m_Weapon.OnFire(param);
        m_Weapon.PlaySubFireFeedback(param);
        m_Weapon.OnSubFire(param);
        m_Weapon.PlaySubEndFeedback(param);
        m_Weapon.OnSubEndFire(param);
        AddOverheat(m_WeaponData.m_CommonWeaponData.m_OverheatPerFire);
    }

    //-----------------------------------
    // 弹药/相机/通知 · 工具方法
    //-----------------------------------
    public void ActivateBulletCam(GameObject bullet)
    {
        if (bullet == null) return;
        LevelCameraManager.Instance.EnableBulletCam(bullet);
    }

    //-----------------------------------
    // 选择/配置 · 交互
    //-----------------------------------
    public void OnWeaponSelect()
    {
        // 之前 WeaponSub 会复位 localRotation，现在去掉子炮口后：
        // 如需复位炮口朝向，请在 WeaponBodyPartBase 派生类内自行实现。
    }

    public void SetBurstFinishCB(OnBurstFinish cb)
    {
        m_BrustCallbackFunc = cb;
    }

    public void ActiveWeapon(bool bActive)
    {
        if (bActive)
        {
        }
        else
        {
        }
    }

    //-----------------------------------
    // 判定 · 能否开火
    //-----------------------------------
    protected bool CanFire(bool bCountinuous, bool bCheckAmmo)
    {
        if (!CanFireOverheat())
            return false;

        if (bCheckAmmo)
        {
            return GetAmmo() > 0;
        }

        return true;
    }

    //-----------------------------------
    // 私有 · 扳机抬起收尾
    //-----------------------------------
    private void OnTriggerUp()
    {
        if (m_Weapon != null)
        {
            m_Weapon.OnTriggerUp();
        }

        if (m_WeaponFiringMode == WeaponFiringMode.Continuous)
        {
            if (m_Weapon != null)
            {
                FireParam param = new FireParam();
                m_Weapon.OnSubEndFire(param);
            }
        }
    }

    //-----------------------------------
    // Overheat
    //-----------------------------------
    private bool IsOverheatEnabled()
    {
        if (m_WeaponData == null || m_WeaponData.m_CommonWeaponData == null)
            return false;

        return m_WeaponData.m_CommonWeaponData.m_OverheatMax > 0.0f;
    }

    public float GetOverheatValue()
    {
        return m_CurOverheat;
    }

    public bool IsOverheated()
    {
        return m_bOverheated;
    }

    private void TickOverheat(float dt)
    {
        if (!IsOverheatEnabled())
            return;

        if (m_OverheatNoCoolTimer > 0.0f)
        {
            m_OverheatNoCoolTimer -= dt;
            if (m_OverheatNoCoolTimer > 0.0f)
            {
                return;
            }
            m_OverheatNoCoolTimer = 0.0f;
        }

        CommonWeaponData data = m_WeaponData.m_CommonWeaponData;
        float maxHeat = Mathf.Max(GameConstants.kEps, m_Weapon.GetUnitCore().GetBasicSystem().GetHeatCapacity(data));
        float coolPerSec = Mathf.Max(0.0f, m_Weapon.GetUnitCore().GetBasicSystem().GetOverheatCoolPerSec(data));

        if (coolPerSec > 0.0f)
        {
            m_CurOverheat = Mathf.Max(0.0f, m_CurOverheat - coolPerSec * dt);
        }

        if (m_bOverheated)
        {
            float releaseRatio = Mathf.Clamp01(GameConstants.m_WeaponOverheatReleaseRatio);
            float releaseHeat = maxHeat * releaseRatio;

            if (m_CurOverheat <= releaseHeat)
            {
                m_bOverheated = false;
            }
        }
    }

    private bool CanFireOverheat()
    {
        if (!IsOverheatEnabled())
            return true;

        if (m_bOverheated)
            return false;

        float maxHeat = m_Weapon.GetUnitCore().GetBasicSystem().GetHeatCapacity(m_WeaponData.m_CommonWeaponData);
        return m_CurOverheat < maxHeat;
    }

    private void AddOverheat(float amount)
    {
        if (!IsOverheatEnabled())
            return;

        if (amount <= 0.0f)
            return;

        float noCool = Mathf.Max(0.0f, GameConstants.m_WeaponOverheatNoCoolTimeAfterFire);
        if (noCool > 0.0f)
        {
            m_OverheatNoCoolTimer = noCool;
        }

        float maxHeat = m_Weapon.GetUnitCore().GetBasicSystem().GetHeatCapacity(m_WeaponData.m_CommonWeaponData);

        m_CurOverheat += amount;

        if (m_CurOverheat >= maxHeat)
        {
            m_CurOverheat = maxHeat;
            m_bOverheated = true;
        }
    }

    private void ResetOverheat()
    {
        m_CurOverheat = 0.0f;
        m_bOverheated = false;
        m_OverheatNoCoolTimer = 0.0f;
    }

    public float GetBurstTimer()
    {
        return m_CurBurstTimer;
    }

    public bool ShouldShowFireIntervalUI()
    {
        // Continuous 通常不显示“每发间隔条”（你要显示也可以返回 true）
        if (m_WeaponFiringMode == WeaponFiringMode.Continuous)
            return false;

        return true;
    }
    private int GetNextSubIndex()
    {
        if (m_Weapon == null)
            return -1;

        int count = m_Weapon.GetSubWeaponCount();
        if (count <= 0)
            return -1;

        int idx = m_SubFireCursor % count;
        m_SubFireCursor++;
        return idx;
    }
}
