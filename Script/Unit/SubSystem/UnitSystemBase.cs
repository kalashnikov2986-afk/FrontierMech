using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// UnitSystemBase
// - 单位系统基类（非 MonoBehaviour）
// - 约定：派生类提供无参构造与 OnInitialize/OnUninitialize 的实际实现
//-----------------------------------
public abstract class UnitSystemBase
{
    //-----------------------------------
    // 引用：单位核心
    //-----------------------------------
    public UnitCore m_UnitCore;

    //-----------------------------------
    // 状态
    //-----------------------------------
    protected bool m_bEnable = true;

    //-----------------------------------
    // 外部访问
    //-----------------------------------
    public UnitCore GetUnitCore() { return m_UnitCore; }
    public bool IsEnableSubSystem() { return m_bEnable; }

    //-----------------------------------
    // 生命周期（由 UnitCore 驱动）
    //-----------------------------------
    public void UnitSystemAwake()
    {
        OnUnitSystemAwake();
    }

    public void PostUnitSystemAwake()
    {
        OnPostUnitSystemAwake();
    }

    public void Start()
    {
        OnUnitSystemStart();
    }

    public void Update()
    {
        OnUnitSystemUpdate();
    }

    public void FixedUpdate()
    {
        OnUnitSystemFixedUpdate();
    }

    public void LateUpdate()
    {
        OnUnitSystemLateUpdate();
    }

    public void Destroy()
    {
        OnUnitSystemDestroy();
    }

    public void UnitSystemOnControllerColliderHit(ControllerColliderHit hit)
    {
        OnUnitSystemControllerColliderHit(hit);
    }

    public void EnableSubSystem(bool bEnable)
    {
        if (m_bEnable != bEnable)
        {
            m_bEnable = bEnable;
            OnUnitSystemEnable(bEnable);
        }
    }

    public void Initialize()
    {
        OnInitialize();
    }

    public void Uninitialize()
    {
        OnUninitialize();
    }

    //-----------------------------------
    // 可覆写钩子（派生类按需实现）
    //-----------------------------------
    protected virtual void OnUnitSystemAwake() { }
    protected virtual void OnPostUnitSystemAwake() { }
    protected virtual void OnUnitSystemStart() { }
    protected virtual void OnUnitSystemUpdate() { }
    protected virtual void OnUnitSystemFixedUpdate() { }
    protected virtual void OnUnitSystemLateUpdate() { }
    protected virtual void OnUnitSystemDestroy() { }
    protected virtual void OnUnitSystemControllerColliderHit(ControllerColliderHit hit) { }
    protected virtual void OnUnitSystemEnable(bool bEnable) { }

    //-----------------------------------
    // 必实现：初始化/反初始化（强约束）
    //-----------------------------------
    protected abstract void OnInitialize();
    protected abstract void OnUninitialize();

    protected static bool IsGamePlayPhase()
    {
        if (LevelCombatLevelManager.Instance == null)
            return false;
        if(LevelCombatLevelManager.Instance.m_LevelCombatPhaseSwitcher.GetCurPhaseEnum() != CombatLevelPhase.Phase.GamePlayPhase)
            return false;
        return true;
    }
}
