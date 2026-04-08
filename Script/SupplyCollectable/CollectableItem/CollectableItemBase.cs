using System;
using System.Collections;
using UnityEngine;

//-----------------------------------
// 所有可收集物体的基类。只负责触发、延迟收集、回收，不包含飞行动画逻辑。
// 此类不具备完整收集功能
//------------------------------------
public abstract class CollectableItemBase : EntityBase
{
    [SerializeField]
    protected GenericObjectHandle m_Handle;

    [Header("掉落奖励")]
    [SerializeField]
    [RewardGroupKey]
    
    public string m_RewardGroupGuid;

    // 物资ID，通过物资ID从SupplyDataAsset中获得获取实际资源
    [SerializeField] protected string m_SupplyID;
    [SerializeField] protected GenericObjectHandle m_GenericObjId;

    [SerializeField] protected FeedbackPlayer m_SpawnFeedback;
    [SerializeField] protected FeedbackPlayer m_TriggerFeedback;
    [SerializeField] protected FeedbackPlayer m_CollectFeedback;

    protected bool m_bCollectedTrigger = false;                 // 是否已触发收集
    protected RewardCollector m_CurrentCollector = null;

    [SerializeField] protected float m_DelayToCollect = 0.5f;   // 拾取延迟
    private float m_CurDelayToCollectTimer = 0f;                // 当前拾取延迟

    private event Action<CollectableItemBase> m_OnCollectedCallback;    // 收集回调

    protected override void Awake()
    {
        base.Awake();
        m_Capability = EntityCapability.Grid;
    }

    public override int GetUsageID()
    {
        return (int)GameConstants.EntityGameUsage.CollectableItem;
    }
    protected override void OnEnable()
    {
        base.OnEnable();
        m_CurrentCollector = null;
        m_bCollectedTrigger = false;
        m_CurDelayToCollectTimer = 0f;
        m_SpawnFeedback?.PlayFeedback(new FeedbackParam());
        m_OnCollectedCallback = null; // 保证重用时清空
    }

    public void SetSupplyID(string supplyID)
    {
        m_SupplyID = supplyID;
    }
    public void SetOnCollectedCallback(Action<CollectableItemBase> callback)
    {
        m_OnCollectedCallback = callback;
    }

    private void OnTriggerEnter(Collider other)
    {
        if(!m_bCollectedTrigger && m_CurrentCollector == null)
        {
            RewardCollector rc = other.GetComponent<RewardCollector>();
            if (rc != null && rc.CanCollect(this))  // 加入判断
            {
                m_CurrentCollector = rc;
                m_CurDelayToCollectTimer = 0f;
            }
        }
    }
    private void OnTriggerExit(Collider other)
    {
        RewardCollector rc = other.GetComponent<RewardCollector>();
        if (rc != null && rc == m_CurrentCollector)
        {
            m_CurrentCollector = null;
            m_CurDelayToCollectTimer = 0f;
        }
    }

    protected override void Update()
    {
        base.Update();
        if (!m_bCollectedTrigger && m_CurrentCollector != null)
        {
            m_CurDelayToCollectTimer += Time.deltaTime;
            if (m_CurDelayToCollectTimer > m_DelayToCollect)
            {
                UnitCore uc = m_CurrentCollector.m_UnitCore;
                if (uc.GetBasicSystem().CanInteract() && TryTrigger(uc))
                {
                    OnTrigger(uc);
                    m_TriggerFeedback?.PlayFeedback(new FeedbackParam()
                    {
                        m_bIsPlayerControl = uc.GetBasicSystem().IsControlledByPlayer()
                    });
                    m_bCollectedTrigger = true;
                }
            }
        }
    }

    protected abstract bool TryTrigger(UnitCore unit);
    protected virtual void Collect(UnitCore unit)
    {
        m_CollectFeedback?.PlayFeedback(new FeedbackParam()
        {
            m_bIsPlayerControl = unit.GetBasicSystem().IsControlledByPlayer()
        });
        //LevelCombatLevelManager.Instance.m_LevelCombatReward.GetSupply(m_SupplyID);

        //UnitCore unit = LevelUnitManager.Instance.GetCurrentControl();

        GlobalGameRewardManager rewardMgr = GlobalGameManager.Instance.m_GlobalGameRewardManager;
        int mailId;
        TransferBundle grantedReward;
        bool ok = rewardMgr.TryGrantRewardGroupByGuid(
            m_RewardGroupGuid,
            false,
            out mailId,
            out grantedReward);

        if (!ok)
        {
            Debug.LogWarning("[KillReward] Grant failed. guid=" + m_RewardGroupGuid);
            return;
        }
        //else if(unit == m_UnitCore)
        {
            if (grantedReward.m_Items.Count > 0)
            {
                LevelUIManager.Instance.m_CommonUI.m_CombatFeedPanel.PushItem();
            }
            else if (grantedReward.m_Currency.m_RareCredits != 0)
            {
                LevelUIManager.Instance.m_CommonUI.m_CombatFeedPanel.PushRareCredits(grantedReward.m_Currency.m_RareCredits);
            }
            else if (grantedReward.m_Currency.m_Credits != 0)
            {
                LevelUIManager.Instance.m_CommonUI.m_CombatFeedPanel.PushCredits(grantedReward.m_Currency.m_Credits);
            }

            Debug.Log("[KillReward] Grant success. guid=" + m_RewardGroupGuid);
        }

        m_CurrentCollector = null;
        m_OnCollectedCallback?.Invoke(this);
        m_OnCollectedCallback = null;
    }
    protected void Recycle(float time = 0)
    {
        if(time <= 0)
        {
            GenericPoolingManager.Instance.RecycleItem(m_Handle);
            transform.position = Vector3.zero;
        }
        else
        {
            StartCoroutine(DelayRecycle(time));
        }
    }
    private IEnumerator DelayRecycle(float time)
    {
        yield return new WaitForSeconds(time);
        GenericPoolingManager.Instance.RecycleItem(m_Handle);
        transform.position = Vector3.zero;
    }
    protected virtual void OnTrigger(UnitCore uc) { }
}
