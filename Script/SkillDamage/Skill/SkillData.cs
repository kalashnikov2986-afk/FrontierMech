using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class FiringData
{
    public float m_Time;
    public Vector3 m_FireSrcPosOffset;
    public Vector2 m_FireSrcDirOffset;
    public Vector2 m_TargetPosOffset;
    public float m_AccurateBias; // 0 = uniform, 1 = Accurate
}

//-----------------------------------
// SkillCastPrepareType
//-----------------------------------
public enum SkillCastPrepareType
{
    Instant = 0,         // 立即释放
    SelectPosition = 1,  // 进入选点模式
    SelectTarget = 2,    // 进入选目标模式
    SelfInstant = 3,            // 自身
}

//-----------------------------------
// SkillRequestResult
//-----------------------------------
public enum SkillRequestResult
{
    Failed = 0,
    Started = 1,          // Instant 已经直接执行
    NeedSelectPosition = 2,
    NeedSelectTarget = 3,
}

//-----------------------------------
// SkillRequestData
// - SkillSystem.TryRequestUseSkill 的输出
//-----------------------------------
[Serializable]
public struct SkillRequestData
{
    public SkillRuntime m_Skill;
    public SkillData m_SkillData;         // 道具技能/通用：必须带上，Confirm 时需要
    public UnitCore m_User;
    public Action m_OnFinish;

    // 给 VisualLineArc 用的抛物线参数（你也可以直接从 SkillData 取）
    public float m_Speed;
    public float m_GravityY;
    public float m_MaxTime;
    public float m_Offset;

    // 预览同步节点（muzzle/slot）
    public Transform m_LineArcSync;

    public void Clear()
    {
        m_Skill = null;
        m_SkillData = null;
        m_User = null;
        m_OnFinish = null;
        m_LineArcSync = null;
        m_Speed = 0.0f;
        m_GravityY = 0.0f;
        m_MaxTime = 0.0f;
    }
}
[Serializable]
public class FiringTime
{
    public List<FiringData> m_Time;
    [Header("技能调用使用者动画ID")]
    public int m_AnimTrigger;
}

[Serializable]
public class SkillGrantEntry
{
    public SkillData m_Skill;
    // 这条授予技能要绑定到哪个武器槽（用于 muzzle / 武器脚本创建）
    public GameConstants.BodyPartIndex m_BindWeaponSlot;
    public GlobalInputManager.CtrlButton m_Hotkey; // 新增：授予到哪个热键位
}

[Serializable]
public class SkillTargetSpawnData
{
    //单个对象生成数据
    public string m_SpawnResName = "None";  // 对象池资源名（NPC/物体/陷阱/装置）
    public GenericPoolingManager.GenericType m_GenericPoolingCategory;
    //队伍数据
    public DataAssetTeam m_TeamData;
    //是否定时回收
    public float m_LifeTime = -1f;          // <0 不自动回收；>=0 则自动回收
}

[CreateAssetMenu(fileName = "New Skill Data", menuName = "ScriptableObjects/Unit/SkillData", order = 1)]
public class SkillData : ScriptableObject
{
    [Flags]
    public enum SkillUserType
    {
        Player = 1 << 0,  // 1
        AI = 1 << 1,   // 2
        Both = Player | AI
    }
    public enum  SkillIndex
    {
        NonIndexSkill = 0,
        NormalSkill = 1,
        UltimateSkill = 2,
    }

    public enum SkillType
    {
        NormalSkill = 0,
        //ChargerMeleeSkill = 1,
        ChargerChargeSkill = 2,
        ChargerFlameCoreSkill = 3,
        //Roar = 4,
        //Evade = 5,
    }
    [Header("技能类型")]
    public SkillType m_SkillType = SkillType.NormalSkill;
    [Header("连射/持续光束这类设为 true")]
    public bool m_bRealtimeAimDuringExecute = false;
    public float m_TargetModeArcSpeed = 10.0f;
    public float m_TargetModeArcGravityY = -9.8f;
    public float m_TargetModeArcMaxTime = 10.0f;
    public float m_TargetModeArcOffset = -20.0f;
    [Header("释放准备模式")]
    public SkillCastPrepareType m_CastPrepareType = SkillCastPrepareType.Instant;
    [Header("显示")]
    public string m_DisplayName;
    [TextArea(2, 6)]
    public string m_Description;
    [Header("AI使用")]
    public SkillUserType m_UserType = SkillUserType.Both;
    [Header("弹药消耗")]
    public float m_AmmoConsume = 0;
    //[Header("武器消耗槽位")]
    public GameConstants.BodyPartIndex m_SlotPart;
    [Header("技能使用场合")]
    public AttackSkillUsage m_AttackSkillUsage;//技能使用场合
    [Header("技能冷却时间")]
    public Vector2 m_CoolDownRange;//技能冷却时间范围
    [Header("武器类型")]
    public SkillWeaponType m_WeaponType;//武器类型
    [Header("使用技能中自动保持面对目标")]
    public bool m_bAllowRotateWhenUsingSkill = true;
    [Header("是否需要面对目标才能发起技能")]
    public bool m_bStartOnlyFacingTarget;//技能是否需要面对目标
    [Header("技能开始时瞬间转向目标（Yaw）")]
    public bool m_bSnapFacingToTargetOnStart = false;
    [Header("技能开始时瞬间转向镜头前方SnapFacingToCameraYawImmediate")]
    public bool m_bSnapFacingToCameraOnStart = false;
    [Header("技能动画延迟")]
    public float m_AnimDelay = 0.0f;
    [Header("技能调用使用者动画ID")]
    public int m_AnimTrigger;
    [Header("技能持续时间")]
    public float m_Duration;
    [Header("武器通用数据")]
    public CommonWeaponData m_CommonWeaponData;
    [Header("技能预警创建者")]
    public SkillWarningCreater m_SkillWarning;
    [Header("可选：命中时附加 Buff")]
    [SerializeField]
    public DataAssetBuff m_BuffData_Skill;
    [Header("目标延迟位置时间")]
    public float m_TargetDelayTime = 0;
    [Header("技能创建的子弹对象")]
    [GenericObjectDropdown(GenericPoolingManager.GenericType.Projectile)]
    public string m_BulletName;
    [Header("子弹缩放")]
    public float m_BulletScale = 1.0f;
    [Header("子弹准确度")]
    public float m_Accuracy;
    [Header("子弹速度")]
    public float m_Speed;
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
    public float m_DamageTimerInterval;
    [Header("随机角速度旋转模拟抛射桶装物")]
    public float m_RandomRotateSpeed;
    [Header("子弹技能发射者速度")]
    public bool m_bInheritVec = true;
    [Header("子弹伤害类型")]
    public GameConstants.BulletDamageType m_BulletDamageType;
    [Header("子弹重力")]
    public float m_Gravity = -9.8f;
    [Header("技能选择距离")]
    public float m_SelectRangeMin;
    public float m_SelectRangeMax;
    [Header("榴弹类型的曲线高度")]
    public float m_ArcScale = 1.0f;
    //[Header("技能是否自动冷却")]
    //public bool m_bAutomaticCoolDown = true;
    [Header("技能序号")]
    public SkillIndex m_SkillIndex;
    [Header("垂直子弹高度")]
    public float m_SpawnHeightOffset = 50f;       // Distance from target
    [Header("玩家技能战斗UI图标")]
    public Sprite m_Icon;
    [Header("子弹发射位置随机扩散度")]
    public float m_MuzzleRandomness;
    [Header("子弹释放时间表")]
    public List<FiringTime> m_FiringTimesRange;
    [Header("是否启用连招轮播（关闭=每次纯随机选择一组FiringTime）")]
    public bool m_bUseCombo = false;
    [Header("连招断招时间（仅在启用连招时生效，<=0 不启用）")]
    public float m_ComboBreakTime = 1.0f;
    [Header("命中是否暂停时间")]
    public bool m_bHitStop = false;
    [Header("技能允许后退闪避")]
    public bool m_bAllowEvade;

    [Header("技能开始时动态创建的Feedback")]
    public FeedbackPlayerCreater m_SkillStartFeedbackCreater;
    [Header("技能子弹对象动态创建的Feedback")]
    public FeedbackPlayerCreater m_SkillFireFeedbackCreater;
    [Header("技能结束对象动态创建的Feedback")]
    public FeedbackPlayerCreater m_SkillEndFeedbackCreater;
    [Header("技能调用Weapon的Feedback序号")]
    public string m_WeaponStartFeedbackName;
    public string m_WeaponFireFeedbackName;
    public string m_WeaponEndFeedbackName;
    [Header("技能调用UnitCore的Feedback序号")]
    public string m_UnitStartFeedbackName;
    public string m_UnitFireFeedbackName;
    public string m_UnitEndFeedbackName;
    //[Tooltip("物理更新频率（Hz）。例如 100 = fixedDeltaTime 0.01")]
    //public float m_PhysicsHz = 0.02f;
    [Header("静止")]
    public bool m_StopMoveWhenUsingSkill = false;
    //子弹生成对象
    public SkillTargetSpawnData m_TargetSpawnData;
}
