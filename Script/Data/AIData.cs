using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------------------
//  AI 数据静态类
//  定义 AI 单位的行为属性和配置
//-----------------------------------------------
[CreateAssetMenu(fileName = "New AI Data", menuName = "ScriptableObjects/AI/AIData", order = 1)]
public class AIData : ScriptableObject
{
    [Flags]
    public enum CombatRole
    {
        None = 0,
        Engager = 1,
        Defender = 1 << 1,
    }
    [Header("承担角色")]
    public CombatRole m_CombatRole;
    [Header("是否找掩体")]
    public bool m_bAllowSpot = true;
    [Header("是否找格子")]
    public bool m_bAllowGrid = true;
    [Header("AI 的视野范围,发现敌人")]
    public float m_VisionRange = 100.0f; // AI 的视野范围
    [Header("AI 的视野角度")]
    public float m_UnitViewAngle = 120.0f; // AI 的视野角度
    [Header("生成的预制体")]
    public GameObject m_UnitToSpawn; // 用于生成的单位预制体

    [Header("AI使用技能基础间隔")]
    public float m_SkillIntervalMin = 1.5f;//AI使用技能最小间隔
    public float m_SkillIntervalMax = 2.5f;//AI使用技能最小间隔
    [Header("AI战斗偏好距离,格子和掩体的选择,使用自身BUFF技能距离")]
    public float m_CombatPreferedDist = 100.0f; // AI 偏好的战斗距离决定格子和掩体的选择，何时使用隐形技能。
    [Header("Engage")]
    [Header("Engage发起接近敌人的距离")]
    public float m_EngageCloseToTargetDistMax = 50.0f; //主动攻击保持目标的最大距离
    [Header("Engage停止接近敌人的距离")]
    public float m_EngageCloseToTargetDistIdeal = 35.0f; //主动攻击保持目标的目标距离
    [Header("Engage环绕目标的时间")]
    public float m_EngageReposTimeMin = 1.0f;//主动进攻模式下围绕目标旋转走位最小时间
    public float m_EngageReposTimeMax = 2.0f;//主动进攻模式下围绕目标旋转走位最大时间
    [Header("Engage技能后脱离的判断距离")]
    public float m_EvadeDistance = 17.0f; // AI 开始闪避的触发距离
    [Header("Engage技能后脱离的几率")]
    public float m_EvadeRate = 1.0f; // 闪避行为的触发概率
    [Header("Defend")]
    [Header("Defend使用技能状态退出的最大时间，防止呆死")]
    public float m_DefendUseSkillTimeMin = 3.0f;
    public float m_DefendUseSkillTimeMax = 7.5f;
    [Header("Defend后变换位置的几率")]
    public float m_DefendRepositionRate = 0.75f;


    [Header("MISC")]
    [Header("BOSSAI脚本")]
    public string m_AIScript; // 指定 AI 行为脚本的名称
    [Header("是否需要Token")]
    public bool m_bRequireTokenForAttack = true;

    [Header("持有攻击TOKEN的时间")]
    public float m_KeepTokenTimeMin; // 持有目标的最小时间
    public float m_KeepTokenTimeMax; // 持有目标的最大时间
    [Header("AI 允许的攻击角度")]
    public float m_AllowAttackAngle = 30.0f; // AI 允许的攻击角度（与目标的偏差）
    [Header("感知到攻击声音的转向目视时间")]
    public float m_NoticeLookAtTimeMin = 1.0f;
    public float m_NoticeLookAtTimeMax = 2.0f;


    [Header("Target Selection Weights")]
    public float m_VisibilityWeight = 0.5f;
    public float m_DistanceWeight = 0.5f;
    public float m_OverTargetWeight = 0.5f;
    public float m_ThreatWeight = 0.5f;

    public bool m_bRoarFirst = false;

    public bool AllowDefend()
    {
        return ((int)m_CombatRole & (int)CombatRole.Defender) != 0;
    }
    public bool AllowEngage() 
    {
        return ((int)m_CombatRole & (int)CombatRole.Engager) != 0;
    }
}
