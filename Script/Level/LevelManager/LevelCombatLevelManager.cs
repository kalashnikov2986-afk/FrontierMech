using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//-------------------------------
// 战斗任务管理类（关卡内主导演/编排器）
//-------------------------------
public partial class LevelCombatLevelManager : MonoBehaviour
{

    public LevelCombatTimer m_LevelCombatTimer;
    public LevelCombatPhaseSwitcher m_LevelCombatPhaseSwitcher;
    //public LevelCombatEconomy m_LevelCombatEconomy;
    public LevelCombatPlayerControl m_LevelCombatPlayerControl;
    //public LevelCombatReward m_LevelCombatReward;
    public LevelCombatSpawn m_LevelCombatSpawn;
    public LevelCombatBuild m_LevelCombatBuild;
    public LevelCombatEffect m_LevelCombatEffect;
    public LevelCombatLoot m_LevelCombatLoot;
    public LevelCombatLootSpawner m_LevelCombatLootSpawner;
    public LevelCombatItemEffect m_LevelCombatItemEffect;
    public LevelCombatInteract m_LevelCombatInteract;
    public LevelSkillRuntimeManager m_LevelSkillRuntimeManager;
    public LevelCombatRevive m_LevelCombatRevive;

    [SerializeField]
    private VisualLineArc m_VisualLineArc;
    // 投放仓/烟雾演出需要的预制（原本在 Manager 的序列化字段）
    [Header("投放仓预制")]
    public GameObject m_DropPodPrefab;
    public GameObject m_DropPodSmoke;
    public GameObject m_DropPodNoEffect;
    public GameObject m_WormNestOneForAll;
    public GameObject m_WormDropPodOneForAll;
    //补给降落仓
    public GameObject m_SupplyDropPrefab;
    //-----------------------------------
    // 关卡退出原因
    //-----------------------------------
    public enum ExitReason
    {
        Complete, // 任务完成
        Fail,     // 任务失败
        Exit      // 用户主动退出
    }

    public static LevelCombatLevelManager Instance { get; private set; } // 单例模式

    //-----------------------------------
    // 阶段与初始配置
    //-----------------------------------
    public DataAssetTask m_DataAssetTask;                 // 当前关卡静态配置（可建塔白名单/初始资源等）
    //[SerializeField] public CombatLevelPhase.Phase m_InitialPhase = CombatLevelPhase.Phase.GamePlayPhase;
    [SerializeField] public Vector2 m_InitialBoundary = new Vector2(20, 20); // 战术阶段摄像边界
    [SerializeField] public float m_InitialWaitTime = 0f;
    //-----------------------------------
    // 建造、资源与 UI
    //-----------------------------------
    public List<TacticalSlot> m_TacticalSlots;       // 场景中的建造槽收集
  
    //-----------------------------------
    // 队伍与时间/载具控制
    //-----------------------------------
    public DataAssetTeam m_PlayerTeamDataTemplate;
  

    void Awake()
    {
        // 初始化单例
        if (Instance == null)
        {
            Instance = this;
            Initialize();
        }
        else
        {
            Instance.Initialize();
        }
    }
    protected void Initialize()
    {
        m_LevelCombatTimer = new LevelCombatTimer();
        m_LevelCombatPhaseSwitcher = new LevelCombatPhaseSwitcher(this);
        //m_LevelCombatEconomy = new LevelCombatEconomy(this);
        m_LevelCombatPlayerControl = new LevelCombatPlayerControl(this);
        //m_LevelCombatReward = new LevelCombatReward(this);
        m_LevelCombatSpawn = new LevelCombatSpawn(this);
        m_LevelCombatBuild = new LevelCombatBuild(this);
        m_LevelCombatEffect = new LevelCombatEffect(this);
        m_LevelCombatLoot = new LevelCombatLoot(this);
        m_LevelCombatLootSpawner = new LevelCombatLootSpawner(this);
        m_LevelCombatItemEffect = new LevelCombatItemEffect(this);
        m_LevelCombatInteract = new LevelCombatInteract(this);
        m_LevelSkillRuntimeManager = new LevelSkillRuntimeManager(this);
        m_LevelCombatRevive = new LevelCombatRevive(this);
    }
    private void Start()
    {
        // 进入关卡后的初始化：音乐、UI、建造槽收集、清空奖励缓冲
        GlobalAudioManager.Instance.PlayBGMState(BGMState.Peaceful, true);
        m_TacticalSlots.Clear();
        List<EntityBase> slots = LevelEntityManager.Instance.GetEntitiesByUsage(
            (int)GameConstants.EntityGameUsage.TacticalSlot, 0);
        for (int i = 0; i < slots.Count; i++)
        {
            m_TacticalSlots.Add(slots[i].GetComponent<TacticalSlot>());
        }
        //LevelAIDirector.Instance.Initialize();
    }
    protected virtual void Update()
    {
        m_LevelCombatPhaseSwitcher.Tick();
        m_LevelCombatPlayerControl.Tick();
        m_LevelCombatInteract.Tick();
        m_LevelSkillRuntimeManager.Tick();
        m_LevelCombatRevive.Tick();
        if (m_LevelCombatPhaseSwitcher.GetCurPhase().GetPhase() == CombatLevelPhase.Phase.GamePlayPhase)
        {
            LevelSpawnManager.Instance.UpdateSpawn();
        }

        //m_LevelCombatSpawn.Tick();
    }

    public void AddTacticalSlot(TacticalSlot slot)
    {
        if (!m_TacticalSlots.Contains(slot))
            m_TacticalSlots.Add(slot);
    }
    public void RemoveTacticalSlot(TacticalSlot slot)
    {
        if (m_TacticalSlots.Contains(slot))
            m_TacticalSlots.Remove(slot);
    }

    private void AddBuff(string str)
    {
        DataAssetBuff buff = GlobalStaticDataManager.Instance.m_GlobalBuffDatabase.GetByGuid(str);
        UnitCore train = LevelUnitManager.Instance.GetHoverTrain();
        buff.CreateRuntime(train, train);
    }

    //-----------------------------------
    // 命中停顿（HitStop）：暂停时间比例并插入两段停顿
    //-----------------------------------

    public float GetPathLength()
    {
        if(LevelChunkManager.Instance 
            && LevelChunkManager.Instance.GetChunkPlanner() != null 
            && LevelUnitManager.Instance != null
            && LevelUnitManager.Instance.GetHoverTrain().GetHoverTrainSubSystem() != null)
        {
            float distance = LevelChunkManager.Instance.GetChunkPlanner().GetFinalMainObjectiveGlobalPos();
            return distance - LevelUnitManager.Instance.GetHoverTrain().GetHoverTrainSubSystem().GetInitialOffset();
        }
        return 8196.0f;
    }

    public VisualLineArc GetVisualLineArc()
    {
        return m_VisualLineArc;
    }

    public void OnLevelChunkLoaded(MapChunk mapChunk)
    {
        UnitCore train = LevelUnitManager.Instance.GetHoverTrain();
        HoverTrainSubSystem trainSys = train.GetHoverTrainSubSystem();
        trainSys.ResetTrainSpline(
            trainSys.GetHoverTrainAttachment().m_InitialOffsetPos,
            mapChunk.m_Spline);

        UnitCore uc = LevelUnitManager.Instance.GetWanderMech();
        if (uc != null)
        {
            GameMain.Instance.StartDelayedCall(
                2,
                () =>
                {
                    uc.GetAIMovementSystem().SetPosition(
                        trainSys.GetUnitCore().transform.position + new Vector3(10.0f, 0f, 10.0f));
                });
        }
        GameMain.Instance.StartDelayedCall(
                3,
                () =>
                {
                    //创建导演开始区域触发器
                    GameObject starter = PrefabManager.Instance.GetPrefab(PrefabGroup.Common, "DirectorStartRegionTrigger");
                    GameObject triggerObj = Instantiate(starter, train.gameObject.transform.position, Quaternion.identity);
                });
        
    }
}
