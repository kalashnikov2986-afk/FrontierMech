using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using static EntityBase;
//-----------------------------------
//  伤害信息
//----------------------------------
public class DamageInfo
{
    public GameConstants.DamageType m_DamageType;
    public float m_DamageValue;
    public float m_BreakRate;
    public Vector3 m_ShooterToTargetDirection;
    public Vector3 m_Point;
    public UnitCore m_DamageDealer;
    public WeaponBodyPartBase m_Weapon;
    public DamageTarget m_DamageTarget;
    public GameConstants.BulletDamageType m_BulletDamageType;
}
//-----------------------------------
//  伤害目标
//----------------------------------
public class DamageTarget : MonoBehaviour
{
    public GameConstants.DamageTargetType m_TargetType = GameConstants.DamageTargetType.BodyPart;
    public GameConstants.DamageTargetVolume m_TargetVolumeType = GameConstants.DamageTargetVolume.Volume;
    public float m_DamageToOwnerRate = 0.5f;
    public float m_DamageToOwnerBreakRate = 1.0f;
    public float m_DamageTargetHPMax = 30.0f;
    public float m_CurDamageTargetHP = 30.0f;
    //可以被导弹锁定
    public bool m_bLockable = true;
    //低效率的回调方式，建议只在编辑器中使用
    public UnityEvent m_OnDamageEvents;
    public UnityEvent m_OnDestroyEvents;
    public UnityEvent m_OnDestroyImmdiateEvents;
    //回调
    public event Action<UnitCore> m_OnDamageCB;
    public event Action<UnitCore> m_OnDestroyCB;
    public event Action<UnitCore> m_OnDestroyImmdiateCB;

    //是否已被摧毁
    private bool m_bDestroyed = false;
    //反馈
    //反馈CD
    private float m_FeedbackCooldown = 0.1f;
    [SerializeField]
    private float m_CurFeedbackCooldown = 0;
    [SerializeField]
    private FeedbackPlayer m_DamageFeedback;
    [SerializeField]
    private FeedbackPlayer m_DestroyFeedback;

    //被击毁后隐藏的对象
    [SerializeField]
    private List<GameObject> m_Disables = new List<GameObject>();
    //碰撞体
    [SerializeField]
    private Collider m_Collider;
    private List<DamageTargetLink> m_Links = new List<DamageTargetLink>();
    //接受的伤害类型
    public GameConstants.BulletDamageType m_GetDamageType = GameConstants.BulletDamageType.All;
    //高光组件
    public HighlightPlus.HighlightEffect m_HighlightDestroyOnClose;
    private UnitCore m_UnitCore;

    protected virtual void Update()
    {
        //base.Update();
        m_CurFeedbackCooldown -= Time.deltaTime;
    }

    public virtual void SetUnitCore(UnitCore unit)
    {
        m_UnitCore = unit;
        //base.SetUnitCore(unit);
        //更改层级
        if(unit)
        {
            gameObject.layer = GameConstants.GetDamageTargetLayerBySide(unit.GetBasicSystem().GetSide());
        }
    }
    public UnitCore GetUnitCore()
    {
        return m_UnitCore;
    }

    //主要接口
    public void TakeDamage(float damageValue, DamageInfo damageInfo)
    {
        if(m_bDestroyed) 
            return;
        if ((m_GetDamageType & damageInfo.m_BulletDamageType) == 0)
            return;
        float defend = 1.0f;
        if (m_UnitCore)
        {
            defend = Mathf.Abs(Mathf.Clamp01(1.0f - m_UnitCore.GetBasicSystem().GetDefense()));
        }
        if (damageInfo.m_DamageType == GameConstants.DamageType.Normal
            && m_TargetType == GameConstants.DamageTargetType.CriticalBodyPart)
            damageInfo.m_DamageType = GameConstants.DamageType.Critical;

        //计算对本体伤害
        damageInfo.m_DamageValue = damageValue * m_DamageToOwnerRate * defend;
        damageInfo.m_BreakRate = m_DamageToOwnerBreakRate;
        //被击体受伤
        m_CurDamageTargetHP -= damageInfo.m_DamageValue;
        //被击回调
        m_OnDamageEvents?.Invoke();
        m_OnDamageCB?.Invoke(damageInfo.m_DamageDealer);
        
        //如果是独立被击目标，则判断隐藏   
        if (m_TargetType == GameConstants.DamageTargetType.Object)
        {
            if (m_CurDamageTargetHP <= 0)
            {
                //立即回调
                m_OnDestroyImmdiateEvents?.Invoke();
                m_OnDestroyImmdiateCB?.Invoke(damageInfo.m_DamageDealer);
                //关闭高亮
                if (m_HighlightDestroyOnClose)
                {
                    m_HighlightDestroyOnClose.SetHighlighted(false);
                }
                //播放反馈
                if (m_DamageFeedback != null && m_DamageFeedback.IsPlaying())
                {
                    m_DamageFeedback.Stop();
                }
                if (m_DestroyFeedback)
                {
                    FeedbackParam param = new FeedbackParam();
                    param.m_Point = damageInfo.m_Point;
                    param.m_ShooterToTargetDirection = damageInfo.m_ShooterToTargetDirection;

                    if (damageInfo.m_DamageDealer && damageInfo.m_DamageDealer.GetBasicSystem().IsControlledByPlayer())
                        param.m_bIsHitByPlayer = true;
                    param.m_Intensity = damageValue;
                    
                    if (GetUnitCore() && GetUnitCore().GetBasicSystem().IsControlledByPlayer())
                    {
                        param.m_bIsPlayerControl = true;
                    }
                    m_DestroyFeedback.PlayFeedback(param, () => 
                    {
                        //延迟回调
                        m_OnDestroyEvents?.Invoke();
                        m_OnDestroyCB?.Invoke(damageInfo.m_DamageDealer);
                    });
                }
                else
                {
                    //回调
                    m_OnDestroyEvents?.Invoke();
                    m_OnDestroyCB?.Invoke(damageInfo.m_DamageDealer);
                }
                m_bDestroyed = true;
            }
        }
        
        //给本体伤害
        if (m_TargetType == GameConstants.DamageTargetType.BodyPart || m_TargetType == GameConstants.DamageTargetType.CriticalBodyPart)
        {
            Debug.Assert(GetUnitCore());
            GetUnitCore().GetCombatSystem().TakeDamage(damageInfo);
        }

        //被击反馈
        if (!m_bDestroyed)
        {
            if (m_CurFeedbackCooldown < 0 && damageInfo.m_DamageValue > 5.0f)
            {
                m_CurFeedbackCooldown = m_FeedbackCooldown;
                if (m_DamageFeedback && !GetUnitCore().GetBasicSystem().IsDead())
                {
                    FeedbackParam param = new FeedbackParam();
                    param.m_Point = damageInfo.m_Point;
                    param.m_ShooterToTargetDirection = damageInfo.m_ShooterToTargetDirection;
                    param.m_Intensity = 1.0f;
                    param.m_ValueInt = (int)-damageInfo.m_DamageValue;
                    param.m_DamageType = damageInfo.m_DamageType;
                    if (GetUnitCore() && GetUnitCore().GetBasicSystem().IsControlledByPlayer())
                        param.m_bIsPlayerControl = true;

                    if (damageInfo.m_DamageDealer && damageInfo.m_DamageDealer.GetBasicSystem().IsControlledByPlayer())
                        param.m_bIsHitByPlayer = true;
                    m_DamageFeedback.PlayFeedback(param);
                }
            }
        }
    }
    public Collider GetCollider()
    {
        if (m_Collider == null)
            m_Collider = GetComponent<Collider>();
        return m_Collider;
    }
    public void SetDestroy(bool b)
    {
        m_bDestroyed = b;
    }
    public bool IsDestroyed()
    {
        return m_bDestroyed;
    }

    public void OnInitialize()
    {
        ResetDamageTarget(true);
    }
    public void OnUninitialize()
    {
        ResetDamageTarget(false);
    }

    public void ResetDamageTarget(bool b)
    {
        m_bDestroyed = !b;
        m_CurDamageTargetHP = m_DamageTargetHPMax;
        // 启用碰撞体
        if (m_Collider)
            m_Collider.enabled = b;
        if (m_Links != null)
        {
            for (int i = 0; i < m_Links.Count; i++)
            {
                m_Links[i].enabled = b;
            }

            // 重新启用可被禁用的对象（如护盾模型等）
            for (int i = 0; i < m_Disables.Count; ++i)
            {
                if (m_Disables[i])
                    m_Disables[i].SetActive(b);
            }

            // 高亮恢复（如果你在销毁时关闭了高亮）
            if (m_HighlightDestroyOnClose)
            {
                m_HighlightDestroyOnClose.SetHighlighted(b);
            }

            // 停止当前播放的反馈（如果有）
            if (m_DamageFeedback && m_DamageFeedback.IsPlaying())
            {
                m_DamageFeedback.Stop();
            }

            if (m_DestroyFeedback && m_DestroyFeedback.IsPlaying())
            {
                m_DestroyFeedback.Stop();
            }

            // 重置冷却时间
            m_CurFeedbackCooldown = 0f;
        }
    }
}