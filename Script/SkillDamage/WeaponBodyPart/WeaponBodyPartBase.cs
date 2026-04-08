using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// WeaponBodyPartBase
// - 武器“身体部位”基类（安装在机体上的武器壳层）
// - 负责：与 WeaponCommon 协作开火、反馈播放、后坐力、弹药/重装、技能反馈联动
// - 仅管控外层流程与通用状态，不包含具体发射实现（由派生类承担）
//-----------------------------------
public abstract class WeaponBodyPartBase : MonoBehaviour
{
    public enum WeaponState
    {
        Idle,
        Reloading,
    }

    //-----------------------------------
    // 序列化字段 · 组件/数据
    //-----------------------------------
    [Header("Sub Weapons (Optional)")]
    [SerializeField] protected List<WeaponSub> m_SubWeapons = new List<WeaponSub>();
    [Header("武器栏位索引")]
    [SerializeField] protected GameConstants.BodyPartIndex m_BodyPartIndex = GameConstants.BodyPartIndex.None;

    [Header("动画/表现")]
    [SerializeField] protected Animator m_Animator;

    [Header("武器通用驱动")]
    [SerializeField] protected WeaponCommon m_WeaponCommon;

    [Header("武器状态")]
    [SerializeField] protected WeaponState m_WeaponState = WeaponState.Idle;

    [Header("Feedbacks")]
    [SerializeField] protected FeedbackPlayer m_TriggerDownFeedback;
    [SerializeField] protected FeedbackPlayer m_FireFeedback;
    [SerializeField] protected FeedbackPlayer m_TriggerUpFeedback;
    [SerializeField] protected FeedbackPlayer m_ReloadFeedback;

    [Header("Data（派发事件复用数据）")]
    protected FireEventData m_WeaponEventData = new FireEventData();

    private WeaponBodyPartSelector m_WeaponSelector;

    [Header("通用索引化反馈列表（技能联动）")]
    public FeedbackDictionary m_FeedbackDictionary = new FeedbackDictionary();

    [Header("Camera / Recoil")]
    public TransformSync m_PitchNode;
    [SerializeField] protected WeaponRecoilCalculator m_RecoilCalculator;

    [Header("Crosshair")]
    public CrosshairItem.CrosshairStyle m_CrosshairStyle = CrosshairItem.CrosshairStyle.Cross;
    public CrosshairItem.ReloadStyle m_ReloadStyle = CrosshairItem.ReloadStyle.NoReload;
    protected RadarDetector m_Radar;

    //-----------------------------------
    // Getter / 只读访问
    //-----------------------------------
    public WeaponCommon GetWeaponCommon() { return m_WeaponCommon; }
    public WeaponRecoilCalculator GetRecoil() { return m_RecoilCalculator; }
    public GameConstants.BodyPartIndex GetSlotIndex() { return m_BodyPartIndex; }
    public WeaponBodyPartSelector GetWeaponSelector() { return m_WeaponSelector; }

    protected Vector3 m_PreviousPosition;
    protected Vector3 m_CurrentVelocity;
    protected UnitCore m_UnitCore;

    //-----------------------------------
    // Unity 生命周期
    //-----------------------------------
    protected virtual void Awake()
    {
        m_FeedbackDictionary.RebuildGenericFeedbackMapDictionary();
    }

    protected virtual void Update()
    {
        Vector3 deltaPosition = transform.position - m_PreviousPosition;
        float dt = Mathf.Max(Time.deltaTime, 0.000001f);
        m_CurrentVelocity = deltaPosition / dt;
        m_PreviousPosition = transform.position;
    }

    public Vector3 GetVelocity() { return m_CurrentVelocity; }
    public UnitCore GetUnitCore() { return m_UnitCore; }

    //-----------------------------------
    // 绑定/注册 · UnitCore/事件
    //-----------------------------------
    public virtual void SetUnitCore(UnitCore unit)
    {
        m_UnitCore = unit;

        if (m_RecoilCalculator != null)
        {
            m_RecoilCalculator.m_UnitCore = m_UnitCore;
            m_RecoilCalculator.m_RecoilAmount = m_WeaponCommon.m_WeaponData.m_RecoilAmount;
            m_RecoilCalculator.m_RecoilSpeed = m_WeaponCommon.m_WeaponData.m_RecoilSpeed;
            m_RecoilCalculator.m_ReturnSpeed = m_WeaponCommon.m_WeaponData.m_ReturnSpeed;
            m_RecoilCalculator.m_MaxRecoilOffset = m_WeaponCommon.m_WeaponData.m_MaxRecoilOffset;
        }
    }

    public void SetBodyPartIndex(GameConstants.BodyPartIndex index) { m_BodyPartIndex = index; }
    public void SetWeaponSelector(WeaponBodyPartSelector selector) { m_WeaponSelector = selector; }

    //-----------------------------------
    // 输入/触发 · 开火流程入口
    //-----------------------------------
    public virtual void OnControllerInput(int bDown)
    {
        if (m_WeaponCommon.m_WeaponData.m_FireDelay > 0)
        {
            GameMain.Instance.StartDelayedTimeCall_P1(
                m_WeaponCommon.m_WeaponData.m_FireDelay,
                m_WeaponCommon.TriggerDown,
                bDown
            );
        }
        else
        {
            m_WeaponCommon.TriggerDown(bDown);
        }
    }

    public virtual void OnTriggerDown()
    {
        if (m_TriggerUpFeedback != null && m_TriggerUpFeedback.IsPlaying())
        {
            m_TriggerUpFeedback.Stop();
        }
        if (m_TriggerDownFeedback != null)
        {
            m_TriggerDownFeedback.PlayFeedback(new FeedbackParam() { m_bIsPlayerControl = true });
        }
    }

    public virtual void OnFire(FireParam param)
    {
        if (m_FireFeedback != null)
        {
            m_FireFeedback.PlayFeedback(new FeedbackParam() { m_bIsPlayerControl = true });
        }

        if (m_RecoilCalculator != null)
        {
            m_RecoilCalculator.TriggerRecoil();
        }

        GetUnitCore().GetEventSystem().Dispatch(CustomEventData.EventType.FireEvent, m_WeaponEventData);
    }

    public virtual void OnTriggerUp()
    {
        if (m_TriggerDownFeedback != null && m_TriggerDownFeedback.IsPlaying())
        {
            m_TriggerDownFeedback.Stop();
        }
        if (m_TriggerUpFeedback != null)
        {
            m_TriggerUpFeedback.PlayFeedback(new FeedbackParam() { m_bIsPlayerControl = true });
        }
    }

    //-----------------------------------
    // “子炮口回调”保留：现在由 WeaponCommon 直接调用，不再经过 WeaponSub
    //-----------------------------------
    public virtual bool WeaponCanFire() { return m_WeaponState == WeaponState.Idle; }
    public virtual void OnSubStartFire(FireParam param) { }
    public virtual ProjectileBase OnSubFire(FireParam param) { return null; }
    public virtual void OnSubEndFire(FireParam param) { }

    public virtual void OnEnterVehicle(bool bEnter) { }

    public virtual void OnWeaponSelect()
    {
        if (m_WeaponCommon != null)
        {
            m_WeaponCommon.OnWeaponSelect();
        }
    }

    public Vector3 GetWeaponMuzzleDirection(Transform muzzle)
    {
        Vector3 targetPoint = LevelCameraManager.Instance.GetCameraCenterPt(out bool bValide);
        Vector3 toTargetDir = (targetPoint - muzzle.position).normalized;

        Vector3 weaponForward = muzzle.forward;
        float angle = Vector3.Angle(weaponForward, toTargetDir);

        if (angle > m_WeaponCommon.m_WeaponData.MuzzleScreenAngleThreshold)
        {
            toTargetDir = weaponForward;
        }
        return toTargetDir;
    }

    public void ResetState()
    {
        m_WeaponState = WeaponState.Idle;
        if (m_WeaponCommon != null)
        {
            m_WeaponCommon.ResetState();
        }
    }

    public void SetRadar(RadarDetector Radar)
    {
        m_Radar = Radar;
    }

    //-----------------------------------
    // Muzzle Helper
    // - 去掉 WeaponSub 后，统一用 Slot 对应的 MuzzleTransform
    //-----------------------------------
    public Transform GetMuzzleTransform()
    {
        if (m_UnitCore == null)
            return transform;

        UnitAttachment attachment = m_UnitCore.GetAttachment();
        if (attachment == null || attachment.m_WeaponSlots == null)
            return transform;

        for (int i = 0; i < attachment.m_WeaponSlots.Count; i++)
        {
            if (attachment.m_WeaponSlots[i].m_Slot == m_BodyPartIndex)
            {
                if (attachment.m_WeaponSlots[i].m_MuzzleTransform != null)
                    return attachment.m_WeaponSlots[i].m_MuzzleTransform;
                break;
            }
        }

        return transform;
    }

    //-----------------------------------
    // SubWeapon Helper
    //-----------------------------------
    public int GetSubWeaponCount()
    {
        if (m_SubWeapons == null)
            return 0;
        return m_SubWeapons.Count;
    }

    private WeaponSub GetSubWeaponSafe(int subIndex)
    {
        if (m_SubWeapons == null || m_SubWeapons.Count <= 0)
            return null;

        if (subIndex < 0)
            return null;

        int idx = subIndex % m_SubWeapons.Count;
        if (idx < 0)
            idx += m_SubWeapons.Count;

        return m_SubWeapons[idx];
    }

    public Transform GetMuzzleTransform(FireParam param)
    {
        WeaponSub sub = null;
        if (param != null)
            sub = GetSubWeaponSafe(param.m_SubIndex);

        if (sub != null)
            return sub.GetMuzzle();

        // fallback：你原来的 slot muzzle
        return GetMuzzleTransform();
    }

    private bool IsControlledByPlayerSafe()
    {
        if (m_UnitCore == null)
            return false;

        BasicSystem bs = m_UnitCore.GetBasicSystem();
        if (bs == null)
            return false;

        return bs.IsControlledByPlayer();
    }

    public void PlaySubStartFeedback(FireParam param)
    {
        WeaponSub sub = null;
        if (param != null)
            sub = GetSubWeaponSafe(param.m_SubIndex);

        if (sub == null)
            return;

        bool controlledByPlayer = IsControlledByPlayerSafe();
        sub.PlayPreFire(controlledByPlayer);
    }

    public void PlaySubFireFeedback(FireParam param)
    {
        WeaponSub sub = null;
        if (param != null)
            sub = GetSubWeaponSafe(param.m_SubIndex);

        if (sub == null)
            return;

        bool controlledByPlayer = IsControlledByPlayerSafe();
        sub.PlayFire(controlledByPlayer);
    }

    public void PlaySubEndFeedback(FireParam param)
    {
        WeaponSub sub = null;
        if (param != null)
            sub = GetSubWeaponSafe(param.m_SubIndex);

        if (sub == null)
            return;

        bool controlledByPlayer = IsControlledByPlayerSafe();
        sub.PlayPostFire(controlledByPlayer);
    }
}
