using System;
using UnityEngine;
//==================================================
// 负责角色动画机（Animator）的初始化、参数设置与事件响应
// 仅做“胶水层”：接收 Unit 事件 -> 驱动 Animator 参数或状态
//==================================================
public class AnimatorSystemBase : UnitSystemBase
{
    //==================================================
    // Fields
    //==================================================
    protected Animator m_Animator;
    protected float m_LastHitPlay = float.NegativeInfinity;

    protected override void OnInitialize()
    {
        SyncSpeed();
        // 设置脚步动画事件的引用
        if (m_UnitCore.GetAttachment().m_FootStepAnimEvent)
        {
            m_UnitCore.GetAttachment().m_FootStepAnimEvent.m_UnitCore = m_UnitCore;
        }
    }
    protected override void OnUninitialize()
    {
        // 目前无资源需要在此释放（保持与原逻辑一致）
    }
    protected override void OnUnitSystemAwake()
    {
        base.OnUnitSystemAwake();
        // 2) Animator 获取与处理器挂载
        if(GetUnitCore().GetAttachment().m_AnimatorSwitcher)
            m_Animator = GetUnitCore().GetAttachment().m_AnimatorSwitcher.GetAnimator();
        if (m_Animator)
        {
            UnitAnimatorHandler handler = m_Animator.gameObject.GetComponent<UnitAnimatorHandler>();
            if (handler == null)
            {
                m_Animator.gameObject.AddComponent<UnitAnimatorHandler>().Init(this);
            }
            else
            {
                handler.Add(this);
            }
        }
        //事件
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.DeadEvent, OnDead);
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.DownedEvent, OnDowned);
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.ReviveEvent, OnRevive);
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.BreakEvent, OnBreak);
        //m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.DamageEvent, OnDamage);
        m_UnitCore.GetEventSystem().Subscribe(CustomEventData.EventType.SpeedChangeEvent, OnSpeedChange);
    }
    protected override void OnUnitSystemDestroy()
    {
        base.OnUnitSystemDestroy();
        //事件
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.DeadEvent, OnDead);
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.DownedEvent, OnDowned);
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.ReviveEvent, OnRevive);
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.BreakEvent, OnBreak);
        //m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.DamageEvent, OnDamage);
        m_UnitCore.GetEventSystem().Unsubscribe(CustomEventData.EventType.SpeedChangeEvent, OnSpeedChange);
    }
    //==================================================
    // Event Handlers (Unit -> Animator)
    //==================================================
    public void OnDead(CustomEventData eventData)
    {
        DeadEventData evt = (DeadEventData)eventData;
        if(evt.m_Phase == DeadEventData.Phase.PreDead)
            PlayAnimTrigger(AnimatorNameID.ParamName.Dead);
    }
    public void OnDowned(CustomEventData eventData)
    {
        DownedEventData evt = (DownedEventData)eventData;
        PlayAnimTrigger(AnimatorNameID.ParamName.Downed);
    }
    public void OnRevive(CustomEventData eventData)
    {
        ReviveEventData evt = (ReviveEventData)eventData;
        PlayAnimTrigger(AnimatorNameID.ParamName.Revive);
    }
    public void OnBreak(CustomEventData eventData)
    {
        BreakEventData evt = (BreakEventData)eventData;
        PlayAnimTrigger(evt.m_bBreak ? AnimatorNameID.ParamName.BreakIn : AnimatorNameID.ParamName.BreakOut);
    }
    /*
    public void OnDamage(CustomEventData eventData)
    {
        DamageEventData evt = (DamageEventData)eventData;
        if(evt.m_bHit)
        {
            PlayHit();
        }
    }    
    */
    private void OnSpeedChange(CustomEventData eventData)
    {
        SpeedChangeData evt = (SpeedChangeData)eventData;
        SyncSpeed();
    }

    //==================================================
    // Animator Param Helpers (Instance)
    //==================================================
    public void PlayAnimBool(AnimatorNameID.ParamName code, bool value)
    {
        m_Animator?.SetBool(AnimatorNameID.ParamNameIDs[(int)code], value);
    }
    public void PlayAnimFloat(AnimatorNameID.ParamName code, float value)
    {
        //Debug.Log($"PlayAnimFloat {code.ToString()}");
        m_Animator?.SetFloat(AnimatorNameID.ParamNameIDs[(int)code], value);
    }
    public float GetAnimFloat(AnimatorNameID.ParamName code)
    {
        // 保持原始逻辑（不做空检查/早退）
        return m_Animator.GetFloat(AnimatorNameID.ParamNameIDs[(int)code]);
    }
    public void PlayAnimTrigger(AnimatorNameID.ParamName code)
    {
        m_Animator?.SetTrigger(AnimatorNameID.ParamNameIDs[(int)code]);
    }
    public void PlayAnimInt(AnimatorNameID.ParamName code, int value)
    {
        m_Animator?.SetInteger(AnimatorNameID.ParamNameIDs[(int)code], value);
    }
    public void PlayAnimState(AnimatorNameID.StateName code, int layer)
    {
        m_Animator?.Play(AnimatorNameID.StateNamesIDs[(int)code], layer);
    }
    public bool IsAnimState(AnimatorNameID.StateName code, int layer)
    {
        return m_Animator ? m_Animator.GetCurrentAnimatorStateInfo(layer).shortNameHash == AnimatorNameID.StateNamesIDs[(int)code] : false;
    }
    //==================================================
    // Animator Param Helpers (Static)
    //==================================================
    public static void PlayAnimBool(Animator anim, AnimatorNameID.ParamName code, bool value)
    {
        anim.SetBool(AnimatorNameID.ParamNameIDs[(int)code], value);
    }
    public static void PlayAnimFloat(Animator anim, AnimatorNameID.ParamName code, float value)
    {
        anim.SetFloat(AnimatorNameID.ParamNameIDs[(int)code], value);
    }
    public static float GetAnimFloat(Animator anim, AnimatorNameID.ParamName code)
    {
        return anim.GetFloat(AnimatorNameID.ParamNameIDs[(int)code]);
    }
    public static void PlayAnimTrigger(Animator anim, AnimatorNameID.ParamName code)
    {
        anim.SetTrigger(AnimatorNameID.ParamNameIDs[(int)code]);
    }
    public static void PlayAnimInt(Animator anim, AnimatorNameID.ParamName code, int value)
    {
        anim.SetInteger(AnimatorNameID.ParamNameIDs[(int)code], value);
    }
    public static void PlayAnimState(Animator anim, AnimatorNameID.StateName code, int layer)
    {
        anim.Play(AnimatorNameID.StateNamesIDs[(int)code], layer);
    }
    public static bool IsAnimState(Animator anim, AnimatorNameID.StateName code, int layer)
    {
        return anim.GetCurrentAnimatorStateInfo(layer).shortNameHash == AnimatorNameID.StateNamesIDs[(int)code];
    }
    //==================================================
    // High-level Actions
    //==================================================
    public void PlayHit()
    {
        if (m_LastHitPlay + GameConstants.m_PlayHitInterval < Time.time)
        {
            m_LastHitPlay = Time.time;
            PlayAnimInt(AnimatorNameID.ParamName.HitValue, 1);
            PlayAnimTrigger(AnimatorNameID.ParamName.Hit);
        }
    }
    //==================================================
    // Misc
    //==================================================
    public virtual void OnAnimatorMove() { }
    public Animator GetAnimator()
    {
        return m_Animator;
    }

    private void SyncSpeed()
    {
        // 初始化基础移动速度到 Animator（若 Animator 存在）
        if (m_Animator)
        {
            float baseSpeed = GetUnitCore().GetBasicSystem().GetMoveSpeed() * GetUnitCore().GetUnitData().m_LocalAnimSpeedRate;
            PlayAnimFloat(AnimatorNameID.ParamName.BaseSpeed, baseSpeed);
        }
    }

    public virtual void OnAnimatorIK(int layerIndex) { }
}
//==================================================
// Concrete Systems (保持原样，便于扩展)
//==================================================
public class AIAnimatorSystem : AnimatorSystemBase { }
public class PlayerAnimatorSystem : AnimatorSystemBase { }
