using System;
using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// UnitCore
// - 单位核心：生命周期分发、系统容器、数据/状态、事件派发
//-----------------------------------
public abstract class UnitCore : MonoBehaviour
{
    //-----------------------------------
    // 状态/ID
    //-----------------------------------
    protected static int s_NextAvailableID = 0;
    protected int m_UnitID;

    protected PlayerInteractionSystem m_InteractSys;
    protected bool m_bTryInteractSys;

    //-----------------------------------
    // 数据
    //-----------------------------------
    [SerializeField]
    protected DataAssetUnit m_UnitData;
    [SerializeField]
    protected UnitAttachment m_UnitAttachment;

    //-----------------------------------
    // 系统容器
    //-----------------------------------
    protected List<UnitSystemBase> m_Systems = new List<UnitSystemBase>();
    protected Dictionary<Type, UnitSystemBase> m_SystemsDictionary = new Dictionary<Type, UnitSystemBase>();

    protected BasicSystem m_BasicSystem;
    protected UnitEventSystem m_EventSys;
    protected ActionAbilitySystem m_ActionAbilitySystem;
    protected CombatSystem m_CombatSystem;
    protected SlotWeaponSystem m_WeaponSlotSys;
    protected MechSystem m_MechSystem;
    protected TowerSystem m_TowerSystem;
    protected UnitVisualSystem m_UnitVisualSystem;
    protected PawnAISystem m_PawnAISystem;
    protected AIMovementSystem m_AIMoveSystem;
    protected NavMeshMovementSystem m_NavMeshMovementSystem;
    protected StationaryMovementSystem m_StationaryMovementSystem;
    protected TrainMovementSystem m_TrainMovementSystem;
    protected SplineMovementSystem m_SplineMovementSystem;
    protected PlayerMovementSystem m_PlayerMoveSystem;
    protected PlayerControlMovementSystem m_PlayerControlMovementSystem;
    protected PilotMovementSystem m_PilotMovementSystem;
    protected SkillSystem m_SkillSystem;
    protected DebugSystem m_DebugSystem;
    protected MountSystem m_MountSystem;
    protected BuffSystem m_BuffSystem;
    protected AnimatorSystemBase m_AnimatorSystemBase;
    protected PlayerInteractionSystem m_PlayerInteractionSystem;
    protected ChargeSystem m_ChargeSystem;
    protected PilotSystem m_PilotSystem;
    protected PlayerAnimatorSystem m_PlayerAnimatorSystem;
    protected AIAnimatorSystem m_AIAnimatorSystem;
    protected VehicleSystem m_VehicleSystem;
    protected UISystem m_UISystem;
    protected InputControllerSystem m_InputControllerSystem;
    protected HoverTrainSubSystem m_HoverTrainSubSystem;
    protected FeedbackSystem m_FeedbackSystem;
    protected KnockbackSystem m_KnockbackSystem;
    protected LootBindSystem m_LootBindSystem;
    protected SoftTargetSelectionSystem m_SoftTargetSelectionSystem;

    private Action m_OnPostDeadCallback;
    private Action m_OnPreDeadCallback;
    //-----------------------------------
    // 运行时
    //-----------------------------------
    private bool m_bInitialize = false;
    public Vector2Int? CurrentCell { get; set; }

    //-----------------------------------
    // 基础访问
    //-----------------------------------
    public int GetUnitID() { return m_UnitID; }
    public DataAssetUnit GetUnitData() { return m_UnitData; }
    public BasicSystem GetBasicSystem() { return m_BasicSystem; }
    public UnitEventSystem GetEventSystem() { return m_EventSys; }
    public ActionAbilitySystem GetActionAbilitySystem() { return m_ActionAbilitySystem; }
    public CombatSystem GetCombatSystem() { return m_CombatSystem; }
    public SlotWeaponSystem GetSlotWeaponSystem() { return m_WeaponSlotSys; }
    public TowerSystem GetTowerSystem(){ return m_TowerSystem; }
    public MechSystem GetMechSystem() { return m_MechSystem; }
    public UnitVisualSystem GetUnitVisualSystem() { return m_UnitVisualSystem; }
    public PawnAISystem GetPawnAISystem() { return m_PawnAISystem; }
    public AIMovementSystem GetAIMovementSystem() { return m_AIMoveSystem; }
    public NavMeshMovementSystem GetNavMeshMovementSystem() { return m_NavMeshMovementSystem; }
    public StationaryMovementSystem GetStationaryMovementSystem() { return m_StationaryMovementSystem; }
    public TrainMovementSystem GetTrainMovementSystem() { return m_TrainMovementSystem; }
    public PlayerMovementSystem GetPlayerMoveSystem() { return m_PlayerMoveSystem; }
    public PlayerControlMovementSystem GetPlayerControlMovementSystem() { return m_PlayerControlMovementSystem; }

    protected PilotMovementSystem GetPilotMovementSystem() { return m_PilotMovementSystem; }
    public SkillSystem GetSkillSystem() { return m_SkillSystem; }
    public DebugSystem GetDebugSystem() { return m_DebugSystem; }
    public MountSystem GetMountSystem() { return m_MountSystem; }
    public BuffSystem GetBuffSystem() { return m_BuffSystem; }
    public AnimatorSystemBase GetAnimatorSystem() { return m_AnimatorSystemBase; }
    public PlayerInteractionSystem GetPlayerInteractionSystem() { return m_PlayerInteractionSystem; }
    public ChargeSystem GetChargeSystem() { return m_ChargeSystem; }
    public PilotSystem GetPilotSystem() { return m_PilotSystem; }
    public PlayerAnimatorSystem GetPlayerAnimatorSystem() { return m_PlayerAnimatorSystem; }
    public AIAnimatorSystem GetAIAnimatorSystem() { return m_AIAnimatorSystem; }
    public VehicleSystem GetVehicleSystem() { return m_VehicleSystem; }
    public UISystem GetUISystem() { return m_UISystem; }
    public InputControllerSystem GetInputControllerSystem() { return m_InputControllerSystem; }
    public HoverTrainSubSystem GetHoverTrainSubSystem() { return m_HoverTrainSubSystem; }
    public FeedbackSystem GetFeedbackSystem() { return m_FeedbackSystem; }
    public SplineMovementSystem GetSplineMovementSystem() { return m_SplineMovementSystem; }
    public KnockbackSystem GetKnockbackSystem() { return m_KnockbackSystem; }
    public LootBindSystem GetLootBindSystem() { return m_LootBindSystem; }
    public SoftTargetSelectionSystem GetSoftTargetSelectionSystem() { return m_SoftTargetSelectionSystem; }

    //-----------------------------------
    // 系统注册
    //-----------------------------------
    protected T AddSystem<T>() where T : UnitSystemBase, new()
    {
        // 避免重复添加同类系统
        if (m_SystemsDictionary.ContainsKey(typeof(T)))
        {
            T existed = m_SystemsDictionary[typeof(T)] as T;
            return existed;
        }

        T instance = new T();
        instance.m_UnitCore = this;
        instance.UnitSystemAwake();
        Debug.Assert(instance != null, typeof(T).Name + " not found on the unit.");

        m_Systems.Add(instance);
        m_SystemsDictionary[typeof(T)] = instance;

        if (m_BasicSystem == null && instance is BasicSystem)
        {
            m_BasicSystem = instance as BasicSystem;
        }
        else if (m_EventSys == null && instance is UnitEventSystem)
        {
            m_EventSys = instance as UnitEventSystem;
        }
        else if (m_ActionAbilitySystem == null && instance is ActionAbilitySystem)
        {
            m_ActionAbilitySystem = instance as ActionAbilitySystem;
        }
        else if (m_CombatSystem == null && instance is CombatSystem)
        {
            m_CombatSystem = instance as CombatSystem;
        }
        else if (m_WeaponSlotSys == null && instance is SlotWeaponSystem)
        {
            m_WeaponSlotSys = instance as SlotWeaponSystem;
        }
        else if (m_MechSystem == null && instance is MechSystem)
        {
            m_MechSystem = instance as MechSystem;
        }
        else if (m_TowerSystem == null && instance is TowerSystem)
        {
            m_TowerSystem = instance as TowerSystem;
        }
        else if (m_UnitVisualSystem == null && instance is UnitVisualSystem)
        {
            m_UnitVisualSystem = instance as UnitVisualSystem;
        }
        else if (m_PawnAISystem == null && instance is PawnAISystem)
        {
            m_PawnAISystem = instance as PawnAISystem;
        }
        else if (m_AIMoveSystem == null && instance is AIMovementSystem)
        {
            m_AIMoveSystem = instance as AIMovementSystem;
            if (m_NavMeshMovementSystem == null && instance is NavMeshMovementSystem)
            {
                m_NavMeshMovementSystem = instance as NavMeshMovementSystem;
            }
            else if (m_StationaryMovementSystem == null && instance is StationaryMovementSystem)
            {
                m_StationaryMovementSystem = instance as StationaryMovementSystem;
            }
            else if (m_TrainMovementSystem == null && instance is TrainMovementSystem)
            {
                m_TrainMovementSystem = instance as TrainMovementSystem;
            }
            else if (m_SplineMovementSystem == null && instance is SplineMovementSystem)
            {
                m_SplineMovementSystem = instance as SplineMovementSystem;
            }
        }
        else if (m_PlayerMoveSystem == null && instance is PlayerMovementSystem)
        {
            m_PlayerMoveSystem = instance as PlayerMovementSystem;
            if (m_PlayerControlMovementSystem == null && instance is PlayerControlMovementSystem)
            {
                m_PlayerControlMovementSystem = instance as PlayerControlMovementSystem;
            }
            else if (m_PilotMovementSystem == null && instance is PilotMovementSystem)
            {
                m_PilotMovementSystem = instance as PilotMovementSystem;
            }
        }
        else if (m_SkillSystem == null && instance is SkillSystem)
        {
            m_SkillSystem = instance as SkillSystem;
        }
        else if (m_DebugSystem == null && instance is DebugSystem)
        {
            m_DebugSystem = instance as DebugSystem;
        }
        else if(m_MountSystem == null && instance is MountSystem)
        {
            m_MountSystem = instance as MountSystem;
        }
        else if (m_BuffSystem == null && instance is BuffSystem)
        {
            m_BuffSystem = instance as BuffSystem;
        }
        else if(m_AnimatorSystemBase == null && instance is AnimatorSystemBase)
        {
            m_AnimatorSystemBase = instance as AnimatorSystemBase;
            if (m_PlayerAnimatorSystem == null && instance is PlayerAnimatorSystem)
            {
                m_PlayerAnimatorSystem = instance as PlayerAnimatorSystem;
                if (m_PlayerAnimatorSystem == null && instance is PlayerControlLocoAnimatorSystem)
                {
                    m_PlayerAnimatorSystem = instance as PlayerAnimatorSystem;
                }
            }
            else if (m_AIAnimatorSystem == null && instance is AIAnimatorSystem)
            {
                m_AIAnimatorSystem = instance as AIAnimatorSystem;
                if (m_AIAnimatorSystem == null && instance is FullLocoAnimatorSystem)
                {
                    m_AIAnimatorSystem = instance as AIAnimatorSystem;
                }
                else if (m_AIAnimatorSystem == null && instance is NonLocoAnimatorSystem)
                {
                    m_AIAnimatorSystem = instance as AIAnimatorSystem;
                }
                else if (m_AIAnimatorSystem == null && instance is PartialLocoAnimatorSystem)
                {
                    m_AIAnimatorSystem = instance as AIAnimatorSystem;
                }
            }
        }
        else if(m_PlayerInteractionSystem == null && instance is PlayerInteractionSystem)
        {
            m_PlayerInteractionSystem = instance as PlayerInteractionSystem;
        }
        else if (m_ChargeSystem == null && instance is ChargeSystem)
        {
            m_ChargeSystem = instance as ChargeSystem;
        }
        else if (m_PilotSystem == null && instance is PilotSystem)
        {
            m_PilotSystem = instance as PilotSystem;
        }
        
        else if (m_VehicleSystem == null && instance is VehicleSystem)
        {
            m_VehicleSystem = instance as VehicleSystem;
        }
        else if(m_UISystem == null && instance is UISystem)
        {
            m_UISystem = instance as UISystem;
        }
        else if(m_InputControllerSystem == null && instance is InputControllerSystem)
        {
            m_InputControllerSystem = instance as InputControllerSystem;
        }
        else if (m_HoverTrainSubSystem == null && instance is HoverTrainSubSystem)
        {
            m_HoverTrainSubSystem = instance as HoverTrainSubSystem;
        }
        else if (m_FeedbackSystem == null && instance is FeedbackSystem)
        {
            m_FeedbackSystem = instance as FeedbackSystem;
        }
        else if(m_KnockbackSystem == null && instance is KnockbackSystem)
        {
            m_KnockbackSystem = instance as KnockbackSystem;
        }
        else if(m_LootBindSystem == null && instance is LootBindSystem)
        {
            m_LootBindSystem = instance as LootBindSystem;
        }
        else if (m_SoftTargetSelectionSystem == null && instance is SoftTargetSelectionSystem)
        {
            m_SoftTargetSelectionSystem = instance as SoftTargetSelectionSystem;
        }
        return instance;
    }

    //-----------------------------------
    // Unity 生命周期
    //-----------------------------------
    protected virtual void Awake()
    {
        Debug.Assert(m_UnitData != null);
        Debug.Assert(m_UnitAttachment != null);

        OnUnitCoreAwake();
        PostAwake();
    }

    protected virtual void Start()
    {
        foreach (KeyValuePair<Type, UnitSystemBase> kv in m_SystemsDictionary)
        {
            kv.Value.Start();
        }
    }

    protected virtual void Update()
    {
        if (GameMain.Instance.IsPauseGame())
        {
            return;
        }
        if (!m_bInitialize)
        {
            //非运行时创建的单位
            Initialize(GameConstants.GetUnitSideByLayer(gameObject.layer));
        }
        DebugSystem dbgSys = GetDebugSystem();
        if (dbgSys != null && GameConstants.Instance.m_UnitDebugUI)
        {
            dbgSys.AddText("HP:" + GetBasicSystem().GetDynamicData().m_CurHealth.Cur + "\n");
        }

        for (int i = 0; i < m_Systems.Count; ++i)
        {
            if (m_Systems[i].IsEnableSubSystem())
            {
                m_Systems[i].Update();
            }
        }
    }
    protected void FixedUpdate()
    {
        for (int i = 0; i < m_Systems.Count; ++i)
        {
            if (m_Systems[i].IsEnableSubSystem())
            {
                m_Systems[i].FixedUpdate();
            }
        }
    }
    protected void LateUpdate()
    {
        for (int i = 0; i < m_Systems.Count; ++i)
        {
            if (m_Systems[i].IsEnableSubSystem())
            {
                m_Systems[i].LateUpdate();
            }
        }
    }
    protected void OnControllerColliderHit(ControllerColliderHit hit)
    {
        for (int i = 0; i < m_Systems.Count; ++i)
        {
            if (m_Systems[i].IsEnableSubSystem())
            {
                m_Systems[i].UnitSystemOnControllerColliderHit(hit);
            }
        }
    }
    protected void OnDestroy()
    {
        if (!Application.isPlaying)
            return;     // 退出 Play / 关场景时别再动 DOTween
        for (int i = 0; i < m_Systems.Count; ++i)
        {
            m_Systems[i].Destroy();
        }
        OnUnitCoreDestroyed();
        if (LevelUnitManager.Instance != null)
        {
            LevelUnitManager.Instance.UnregisterUnit(this);
        }
        else
        {
            Debug.LogWarning(name + " not found UnitManager.");
        }
    }

    //-----------------------------------
    // 子类实现
    //-----------------------------------
    public abstract void OnUnitCoreAwake();
    public abstract void OnUnitCoreDestroyed();
    public abstract GameConstants.UnitCoreType GetUnitCoreType();

    //-----------------------------------
    // 初始化阶段
    //-----------------------------------
    protected void PostAwake()
    {
        foreach (KeyValuePair<Type, UnitSystemBase> kv in m_SystemsDictionary)
        {
            kv.Value.PostUnitSystemAwake();
        }
    }
    public bool IsInitialize() { return m_bInitialize; }
    //单位重生/初始化
    public void Initialize(GameConstants.Side side)
    {
        m_bInitialize = true;
        // 分配唯一 ID
        s_NextAvailableID++;
        m_UnitID = s_NextAvailableID;
        gameObject.layer = GameConstants.GetLayerByUnitSide(side);
        GetBasicSystem().Setup(side);
        for (int i = 0; i < m_Systems.Count; ++i)
        {
            m_Systems[i].Initialize();
        }
        if (LevelUnitManager.Instance != null)
        {
            LevelUnitManager.Instance.RegisterUnit(this);
        }
        else
        {
            Debug.LogWarning(name + " not found UnitManager.");
        }
    }
    //单位死亡
    public void Uninitialize()
    {
        GetEventSystem().Dispatch(CustomEventData.EventType.DeadEvent, new DeadEventData() { m_Phase = DeadEventData.Phase.PostDead });
        m_OnPostDeadCallback?.Invoke();
        for (int i = 0; i < m_Systems.Count; ++i)
        {
            m_Systems[i].Uninitialize();
        }

        if (LevelUnitManager.Instance != null)
        {
            LevelUnitManager.Instance.UnregisterUnit(this);
        }
        else
        {
            Debug.LogWarning(name + " not found UnitManager.");
        }
        m_OnPreDeadCallback = null;
        m_OnPostDeadCallback = null;
    }

    //-----------------------------------
    // 子系统访问（O(1) + 兼容派生）
    //-----------------------------------
    /*
    public T GetSubSystem<T>(bool bRequireEnable = false) where T : UnitSystemBase
    {
        UnitSystemBase system;
        if (m_SystemsDictionary.TryGetValue(typeof(T), out system))
        {
            if (!bRequireEnable || system.IsEnableSubSystem())
            {
                return (T)system;
            }
        }
        // 回退：允许“派生类 is 基类”的场景（与旧实现兼容）
        foreach (UnitSystemBase s in m_SystemsDictionary.Values)
        {
            if ((!bRequireEnable || s.IsEnableSubSystem()) && s is T)
            {
                return (T)s;
            }
        }
        return null;
    }
    */
    public void Dispatch(CustomEventData.EventType eventName, CustomEventData eventData)
    {
        if (m_EventSys == null)
        {
            m_EventSys = GetEventSystem();
        }
        if (m_EventSys != null)
        {
            m_EventSys.Dispatch(eventName, eventData);
        }
    }

    //-----------------------------------
    // 位置/导航
    //-----------------------------------
    public void UpdatePosition()
    {
        if (LevelUnitManager.Instance != null)
        {
            LevelUnitManager.Instance.UpdateUnitPosition(this, transform.position);
        }
        else
        {
            Debug.LogWarning(name + " not found UnitManager.");
        }
    }
    public UnitAttachment GetAttachment() { return m_UnitAttachment; }
    public void SetPreDeadCallback(Action callback) { m_OnPreDeadCallback = callback; }
    public void SetPostDeadCallback(Action callback) { m_OnPostDeadCallback = callback; }
    public Action GetPreDeadCallback() { return m_OnPreDeadCallback; }
    public Action GetPostDeadCallback() { return m_OnPostDeadCallback; }
    public Vector3 GetCenter() { return m_UnitAttachment.m_CenterNode.position; }
    public Transform GetCenterTransform() { return m_UnitAttachment.m_CenterNode; }
    public Vector3 GetLocalCenter() { return m_UnitAttachment.m_CenterNode.localPosition; }
    public Vector3 GetVisual() { return m_UnitAttachment.m_VisualNode.position; }
    public Vector3 GetLocalVisual() { return m_UnitAttachment.m_VisualNode.localPosition; }
    public Vector3 GetPosition() { return transform.position; }
    public Quaternion GetRotation() { return transform.rotation; }
    public Vector3 GetPlaneForward()
    {
        Vector3 dir = transform.forward;
        dir.y = 0;
        return Vector3.Normalize(dir);
    }
    public UnitCore GetProxyUnitCore() { return GetBasicSystem().GetProxyUnitCore(); }

    public void SetActive(bool v)
    {
        gameObject.SetActive(v);
    }
    public void SetParent(Transform parent)
    {
        transform.SetParent(parent);
    }
    public void ResetPos()
    {
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
    }
}
