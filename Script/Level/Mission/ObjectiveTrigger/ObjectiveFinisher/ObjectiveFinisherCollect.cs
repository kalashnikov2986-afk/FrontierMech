using System;
using System.Collections.Generic;
using UnityEngine;
//-----------------------------------
// 收集型目标完成器：达到目标即完成
//-----------------------------------
public class ObjectiveFinisherCollect : ObjectiveFinisherBase
{
    private GlobalGameEconomyManager m_Econ;
    private bool m_HasSubmitted = false;
    [SerializeField]
    private EntityInteractable m_EntityInteractable;
    protected override void Awake()
    {
        base.Awake();
        m_EntityInteractable.m_CheckInteractCB += CheckNeed;
        m_EntityInteractable.m_InteractCB += DoActive;
        m_Econ = GlobalGameManager.Instance.m_GlobalGameEconomyManager;
    }

    private bool CheckNeed(UnitCore core)
    {
        ObjectiveData objData = m_ObjectiveRuntime.GetObjectiveData();

        Dictionary<string, int> need = new Dictionary<string, int>(16);
        BuildNeedDict(objData, need);

        // 没有需求项 -> 直接完成
        if (need.Count <= 0)
        {
            m_HasSubmitted = true;
            return true;
        }

        TransferBundle cost = BuildCostBundleFromNeed(need);

        Dictionary<string, NeedSatisfyInfo> needInfo;
        bool ok = m_Econ.HasCost(cost, out needInfo);
        return ok;
    }
    private static TransferBundle BuildCostBundleFromNeed(Dictionary<string, int> need)
    {
        TransferBundle b = new TransferBundle();
        b.m_Currency = new Currency();
        b.m_Currency.m_Credits = 0;
        b.m_Currency.m_RareCredits = 0;

        if (need == null || need.Count <= 0)
        {
            b.m_Items = null;
            return b;
        }

        List<ItemAmount> list = new List<ItemAmount>(need.Count);
        foreach (KeyValuePair<string, int> kv in need)
        {
            if (string.IsNullOrEmpty(kv.Key)) continue;
            if (kv.Value <= 0) continue;

            ItemAmount ia = new ItemAmount();
            ia.m_ItemGuid = kv.Key;
            ia.m_Amount = kv.Value;
            list.Add(ia);
        }

        b.m_Items = (list.Count > 0) ? list : null;
        return b;
    }
    private void DoActive(UnitCore uc)
    {
        if (m_HasSubmitted) return;

        ObjectiveData objData = m_ObjectiveRuntime.GetObjectiveData();

        Dictionary<string, int> need = new Dictionary<string, int>(16);
        BuildNeedDict(objData, need);

        // 没有需求项 -> 直接完成
        if (need.Count <= 0)
        {
            m_HasSubmitted = true;
            return;
        }

        TransferBundle cost = BuildCostBundleFromNeed(need);

        string reason;
        bool ok = m_Econ.TryPayCost(cost, out reason);
        if (!ok)
        {
            Debug.LogWarning("ObjectiveFinisherCollect: TryPayCost failed: " + reason);
            return;
        }

        m_HasSubmitted = true;
    }
    public override ObjectiveFinisherType GetFinisherType()
    {
        return ObjectiveFinisherType.Collect;
    }
    public override ObjectiveFinisherState GetStatus()
    {
        return m_HasSubmitted ? ObjectiveFinisherState.WaitingSuccess : ObjectiveFinisherState.Running;
    }
    public override void OnFinished(ObjectiveFinisherState state)
    {
        base.OnFinished(state);
        //if (m_ObjectiveRuntime.m_Indicator)
        //{
        //    GameObject.Destroy(m_ObjectiveRuntime.m_Indicator);
        //}
    }
    public override void OnStarterTriggerEnter()
    {
        base.OnStarterTriggerEnter();
        GameObject prefab = PrefabManager.Instance.GetPrefab(PrefabGroup.Common, "Indicator");
        Debug.Assert(prefab != null, "ObjectiveFinisherActivate: Indicator prefab is missing!");
        GameObject Indicator = GameObject.Instantiate(prefab, transform.position, Quaternion.identity, transform);
        //m_ObjectiveRuntime.m_Indicator = Indicator.GetComponent<EntityIndicator>();
    }
    public override void ResetFinisher()
    {
        m_HasSubmitted = false;
    }
    public override void SetObjectiveRuntime(ObjectiveRuntime objectiveRuntime, MapChunk chunkToCreate)
    {
        base.SetObjectiveRuntime(objectiveRuntime, chunkToCreate);

    }

    //-----------------------------------
    // 把 ObjectiveData 的配置转为 Need 字典
    // m_ObjectiveTargetNames: guid 列表
    // m_IntValues: 对应需求数量；若不足则默认 1
    //-----------------------------------
    private void BuildNeedDict(ObjectiveData objData, Dictionary<string, int> outNeed)
    {
        outNeed.Clear();

        List<string> guids = objData.m_ObjectiveTargetNames;
        if (guids == null || guids.Count <= 0)
        {
            return;
        }

        List<int> counts = objData.m_IntValues;

        for (int i = 0; i < guids.Count; i++)
        {
            string guid = guids[i];
            if (string.IsNullOrEmpty(guid))
                continue;

            int needCount = 1;
            if (counts != null && i < counts.Count)
            {
                needCount = counts[i];
            }

            if (needCount <= 0)
                continue;

            int cur;
            outNeed.TryGetValue(guid, out cur);
            outNeed[guid] = cur + needCount; // 允许配置里重复 guid，自动累加
        }
    }
}
