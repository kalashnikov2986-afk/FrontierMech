//--------------------------------
// 唯一具体的任务定义静态数据
//--------------------------------
using System;
using System.Collections.Generic;
using UnityEngine;

public enum TaskType
{
    Mainline = 0,
    Contract = 1 << 0,
    Intel = 1 << 1,
    Explore = 1 << 2,
}

public enum TaskPrimaryObjectiveType
{
    KillUnit = 0,
    CollectItem = 1,
    ReachArea = 2,
    CompleteMission = 3,
    Extract = 4,
    Interact = 5
}

[CreateAssetMenu(fileName = "DataAssetTask_", menuName = "ScriptableObjects/Level/Mission/MissionData")]
public class DataAssetTask : GuidAssetBase
{
    [Header("Type")]
    public TaskType m_TaskType = TaskType.Mainline;
    [Header("Weight")]
    public int m_Weight = 10; //在同一任务池中的权重，决定被选中的概率。仅供 Contract/Intel/Explore 任务使用，Mainline 任务不受此限制。
    [Header("Text")]
    public string m_TitleText;
    public string m_DescText;
    [Header("Gate")]
    public UnlockGate m_Gate; //通用解锁条件
    [Header("Primary Objective")]
    public TaskPrimaryObjectiveType m_PrimaryObjectiveType;//任务的首要目标类型
    [Header("Complete Effects")]
    public List<TaskEffectBase> m_Effects = new List<TaskEffectBase>();//完成的效果
    [Header("Acquire Cost (Unlock/Accept)")]
    public TransferBundle m_AcquireCost;
    [Header("Complete BonusRewardPreviewID")]
    public string m_BonusRewardPreviewID;
    [Header("Complete BonusRewardGroupID")]
    public string m_BonusRewardGroupID;
    [Header("Complete BaseRewardID")]
    public string m_BaseRewardID;
    [Header("Expire Days (per source)")]
    public IntRange m_ExpireDays = new IntRange(0, 2);
    [Header("Supply Tier (for Contract / Intel / Explore)")]
    public IntRange m_ProgressTier = new IntRange(0, 2);
    public string m_CutscenePath;
    public string m_ScenePath;

    //阻挡目标数量
    public int m_ProgressObjectiveCountMin = 1;
    public int m_ProgressObjectiveCountMax = 3;
    //子任务数量
    public int m_SideObjectiveCountMin = 1;
    public int m_SideObjectiveCountMax = 3;
    //目标的起始范围
    public Vector2 m_AllMakerStartRange = new Vector2(0.0f, 0.2f);
    //目标的结束范围
    public Vector2 m_AllMakerEndRange = new Vector2(0.8f, 1.0f);

    [Header("序列目标")]
    public List<ObjectiveData> m_MainObjectives;

    [Header("子任务目标")]
    public SideObjectiveSet m_SideObjectives;

    [Header("阶段任务目标")]
    public ProgObjectiveSet m_ProgObjectives;

    [Header("区块路径 & 主任务配置")]
    public List<ChunkSlotConfig> m_ChunkSlots = new List<ChunkSlotConfig>();

    [Serializable]
    public class ChunkSlotConfig
    {
        [Tooltip("固定块索引（空表示随机）")]
        public string m_FixedChunkGuid = "";

        [Tooltip("该槽位承载的主任务索引列表（空/含 -1 表示无主任务）")]
        public List<int> m_MainObjectiveIndices = new List<int>();

        [Header("Crystal Seeder")]
        [Tooltip("该 Chunk 本次任务保留多少个 CrystalSeeder；运行时只随机一次并缓存")]
        public IntRange m_CrystalSeederKeepCount = new IntRange(0, 0);
    }

    [Header("其它可选参数")]
    [Tooltip("用于某些突变/撤离类默认限时（若未在具体任务中覆盖）")]
    [Min(1f)] public float m_DefaultEscapeTimeLimit = 60f;
}
