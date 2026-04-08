using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

//-----------------------------------
// WeaponSlotEntryTrans
// - 武器挂点与枪口信息（给 Weapon/FireSystem 使用）
//-----------------------------------
[System.Serializable]
public class WeaponSlotEntryTrans
{
    [Tooltip("武器槽位索引（身体部位/自定义枚举）")]
    public GameConstants.BodyPartIndex m_Slot;

    [Tooltip("武器的父级节点（安装位置）")]
    public Transform m_SlotParent;

    [Tooltip("武器枪口节点（发射起点/粒子/射线）")]
    public Transform m_MuzzleTransform;
}

//-----------------------------------
// UnitAttachment
// - 大杂烩式“引用收纳袋”：集中暴露各类节点/组件供子系统读取
// - 说明：后续可渐进式把大类拆分为独立 Attachment 模块；当前保持不动
//-----------------------------------
[DisallowMultipleComponent]
public class UnitAttachment : MonoBehaviour
{
    //-----------------------------------
    // 动画层参数（Animator 层索引）
    //-----------------------------------
    [System.Serializable]
    public class AnimationParameters
    {
        [Tooltip("基础动作层（行走/站立等）")]
        public int m_BaseLayer = 0;

        [Tooltip("技能动作层（冲刺/特殊技等）")]
        public int m_SkillLayer = 1;

        [Tooltip("受击反应层")]
        public int m_HitReactLayer = 2;

        [Tooltip("死亡层")]
        public int m_DeathLayer = 3;
        [Tooltip("冲刺是否有动画")]
        public bool m_DashAnim;
        [Tooltip("滑动是否有动画")]
        public bool m_HoverAnim;
    }

    //-----------------------------------
    // ★ 核心节点/通用数据
    //-----------------------------------
    [Header("整机/角色的可视根节点")]
    public Transform m_VisualNode;

    [Header("单位的几何中心/物理中心")]
    public Transform m_CenterNode;

    [Header("内置可受击目标点（头/胸/弱点等，按优先级或距离选择）")]
    public List<DamageTarget> m_BuildinDamageTargets = new List<DamageTarget>();

    [Header("动画层配置（Animator 层索引）")]
    public AnimationParameters m_AnimationParams = new AnimationParameters();

    //-----------------------------------
    // ★ 死亡相关（禁用碰撞/拆卸部件）
    //-----------------------------------
    [Header("死亡后需要禁用的碰撞体（避免后续阻塞/交互）")]
    public List<Collider> m_DeadDisableCollider = new List<Collider>();

    [Header("死亡后需要与主体分离的对象（碎片/装甲板等）")]
    public List<GameObject> m_DeadDetachObjects = new List<GameObject>();

    //-----------------------------------
    // ★ 角色与移动（Animator/CC/NavMesh）
    //-----------------------------------
    [Header("角色控制器（双足/人形移动用）")]
    public CharacterController m_CharacterController;

    [Header("导航代理（AI 寻路用）")]
    public NavMeshAgent m_NavMeshAgent;

    [Header("机甲动画控制器扩展（步伐/姿态事件等）")]
    public AnimatorSwitcher m_AnimatorSwitcher;

    //-----------------------------------
    // ★ 载具/上车交互
    //-----------------------------------
    [Header("驾驶员挂点（玩家/AI 驾驶员的停靠位置）")]
    public Transform m_PilotPt;

    [Header("通用交互触发器（拾取/对话/上车等）")]
    public InteractorTrigger m_Interactor;
    [Header("冲撞触发器")]
    public ChargeTrigger m_ChargeTrigger;
    //-----------------------------------
    // ★ 武器槽位（安装点与枪口）
    //-----------------------------------
    [Header("武器槽位与枪口列表（安装/开火）")]
    public List<WeaponSlotEntryTrans> m_WeaponSlots = new List<WeaponSlotEntryTrans>();

    //-----------------------------------
    // ★ 反馈/特效（受击/死亡/出现/破盾等）
    //-----------------------------------
    [Header("失能反馈")]
    public FeedbackPlayer m_DownedFeedback;

    [Header("复活反馈")]
    public FeedbackPlayer m_ReviveFeedback;

    [Header("死亡反馈（爆炸/解体等）")]
    public FeedbackPlayer m_DeadFeedback;

    [Header("消失反馈（传送/回收）")]
    public FeedbackPlayer m_DisappearFeedback;

    [Header("出现反馈（传送/部署）")]
    public FeedbackPlayer m_AppearFeedback;

    [Header("破碎反馈（护甲破损/破盾）")]
    public FeedbackPlayer m_BreakFeedback;

    [Header("通用索引化反馈列表")]
    public FeedbackDictionary m_FeedbackDictionary = new FeedbackDictionary();

    [Header("死亡反馈DFB")]
    public FeedbackPlayerCreater m_DeadFeedbackCreater;

    //-----------------------------------
    // ★ 炮塔/旋转架（Yaw/Pitch）
    //-----------------------------------
    [Header("Turret & Rotation")]
    [Tooltip("是否为炮塔型（仅旋转上层/不移动底座）")]
    public bool m_bTurret = false;

    [Tooltip("机身水平旋转节点（Yaw）")]
    public Transform m_BodyRotateYawNode;
    [SerializeField]
    public Quaternion m_RotationOffsetYaw = Quaternion.identity;
    [Tooltip("机身俯仰旋转节点（Pitch）")]
    public Transform m_BodyRotatePitchNode;
    public Transform m_BodyTurretRotatePitchNode;
    public Vector3 m_PlayerTurretPitchAxisLocal = Vector3.right; // 俯仰轴(局部空间) 默认X，不对就改
    [SerializeField]
    public Quaternion m_RotationOffsetPitch = Quaternion.identity;


    //-----------------------------------
    // ★ 相机相关（TPS/FPS/中心点）
    //-----------------------------------
    [Header("Camera")]
    [Tooltip("TPS 相机相对偏移（相对 CameraCenterNode）")]
    public Vector3 m_TPSCameraOffset = new Vector3(3.81f, 0.0f, -7.0f);
    public Vector3 m_TPSAimCameraOffset = new Vector3(3.81f, 0.0f, -7.0f);

    [Tooltip("相机中心节点（跟随/对准点）")]
    public Transform m_CameraCenterNode;

    [Tooltip("限制相机俯仰角（下限，单位：度）")]
    public float m_CameraPitchClampMin = -75.0f;

    [Tooltip("限制相机俯仰角（上限，单位：度）")]
    public float m_CameraPitchClampMax = 75.0f;

    [Tooltip("站立→转身的本体转向度数阈值（用于原地转向动画判定）")]
    public float m_RotateLocoDegree = 90.0f;

    [Tooltip("脚步事件（落地/尘土/声效回调等）")]
    public FootStepAnimEvent m_FootStepAnimEvent;

    //-----------------------------------
    // ★ 机体特性（喷焰/平台等）
    //-----------------------------------
    [Header("FlameEngine / Platform")]
    [Tooltip("喷焰推进/粒子驱动组件")]
    public FlameEngine m_FlameEngine;

    [Tooltip("搭乘平台（电梯/升降台等，存在则外部系统可挂载）")]
    public GameObject m_Platform;

    public AudioSource m_AliveLoopAudio;

    private void Awake()
    {
        if (m_VisualNode == null)
        {
            m_VisualNode = transform;
        }
        if (m_CenterNode == null)
        {
            m_CenterNode = transform;
        }
        m_FeedbackDictionary.RebuildGenericFeedbackMapDictionary();
    }

    //-----------------------------------
    // TryGetMuzzle：按槽位索引获取枪口 Transform
    //-----------------------------------
    public Transform GetMuzzle(GameConstants.BodyPartIndex slot)
    {
        if (m_WeaponSlots == null || m_WeaponSlots.Count == 0)
            return null;

        for (int i = 0; i < m_WeaponSlots.Count; i++)
        {
            WeaponSlotEntryTrans entry = m_WeaponSlots[i];
            if (entry == null)
                continue;

            if (entry.m_Slot == slot)
            {
                return entry.m_MuzzleTransform;
            }
        }

        return null;
    }

    //-----------------------------------
    // TryGetParent：按槽位索引获取安装父节点 Transform
    //-----------------------------------
    public Transform GetParent(GameConstants.BodyPartIndex slot)
    {
        if (m_WeaponSlots == null || m_WeaponSlots.Count == 0)
            return null;

        for (int i = 0; i < m_WeaponSlots.Count; i++)
        {
            WeaponSlotEntryTrans entry = m_WeaponSlots[i];
            if (entry == null)
                continue;

            if (entry.m_Slot == slot)
            {
                return entry.m_SlotParent;
            }
        }
        return null;
    }
}
