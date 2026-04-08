using System;
using System.Collections.Generic;
using UnityEngine;

public class GameConstants : MonoBehaviour
{
    //-----------------------------------
    // LootTierKey
    // - 物品 / 掉落条目的单一档位
    // - 不要做成 Flags，因为它通常只会取一个值
    //-----------------------------------
    public enum LootTierKey
    {
        Common = 0,     // 常见：普通补给、基础弹药、基础维修
        Uncommon = 1,   // 较少见：更好的补给或较值钱杂物
        Rare = 2,       // 稀有：关键资源、较强维修、较高价值物
        Epic = 3,       // 很稀有：高强度战斗资源、强力模块
        Legendary = 4,  // 极稀有：顶级物品、特殊奖励
    }
    //-----------------------------------
    // LootTagFlags
    // - 可组合标签：用于物品语义 / 池过滤 / 模板变体上下文
    // - 当前阶段先合并使用；如果后面“物品标签”和“地图上下文标签”越来越混，
    //   再拆成 LootItemTagFlags + LootContextTagFlags
    //-----------------------------------
    [Flags]
    public enum LootTagFlags
    {
        None = 0,

        //-----------------------------------
        // Combat Functional
        //-----------------------------------
        AmmoLight = 1 << 0,   // 机炮 / 机枪
        AmmoHeavy = 1 << 1,   // 炮弹 / 导弹 / 火箭
        AmmoBlast = 1 << 2,   // 曲射 / HE / Incendiary
        AmmoFlame = 1 << 3,   // FlameFuel / 燃烧封锁

        RepairMech = 1 << 4,   // 机甲维修
        RepairTrain = 1 << 5,   // 列车维修
        ReviveMech = 1 << 6,   // AED 复苏

        //-----------------------------------
        // Non-Combat / Collection / Craft
        //-----------------------------------
        CraftMedical = 1 << 7,   // 医疗材料 / 医疗合成
        CraftIndustrial = 1 << 8,   // 工业材料 / 维修零件
        CraftElectronic = 1 << 9,   // 电子 / 数据 / 主板 / CPU
        SurvivalSupply = 1 << 10,  // 食物 / 民生 / 生活物资
        Collectible = 1 << 11,  // 收藏品 / 盲盒 / 手办 / 漫画
        HighValue = 1 << 12,  // 高价值稀有物
        AccessKey = 1 << 13,  // 门禁卡
        QuestLike = 1 << 14,  // 更偏任务交付 / 剧情
        CivilianScavenge = 1 << 15,  // 民用拾荒类
        MilitaryScavenge = 1 << 16,  // 军事 / 高科技拾荒类

        //-----------------------------------
        // Drop Control
        //-----------------------------------
        CombatLoot = 1 << 17,  // 可进常规战斗补给箱
        ScavengeLoot = 1 << 18,  // 可进常规拾荒箱
        HiddenReward = 1 << 19,  // 适合隐藏点 / 深支线奖励
        RareDrop = 1 << 20,  // 稀有池候选
        NoRandomLoot = 1 << 21,  // 不进普通随机池
    }
    /*
    public enum PlayerSkillHotkey
    {
        Q = 0,
        E = 1,
        V = 2,
        // 你后面要扩展就加：R/F/Ultimate...
    }
    */
    //-----------------------------------
    // 武器栏位
    //-----------------------------------
    public enum BodyPartIndex
    {
        None,
        PrimarySlot,
        SecondarySlot,
        TertiarySlot,
        MeleeSlot,
        AbilitySlot,
        UltimateSlot,
        SecMeleeSlot,
        Max,
    }
    //-----------------------------------
    // GameConstants - Weapon Overheat UI Type
    //-----------------------------------
    public enum WeaponOverheatUIType
    {
        Discrete = 0,   // 离散（UI 分段/格子）
        Continuous = 1, // 连续（UI 平滑条）
    }
    public enum CreditType
    {        
        Standard = 0,   // 标准货币
        Rare = 1,    // 高级货币
    }

    //枚举 - 玩家机甲和炮塔的武器
    public enum PlayerWeaponType
    {
        None = -1,
        WeaponScout,
        WeaponRanger,
        WeaponGuardian,
        WeaponCharger,
        WeaponSniper,
        WeaponMissileX4,

        Weapon_MG_LV_1 = 30,           // 瞬时命中塔（机枪/激光等）可防空
        Weapon_MG_LV_2,
        Weapon_MG_LV_3,
        Weapon_Canon_LV_1 = 41,   // 抛射火炮塔 不可防空
        Weapon_Canon_LV_2,
        Weapon_Canon_LV_3,
        Weapon_Flame_LV_1 = 51,           // 瞬时命中塔（机枪/激光等）可防空
        Weapon_Flame_LV_2,
        Weapon_Flame_LV_3,
        Weapon_Missile_LV_1 = 61,        // 导弹追踪塔 可防空
        Weapon_Missile_LV_2,
        Weapon_Missile_LV_3,
        Weapon_Artillery_LV_1 = 71,   // 抛射火炮塔 不可防空
        Weapon_Artillery_LV_2,
        Weapon_Artillery_LV_3,

        WeaponRocketX4,
        
    }
    //枚举 - 玩家可替换武器炮塔类型
    public enum PlayerUnitType
    {
        None = -1,
        MechScout,
        MechRanger,
        MechGuardian,
        MechCharger,
        MechSniper,

        Turret_MG_LV_1 = 30,           // 瞬时命中塔（机枪/激光等）可防空
        Turret_MG_LV_2,
        Turret_MG_LV_3,
        Turret_Canon_LV_1 = 41,   // 抛射火炮塔 不可防空
        Turret_Canon_LV_2,
        Turret_Canon_LV_3,
        Turret_Flame_LV_1 = 51,           // 瞬时命中塔（机枪/激光等）可防空
        Turret_Flame_LV_2,
        Turret_Flame_LV_3,
        Turret_Missile_LV_1 = 61,        // 导弹追踪塔 可防空
        Turret_Missile_LV_2,
        Turret_Missile_LV_3,
        Turret_Artillery_LV_1 = 71,   // 抛射火炮塔 不可防空
        Turret_Artillery_LV_2,
        Turret_Artillery_LV_3,

        Train = 100,
        Other = 101,
    }
    [Flags]
    public enum UnitTypeMask
    {
        Moveable = 1,
        Attack = 1 << 1,
        CanBeTarget = 1 << 2,
        CanBeDamage = 1 << 3,
        CanHitStop = 1 << 4,
        Boss = 1 << 5,
    }

    [Flags]
    public enum UnitVisualMarkerMask
    {
        None = 0,
        Name = 1 << 0,
        Frame = 1 << 1,
        HPShieldBar = 1 << 2,
        Distance = 1 << 3,
        Icon = 1 << 4,
        Highlight = 1 << 5,
        OnHud = 1 << 6,
        OffHud = 1 << 7,
        OnMiniMap = 1 << 8,
        OffMiniMap = 1 << 9,
        MainTargetStatus = 1 << 10,
        AlwaysShow = 1 << 11,
    }
    [Flags]
    public enum EntityVisualMarkerMask
    {
        None = 0,
        Name = 1 << 0,
        Dot = 1 << 1,
        Icon = 1 << 2,
        Highlight = 1 << 3,
        OnHud = 1 << 4,
        OffHud = 1 << 5,
        OnMiniMap = 1 << 6,
        OffMiniMap = 1 << 7,
    }
    //实体类型
    public enum EntityGameUsage
    {
        None = 0,
        TacticalSlot = 1,
        CollectableItem = 2,
        PickupSpawner = 3,
        Indicator = 4,
        TeamSpawner = 5,
        InteractItem = 6,
    }
    //战斗增益类型(战斗中临时增益)，靠击落无人机获得
    public enum CombatBuffType
    {
        None = 0,

        DamageBoost,
        FireRateUp,
        Invincible,
        FullHeal,
        CooldownRefresh,

        // 预留未来类型
        // MoveSpeedUp,
        // ResourceBoost,
        // etc...
    }
    //被击对象类型
    public enum DamageTargetType
    {
        BodyPart = 1,               // 普通机体部件
        CriticalBodyPart,           // 关键机体部件
        Object,                     // 独立UnitCore的物体
    }
    public enum DamageTargetVolume
    {
        Volume,                     // 体积
        ShieldCoverage,             // 护盾吸收伤害
    }

    //子弹伤害类型
    [Flags]
    public enum BulletDamageType
    {
        None = 0,
        Bullet = 1 << 0,  // 1
        Explosion = 1 << 1,   // 2
        Flame = 1 << 2, // 4
        Engery = 1 << 3, // 4
        Melee = 1 << 4,
        All = Bullet | Explosion | Flame | Engery | Melee
    }

    //伤害类型
    public enum DamageType
    {
        None,
        Normal,             //普通伤害
        Critical,           //暴击伤害
        Melee,              //近战伤害
    }

    public enum BehaviourType
    {
        MoveEngagePos,
        MoveEngagePlayer,
        Patrol,
        MoveDefendPos,
        MoveEngageTrain,
    }
    public enum CalculateWeaponType
    {
        Weapon,
        Skill,
        Ultimate
    }
    public enum BuffType
    {
        None = -1,
        AutoAim,
        BindShield,
        StatusModifier,
        Freeze,
        HealHP,
        Invincible,
        Null = 7,
        RemoteShield,
        SpawnTeam,
        Stealth,
        SwitchPrimaryWeapon,
        Teleport,
        Evade,
        GuardianSeige,
        TrainStatusModifier,
        Supply,
        Drone,
        Overdirve,
        Hover,
        MechRecall,
        Roar,
    }
    public enum FormationOffset
    {
        None = 0,            // No offset, follow directly behind
        Foreman,             // Front unit (equipped with Shield)
        Left,                // Left side of the player
        Right,               // Right side of the player
        FrontLeft,           // Front-left of the player
        FrontRight,          // Front-right of the player
        BehindLeft,          // Behind-left of the player
        BehindRight,         // Behind-right of the player
        Rear                 // Back unit (equipped with Heavy Weapon or Medic)
    }
    public enum UnitCoreType
    {
        UnitCoreTypeControllable,           //机甲
        UnitCoreTypeControllableUpgrade,    //炮塔
        UnitCoreTypePawn,                   //敌人
        UnitCorePilot,                      //驾驶员
        UnitCoreProtection,                 //保护物
        UnitHoverTrain,                     //列车
        DecoyBeacon,                        //诱饵信标   
    }
    public enum UnitStatus
    {
        Healthy,
        Downed,
        Dead,
        Break,
    }
    [Flags]
    public enum Side
    {
        None = 0,
        SideA = 1 << 0,
        SideB = 1 << 1,
        SideC = 1 << 2,
        Neutral = 1 << 3,
        // 组合常量（方便使用）
        All = SideA | SideB | SideC | Neutral
    }
    public enum IconIndex
    {
        None = -1,
        MainTask,
        ProgTask,
        SideTask,
        BaseCrystal,
        Core,//合成芯片材料
        Recipe,//蓝图
        Ammo,//弹药补给
        Special, // 特殊物品（如钥匙、任务道具等）
        Buff,
        Boss,
        Waypoint,
        Train,
        TrainCargo,
        Unit,
        KillIcon,
    }

    [Flags]
    public enum TacticalSpawnerType
    {
        None = 0,
        Horde = 1 << 0,
        Harassment = 1 << 1,
        Elite = 1 << 2,
        Boss = 1 << 3,
        AASRange = 1 << 4,
        AASClose = 1 << 5,
    }

    public enum HighlightState
    {
        Select,
        Overlay,
        InnerGlow,
    }
    public static GameConstants Instance { get; private set; }
    public const int TurretNum = 6;

    public static float m_GridNavMeshDistance = 3.0f;
    public static float m_GridObstacleOffDistance = 3.0f;
    public static float m_GridNavWalkableMeshDistance = 3.0f;
    //public static float m_GridOffsetDistance = 3.0f;
    public static float m_GridNoiseScale = 0.75f;
    
    public static float m_GridDataCellSize = 16.0f;
    public static float m_GridDataCellSize_Half = m_GridDataCellSize * 0.5f;
    
    public const float RefundRate = 0.6f;
    public static string[] SideName = { "SideA", "SideB", "Neutral" };


    public bool m_bHordeToggle = true;
    public bool m_bEliteToggle = true;
    public bool m_bHarassToggle = true;
    public int m_SelectedRangeNumber = 2;//选择的列车沿线远程敌人生成点数量
    public int m_SelectedCloseNumber = 3;//选择的列车沿线近战敌人生成点数量
    public int m_SelectedCrystalNumber = 8;//选择的列车沿线近战敌人生成点数量
    public bool m_bStarterToggle = true;
    public bool m_bFinisherToggle = true;

    public const float UpdateRoleTimer = 2.0f;
    public const bool m_bDrawDebug = false;
    public const bool DrawSpotLine = false;
    //----------------------------------
    //Token
    //----------------------------------
    public const float TokenMax = 3.0f;
    public const float TokenMin = 1.0f;
    public const int SideATokenNum = 5;
    public const int SideBTokenNum = 10;
    public const int SideCTokenNum = 10;
    public const int NeutralTokenNum = 10;
    //public const float TokenAccuracyLower = 0.9f;
    public const float TokenDamageModifyPlayerControlToEnemy = 1.0f;
    public const float TokenDamageModifyEnemyToPlayerControl = 1.0f;
    public const float TokenDamageModifyPlayerToEnemy = 0.85f;
    public const float TokenDamageModifyEnemyToPlayer = 0.85f;
    public const float TokenDamageModifyEnemyToFriend = 0.6f;
    public const float TokenDamageModifyFriendToEnemy = 0.6f;
    public const float TokenDamageModifyDefault = 0.5f;
    public const float GolobalDamageModify = 1.0f;
    //----------------------------------
    //AI
    //----------------------------------
    public const float AIUpdateAreaInterval = 1.0f;
    
    public const float GetGroundPosDistance = 5.0f;
    public const float TeamAIUpdateInterval = 2.0f;
    public const float TeamArriveDistance = 75.0f;
    //public const float SubTeamArriveDistance = 45.0f;
    public const float FindSpotRadius = 50.0f;
    public const float FindSpotOldScoreRate = 0.90f;
    public const float FindGridOldScoreRate = 0.90f;
    public const float SpotOverGridScore = 0.70f;

    public const float EngageMoveSkillMinDist = 20.0f;
    public const float m_DashStopDistance = 1.5f;
    public const float m_EngageDefendRadius = 150.0f;
    public const float m_PatrolDefendRadius = 150.0f;
    //public const float m_TeamMemberMoveStopDistance = 1.0f;
    //const
    public const float StopAvoidJitter = 0.5f;
    public const float GravityValue = -9.8f;
    public const float SampleDistance = 25.0f;
    public const float SnapAngle = 45f;
    public const float UpdateGridThreshold = 0.01f;
    public const float FiringAreaRadius = 175.0f;
    public const float FiringAreaRadiusInterval = 75.0f;
    public const float FollowCheckInterval = 2.5f;
    public const float FollowUpdateMinDistance = 5.0f;
    public const float FollowToDefendTime = 5.0f;
    public const float FollowDefendRadius = 175.0f;
    //护送监测半径
    public const float m_EscortFriendRadius = 35.0f;
    public const float m_EscortEnemyRadius = 55.0f;
    public const float m_EscortDetectionOffset = 0;
    public const float m_EscortStopDistance = 5.0f;

    // 只要目标 threatLevel >= 这个值，就视为“绝对目标”
    public const float AbsoluteThreatLevel = 100000.0f;
    // 绝对目标的基础分，确保压过所有其他项
    public const float AbsoluteThreatScoreBase = 1000000000.0f;
    //Layer
    public static int DefaultLayerIndex;
    public static int ObstacleLayerIndex;
    public static int GroundLayerIndex;
    public static int PlatformLayerIndex;
    public static int TriggerDetectorLayerIndex;
    public static int UnitPusherlayerIndex;
    public static int TriggerItemLayerIndex;
    public static int RadarDetectorLayerIndex;

    public static int UnitALayerIndex;
    public static int UnitBLayerIndex;
    public static int UnitCLayerIndex;

    public static int DamageTargetALayerIndex;
    public static int DamageTargetBLayerIndex;
    public static int DamageTargetCLayerIndex;
    public static int DamageTargetLayerIndex;

    public static int BulletALayerIndex;
    public static int BulletBLayerIndex;
    public static int BulletCLayerIndex;
    public static int BulletLayerIndex;

    //Layer Mask
    public static LayerMask DefaultLayerMask;
    public static LayerMask ObstacleLayerMask;
    public static LayerMask GroundLayerMask;
    public static LayerMask PlatformLayerMask;
    public static LayerMask TriggerDetectorLayerMask;
    public static LayerMask UnitPusherlayerMask;
    public static LayerMask TriggerItemLayerMask;
    public static LayerMask RadarDetectorLayerMask;

    public static LayerMask UnitALayerMask;
    public static LayerMask UnitBLayerMask;
    public static LayerMask UnitCLayerMask;

    public static LayerMask DamageTargetALayerMask;
    public static LayerMask DamageTargetBLayerMask;
    public static LayerMask DamageTargetCLayerMask;
    public static LayerMask DamageTargetLayerMask;

    public static LayerMask BulletALayerMask;
    public static LayerMask BulletBLayerMask;
    public static LayerMask BulletCLayerMask;
    public static LayerMask BulletLayerMask;

    //Custom Layer Mask
    public static LayerMask UnitLayerMask;
    public static LayerMask ProjectileSideACollideLayerMask;
    public static LayerMask ProjectileSideBCollideLayerMask;
    public static LayerMask ProjectileSideCCollideLayerMask;
    public static LayerMask ProjectileSideNeutralCollideLayerMask;

    public float CenterCircleRadius = 0.3f;
    public static float m_FocusLastTime = 0.2f;
    public Color m_FriendlyColor;
    public Color m_EnemyColor;
    public Color m_PlayerColor;
    public Color m_SkillColor;

    public Color m_LockedColor = Color.red; // Color when locked
    public Color m_DefaultColor = Color.white; // Default color

    public bool m_Debug = false;

    public static float m_ReloadInterval = 0.3f;
    public const float AverageUnitWide = 7.5f;
    public static float m_MouseSensitivity = 10.0f;
    public static float m_ScopeMouseSensitivity = 3.0f;
    public static bool m_InvertMouseY = false;
    public static bool m_InvertGamePadMouseY = false;
    public static float m_GamepadSensitivity = 10.0f;
    public static float m_ScopeGamepadSensitivity = 3.0f;
    //public const float m_HPRegenRate = 15f;  // HP recovery rate per second
    //public const float m_HPRegenDelay = 2.5f; // Delay before HP starts to regenerate
    public AnimationCurve m_ShotgunFalloff = AnimationCurve.Linear(0, 1, 1, 1); // Speed variation curve
    public AnimationCurve m_DashSpeedCurve = AnimationCurve.Linear(0, 1, 1, 1); // Speed variation curve
    public Color m_ChangingDownColor;
    public Color m_ChangingUpColor;
    public Color m_SkillChangingDownColor;
    public Color m_SkillChangingUpColor;
    [ColorUsage(true, true)]
    public Color m_FriendOutlineColor;
    [ColorUsage(true, true)]
    public Color m_EnemyOutlineColor;
    [Header("Debug")]
    public bool m_UnitDebugUI;

    [Header("UI Settings")]
    public const float m_MinScale = 0.2f; // Minimum scale for the UI indicator (when the target is far)
    public const float m_MaxScale = 5.0f; // Maximum scale for the UI indicator (when the target is close)
    public const float m_ScaleFactor = 10.0f; // Factor to adjust how fast the scale changes with distance
    public const float m_CombatUIDistant = 125.0f;
    //public const float m_ScreenDamageLevel = 1.0f;

    [Header("FX")]
    public const float ShowDotDistanceNear = 25.0f;
    public const float ItemTriggerDelay = 1.5f;
    public const float ItemIndicatorDistance = 30.0f;
    public const float InteractiveDistance = 10.0f;
    public const float LongUseKeyHoldTime = 0.5f;

    [Header("Tactical")]
    public const float m_GameplayFOV = 70.0f;
    public const float m_AimingFOV = 30.0f;
    public const float m_AimingScopeFOV = 15.0f;
    public const float m_AimSpeed = 0.25f;

    [Header("Tactical")]
    //public float m_TacticalCameraDistance = 80.0f;
    //public float m_TacticalCameraHeight = 80.0f;
    public Color m_HighlightBlue;
    public Color m_HighlightGold;
    public Color m_HighlightOrange;
    public Color m_HighlightRed;
    public const float m_DashCost = 1.0f;
    public const float m_HoverCostSpeed = 0.5f;
    public const float FindGridSpotReduce = 0.2f;
    public const float FindGridSpotIncrease = 2.0f;
    public const float m_TeleportDistance = 15.0f;


    //--------------------------------------------
    public const float m_GridCombatPreferenceEvaluatorWeightMin = 24.0f;
    public const float m_GridCombatPreferenceEvaluatorWeightMax = 24.0f;

    public const float m_GridVisibleEvaluatorWeightMin = 20.0f;
    public const float m_GridVisibleEvaluatorWeightMax = 30.0f;

    public const float m_GridCoverEvaluatorWeightMin = 2.0f;
    public const float m_GridCoverEvaluatorWeightMax = 4.0f;
    public const float m_CoverObstacleDistance = 10.0f;

    public const float m_GridPreferPositionEvaluatorWeightMin = 20.0f;
    public const float m_GridPreferPositionEvaluatorWeightMax = 40.0f;
    public const float m_GridPreferPositionEvaluator = 50.0f;

    public const float m_GridDistanceEvaluatorWeightMin = 14.0f;
    public const float m_GridDistanceEvaluatorWeightMax = 14.0f;
    public const float m_GridDistanceEvaluator = 35.0f;

    //-------------------------------------------
    public const float m_CoverSpotStaticValueEvaluatorWeightMin = 10.0f;
    public const float m_CoverSpotStaticValueEvaluatorWeightMax = 10.0f;
    public const float m_CoverSpotStaticValueEvaluator= 1.0f;

    public const float m_CoverSpotVisibleEvaluatorWeightMin = 20.0f;
    public const float m_CoverSpotVisibleEvaluatorWeightMax = 50.0f;

    public const float m_CoverSpotDirectionEvaluatorWeightMin = 20.0f;
    public const float m_CoverSpotDirectionEvaluatorWeightMax = 20.0f;

    public const float m_CoverSpotDistanceEvaluatorWeightMin = 22.0f;
    public const float m_CoverSpotDistanceEvaluatorWeightMax = 22.0f;
    public const float m_CoverSpotDistanceEvaluator = 18.0f;

    public const float m_CoverSpotPreferPositionEvaluatorWeightMin = 20.0f;
    public const float m_CoverSpotPreferPositionEvaluatorWeightMax = 40.0f;
    public const float m_CoverSpotPreferPositionEvaluator = 50.0f;

    public const float m_CoverSpotCombatPreferenceEvaluatorWeightMin = 24.0f;
    public const float m_CoverSpotCombatPreferenceEvaluatorWeightMax = 24.0f;

    public const float DefendBuffUseTime = 4.0f;
    public const float m_FireNoticeLookAtDistance = 100.0f;
    public const float m_FireAlertDistance = 25.0f;
    public const float m_FireNoticeLookAtTimeInterval = 5.0f;
    public const float m_PlayHitInterval = 0.25f;
    
    public const float m_AutoSpawnDistance = 200.0f;
    //public const float m_DefaultFormationDistance = 2.0f;
    public const float m_DefaultFormationDistance = 2.0f;
    public const float m_BulletTimeSlow = 0.4f;
    public int m_FrameRate = -1;
    public float m_ChargeImmediateDamage = 100.0f;
    public float m_ChargePerSecDamage = 120.0f;
    public bool m_EnableAimAssitant = false;
    public static bool m_bEnableVibrate = true;

    //IK
    public static float m_LookWeight = 1.0f;
    public static float m_ChestWeight = 1.0f;
    public static float m_HeadWeightValue = 1.0f;
    public static float m_ClampWeightValue = 0.2f;

    public const float TeamArriveScale = 2.0f;
    
    public const float SensorReDetectTime = 3.0f;
    public const float CenterUIFadeTime = 4.5f;
    public const float PlayerStatusUIFadeTime = 5.0f;
    public const float HitCooldown = 1.0f;
    public const float ShieldSpeedModify = 0.75f;

    public const float m_AmmoWeightRate = 20.0f;
    public const float m_CargoWeightRate = 10.0f;
    public const float m_AIFireRate = 0.3f;
    public const float m_WarningDuration = 3.0f;
    public const float m_TacticalCameraDistance = 50.0f;
    public const float m_HPShieldRegenInterval = 0.2f;

    //public float m_AreaSpawnRate = 0.75f;
    public const int m_AreaSpawnCount = 3;
    public const float m_AreaSpawnRandomness = 0.2f;

    public const float ReviveTime = 5.0f;
    public const float m_VisionRangeMultiplier = 1.0f;
    public const float m_VisionCombatRangeMultiplier = 1.5f;

    public const int m_MountsToStop = 10;                // 达到该挂载数时列车速度降为 0
    public const bool m_EnableMountSlow = true;         // 开关，方便测试
    public const float m_SpeedLerpRate = 8f;      // 平滑速率，越大越快接近目标（设置为 Mathf.Infinity 可禁用平滑）

    public const string m_AASRangeTeamDataID = "AASRange";
    public const string m_AASCloseTeamDataID = "AASClose";
    public const string m_EliteWaveScheduleID = "Elite_01";
    public const string m_HarassmentTeamDataID = "Harassment";
    public const int m_MechPrimaryWeaponSlot = 0;
    public const int m_MechSecondaryWeaponSlot = 1;
    public const int m_MechArmorSlot = 2;
    public const int m_MechBaseSlot = 3;
    public const int m_MechWeaponSlot = 4;
    public const int m_TrainArmorSlot = 0;
    public const int m_TrainBaseSlot = 1;
    public const int m_TrainSkillSlot_0 = 2;
    public const int m_TrainSkillSlot_1 = 3;
    public const float MinSearchDuration = 0.5f;
    public const float SearchRotateSpeed = 180.0f;
    public const float SkillDurationModify = 1.0f;
    public const int Seed = 10000;


    [Header("Objective Popup Delays")]
    public const float m_ObjectivePopupStartDelay = 0.5f;
    public const float m_ObjectivePopupTriggerDelay = 0.5f;
    public const float m_ObjectivePopupFinishSuccessDelay = 0.5f;
    public const float m_ObjectivePopupFinishFailDelay = 0.5f;

    [Header("Objective Conversation Delays")]
    public const float m_ConversationObjectiveStartDelay = 2.0f;
    public const float m_ConversationObjectiveTriggerDelay = 2.0f;
    public const float m_ConversationObjectiveFinishSuccessDelay = 2.0f;
    public const float m_ConversationObjectiveFinishFailDelay = 2.0f;

    [Header("过热惩罚")]// 过热惩罚：冷却到 Max * 0.5 才允许再次开火
    public const float m_WeaponOverheatReleaseRatio = 0.5f;
    //射击后多少秒内不冷却（惩罚/手感控制）
    public const float m_WeaponOverheatNoCoolTimeAfterFire = 0.2f;
    public static float kEps = 0.0001f;

    public Color m_IndicatorMoveBlueColor = new Color(0.24f, 0.74f, 1.00f, 1.00f);  // #3DBDFF
    public Color m_IndicatorHoldRedColor = new Color(0.72f, 0.78f, 0.86f, 1.00f);  // #B8C7DB  改为灰蓝 Hold
    public Color m_IndicatorObjectiveOrangeColor = new Color(0.96f, 0.60f, 0.20f, 1.00f);  // #F59933
    public Color m_IndicatorEscortFarAmberColor = new Color(0.95f, 0.76f, 0.28f, 1.00f);  // #F2C247
    public Color m_IndicatorWaitingSplineColor = new Color(0.63f, 0.55f, 0.92f, 1.00f);  // #A18CEB
    public Color m_IndicatorUnderAttackColor = new Color(0.92f, 0.26f, 0.30f, 1.00f);  // #EB424D
    public static float MaxRecallDistance = 100.0f;
    public static readonly Color SelfInfoDangerBg = Hex("#B83228E0"); // 击倒 / Down
    public static readonly Color SelfInfoRecallBg = Hex("#D97706E0"); // 主动返回 / Recall
    public static readonly Color SelfInfoInfoBg = Hex("#2563EBE0"); // 普通信息
    public static readonly Color SelfInfoWarningBg = Hex("#EAB308E0"); // 警告 / 条件不足
    public static readonly Color SelfInfoSuccessBg = Hex("#16A34AE0"); // 成功 / 完成
    public static readonly Color SelfMissionFail = Hex("#B83228E0"); // 主任务失败

    //public static float m_WarningForceStopTime = 4.5f;
    //public const float m_DefaultCreationFormationDistance = 0.1f;
    void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        DefaultLayerIndex = LayerMask.NameToLayer("Default");
        ObstacleLayerIndex = LayerMask.NameToLayer("Obstacle");
        GroundLayerIndex = LayerMask.NameToLayer("Ground");
        PlatformLayerIndex = LayerMask.NameToLayer("Platform");
        TriggerDetectorLayerIndex = LayerMask.NameToLayer("TriggerDetector");
        UnitPusherlayerIndex = LayerMask.NameToLayer("UnitPusher");
        TriggerItemLayerIndex = LayerMask.NameToLayer("TriggerItem");
        RadarDetectorLayerIndex = LayerMask.NameToLayer("RadarDetector");
        UnitALayerIndex = LayerMask.NameToLayer("UnitA");
        UnitBLayerIndex = LayerMask.NameToLayer("UnitB");
        UnitCLayerIndex = LayerMask.NameToLayer("UnitC");
        DamageTargetALayerIndex = LayerMask.NameToLayer("DamageTargetA");
        DamageTargetBLayerIndex = LayerMask.NameToLayer("DamageTargetB");
        DamageTargetCLayerIndex = LayerMask.NameToLayer("DamageTargetC");
        DamageTargetLayerIndex = LayerMask.NameToLayer("DamageTarget");
        BulletALayerIndex = LayerMask.NameToLayer("BulletA");
        BulletBLayerIndex = LayerMask.NameToLayer("BulletB");
        BulletCLayerIndex = LayerMask.NameToLayer("BulletC");
        BulletLayerIndex = LayerMask.NameToLayer("Bullet");

        DefaultLayerMask = 1 << GroundLayerIndex;
        ObstacleLayerMask = 1 << ObstacleLayerIndex | 1 << GroundLayerIndex;
        GroundLayerMask = 1 << GroundLayerIndex;
        PlatformLayerMask = 1 << PlatformLayerIndex;
        TriggerDetectorLayerMask = 1 << TriggerDetectorLayerIndex;
        UnitPusherlayerMask = 1 << UnitPusherlayerIndex;
        TriggerItemLayerMask = 1 << TriggerItemLayerIndex;
        RadarDetectorLayerMask = 1 << RadarDetectorLayerIndex;
        UnitALayerMask = 1 << UnitALayerIndex;
        UnitBLayerMask = 1 << UnitBLayerIndex;
        UnitCLayerMask = 1 << UnitCLayerIndex;
        DamageTargetALayerMask = 1 << DamageTargetALayerIndex;
        DamageTargetBLayerMask = 1 << DamageTargetBLayerIndex;
        DamageTargetCLayerMask = 1 << DamageTargetCLayerIndex;
        DamageTargetLayerMask = 1 << DamageTargetLayerIndex;
        BulletALayerMask = 1 << BulletALayerIndex;
        BulletBLayerMask = 1 << BulletBLayerIndex;
        BulletCLayerMask = 1 << BulletCLayerIndex;
        BulletLayerMask = 1 << BulletLayerIndex;

        //Custom layer mask
        UnitLayerMask = 1 << UnitBLayerIndex | 1 << UnitALayerIndex | 1 << UnitCLayerIndex;

        ProjectileSideACollideLayerMask = 
            1 << DamageTargetLayerIndex
            | 1 << DamageTargetBLayerIndex
            | 1 << DamageTargetCLayerIndex
            | 1 << BulletLayerIndex
            | 1 << BulletBLayerIndex
            | 1 << BulletCLayerIndex
            | 1 << ObstacleLayerIndex
            | 1 << GroundLayerIndex
            | 1 << PlatformLayerIndex;

        ProjectileSideBCollideLayerMask =
            1 << DamageTargetLayerIndex
            | 1 << DamageTargetALayerIndex
            | 1 << DamageTargetCLayerIndex
            | 1 << BulletLayerIndex
            | 1 << BulletALayerIndex
            | 1 << BulletCLayerIndex
            | 1 << ObstacleLayerIndex
            | 1 << GroundLayerIndex
            | 1 << PlatformLayerIndex;

        ProjectileSideCCollideLayerMask =
            1 << DamageTargetLayerIndex
            | 1 << DamageTargetALayerIndex
            | 1 << DamageTargetBLayerIndex
            | 1 << BulletLayerIndex
            | 1 << BulletALayerIndex
            | 1 << BulletBLayerIndex
            | 1 << ObstacleLayerIndex
            | 1 << GroundLayerIndex
            | 1 << PlatformLayerIndex;

        ProjectileSideNeutralCollideLayerMask =
            1 << DamageTargetLayerIndex
            | 1 << DamageTargetALayerIndex
            | 1 << DamageTargetBLayerIndex
            | 1 << DamageTargetCLayerIndex
            | 1 << BulletLayerIndex
            | 1 << BulletALayerIndex
            | 1 << BulletBLayerIndex
            | 1 << BulletCLayerIndex
            | 1 << ObstacleLayerIndex
            | 1 << GroundLayerIndex
            | 1 << PlatformLayerIndex;
    }

    public static Side GetUnitSideByLayer(int layer)
    {
        if (layer == GameConstants.UnitALayerIndex)
        {
            return Side.SideA;
        }
        else if (layer == GameConstants.UnitBLayerIndex)
        {
            return Side.SideB;
        }
        else if (layer == GameConstants.UnitCLayerIndex)
        {
            return Side.SideC;
        }
        return Side.Neutral;
    }
    public static int GetLayerByUnitSide(Side side)
    {
        if (side == Side.SideA)
        {
            return GameConstants.UnitALayerIndex;
        }
        else if (side == Side.SideB)
        {
            return GameConstants.UnitBLayerIndex;
        }
        else if (side == Side.SideC)
        {
            return GameConstants.UnitCLayerIndex;
        }
        else if (side == Side.Neutral)
        {
            return GameConstants.UnitCLayerIndex;
        }
        return DefaultLayerIndex;
    }
    public static Side GetOppositeSides(GameConstants.Side self)
    {
        GameConstants.Side allCombatSides = GameConstants.Side.SideA | GameConstants.Side.SideB | GameConstants.Side.SideC;

        // 仅保留战斗阵营（去掉 Neutral/None）
        GameConstants.Side selfCombat = self & allCombatSides;

        // selfCombat 为 0（None/Neutral/只有Neutral）时，不存在对立方
        if (selfCombat == GameConstants.Side.None)
        {
            return GameConstants.Side.None;
        }

        // 对立方 = 全部战斗阵营 - 自己阵营集合
        GameConstants.Side opposite = allCombatSides & (~selfCombat);
        return opposite;
    }
    public static Side GetSideByDamageTargetLayer(int layer)
    {
        if (layer == GameConstants.DamageTargetALayerIndex)
        {
            return Side.SideA;
        }
        else if (layer == GameConstants.DamageTargetBLayerIndex)
        {
            return Side.SideB;
        }
        else if (layer == GameConstants.DamageTargetCLayerIndex)
        {
            return Side.SideC;
        }
        return Side.Neutral;
    }
    public static int GetDamageTargetLayerBySide(Side side)
    {
        if (side == Side.SideA)
        {
            return GameConstants.DamageTargetALayerIndex;
        }
        else if (side == Side.SideB)
        {
            return GameConstants.DamageTargetBLayerIndex;
        }
        else if (side == Side.SideC)
        {
            return GameConstants.DamageTargetCLayerIndex;
        }
        return GameConstants.DamageTargetLayerIndex;
    }
    public static Side GetUnitSideByBulletLayer(int layer)
    {
        if (layer == GameConstants.BulletALayerIndex)
        {
            return Side.SideA;
        }
        else if (layer == GameConstants.BulletBLayerIndex)
        {
            return Side.SideB;
        }
        else if (layer == GameConstants.BulletCLayerIndex)
        {
            return Side.SideC;
        }
        return Side.Neutral;
    }
    public static int GetBulletLayerByUnitSide(Side side)
    {
        if (side == Side.SideA)
        {
            return GameConstants.BulletALayerIndex;
        }
        else if (side == Side.SideB)
        {
            return GameConstants.BulletBLayerIndex;
        }
        else if (side == Side.SideC)
        {
            return GameConstants.BulletCLayerIndex;
        }
        else if (side == Side.Neutral)
        {
            return GameConstants.BulletLayerIndex;
        }
        return BulletLayerIndex;
    }
    public static int GetColliderLayerMaskByBulletLayer(int bulletLayer)
    {
        if (bulletLayer == BulletALayerIndex)
            return ProjectileSideACollideLayerMask;
        else if (bulletLayer == BulletBLayerIndex)
            return ProjectileSideBCollideLayerMask;
        else if (bulletLayer == BulletCLayerIndex)
            return ProjectileSideCCollideLayerMask;
        else if (bulletLayer == BulletLayerIndex)
            return ProjectileSideNeutralCollideLayerMask;
        return ProjectileSideNeutralCollideLayerMask;
    }
    public static int GetDamageLayerMaskByBulletLayer(int bulletLayer)
    {
        if (bulletLayer == BulletALayerIndex)
            return DamageTargetBLayerMask | DamageTargetCLayerMask | DamageTargetLayerMask;
        else if (bulletLayer == BulletBLayerIndex)
            return DamageTargetALayerMask | DamageTargetCLayerMask | DamageTargetLayerMask;
        else if (bulletLayer == BulletCLayerIndex)
            return DamageTargetALayerMask | DamageTargetBLayerMask | DamageTargetLayerMask;
        else if (bulletLayer == BulletLayerIndex)
            return DamageTargetALayerMask | DamageTargetBLayerMask | DamageTargetCLayerMask | DamageTargetLayerMask;
        return DamageTargetALayerMask | DamageTargetBLayerMask | DamageTargetCLayerMask | DamageTargetLayerMask;
    }

    public static float GetDamageModifierByUnit(UnitCore src, UnitCore target)
    {
        Debug.Assert(target != null);
        if (src == null)
            return TokenDamageModifyDefault;
        Side srcSide = src.GetBasicSystem().GetSide();
        Side targetSide = target.GetBasicSystem().GetSide();
        if (src.GetBasicSystem().IsControlledByPlayer())
            return GameConstants.TokenDamageModifyPlayerControlToEnemy;
        if (src.GetUnitCoreType() == UnitCoreType.UnitCoreTypeControllable
            || src.GetUnitCoreType() == UnitCoreType.UnitCoreTypeControllableUpgrade)
            return GameConstants.TokenDamageModifyPlayerToEnemy;

        if (target.GetBasicSystem().IsControlledByPlayer())
            return GameConstants.TokenDamageModifyEnemyToPlayerControl;
        if (target.GetUnitCoreType() == UnitCoreType.UnitCoreTypeControllable
            || target.GetUnitCoreType() == UnitCoreType.UnitCoreTypeControllableUpgrade)
            return GameConstants.TokenDamageModifyEnemyToPlayer;
        if (srcSide == Side.SideA)
        {
            return GameConstants.TokenDamageModifyFriendToEnemy;
        }
        else if (targetSide == Side.SideA)
        {
            return GameConstants.TokenDamageModifyEnemyToFriend;
        }
        return TokenDamageModifyDefault;
    }
    private static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out Color color);
        return color;
    }
}
public struct FormationOffsets
{
    // Dictionary holding the formation positions with corresponding offset values in 2D (X, Y)
    private static readonly Dictionary<GameConstants.FormationOffset, Vector2> offsetDict = new Dictionary<GameConstants.FormationOffset, Vector2>
    {
        { GameConstants.FormationOffset.None, Vector2.zero },
        { GameConstants.FormationOffset.Foreman, new Vector2(0, 15) },        // Front (shield bearer)
        { GameConstants.FormationOffset.Left, new Vector2(-15, 15) },          // Left of the player (assault weapon)
        { GameConstants.FormationOffset.Right, new Vector2(15, 0) },          // Right of the player (assault weapon)
        { GameConstants.FormationOffset.FrontLeft, new Vector2(-15, 15) },     // Front-left of the player
        { GameConstants.FormationOffset.FrontRight, new Vector2(15, 15) },     // Front-right of the player
        { GameConstants.FormationOffset.BehindLeft, new Vector2(-15, -15) },   // Behind-left of the player
        { GameConstants.FormationOffset.BehindRight, new Vector2(15, -15) },   // Behind-right of the player
        { GameConstants.FormationOffset.Rear, new Vector2(0, -15) }           // Rear (heavy weapon or medic)
    };

    // Method to get the offset for a given formation position (returns the 2D offset for each slot)
    public static Vector2 GetOffset(GameConstants.FormationOffset formation)
    {
        return offsetDict.TryGetValue(formation, out Vector2 offset) ? offset : Vector2.zero;
    }

}