//-----------------------------------
// TaskProgressState (Save Data)
//-----------------------------------
using System;
using System.Collections.Generic;

[Serializable]
public class TaskOfferRecord
{
    public string m_OfferId;    // 任务实例 ID，指向某个 TaskDataAsset
    public TaskType m_TaskType; // 可能不需要

    public string m_TaskGuid;   // 指向 TaskDataAsset
    //public int m_RiskTier;
    public int m_CreatedDay;
    public int m_ExpireDay = -1; // -1 表示无到期

    public int m_Seed; //做什么用的？
}

// 任务进度状态，保存玩家的任务相关状态数据
[Serializable]
public class TaskProgressState
{
    public int m_MainlineIndex = 0;

    public List<string> m_CompletedMainTaskGuids = new List<string>();
    public int m_Day = 0;                // 出击次数口径
    public int m_SupplySeed = 0;
    public int m_SupplyGeneratedDay = -1;//用于锁定“同一天供给只生成一次”
    public List<TaskOfferRecord> m_ContractAvailable = new List<TaskOfferRecord>(); // 6
    public List<TaskOfferRecord> m_ContractActive = new List<TaskOfferRecord>();    // <=3
    public List<TaskOfferRecord> m_IntelActive = new List<TaskOfferRecord>();       // <=2
    public List<TaskOfferRecord> m_ExploreAvailables = new List<TaskOfferRecord>();      // 3~5

    public void ClearAllSupply()
    {
        m_ContractAvailable.Clear();
        m_ExploreAvailables.Clear();
        m_SupplyGeneratedDay = -1;
    }
}
