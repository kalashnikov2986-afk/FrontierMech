using UnityEngine;

//-----------------------------------
// 通过射击命中即可收集的物品。用于战斗中的即时奖励（如 Buff）。
//-----------------------------------
public class CollectableItemHitToCollect : CollectableItemBase
{
    [SerializeField]
    protected DamageTarget m_DamageTarget;

    protected override void Awake()
    {
        base.Awake();
        Debug.Assert(m_DamageTarget);
        if(m_DamageTarget)
            m_DamageTarget.m_OnDestroyImmdiateCB += OnDestroyCollectable;
    }
    protected void OnDestroy()
    {
        if (!Application.isPlaying)
            return;     // 退出 Play / 关场景时别再动 DOTween
        if (m_DamageTarget)
            m_DamageTarget.m_OnDestroyImmdiateCB -= OnDestroyCollectable;
    }
    protected override bool TryTrigger(UnitCore unit)
    {
        return true;
    }

    protected override void OnTrigger(UnitCore uc)
    {
        Collect(uc);
    }

    public void OnDestroyCollectable(UnitCore uc)
    {
        if (uc != null)
        {
            if (TryTrigger(uc))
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

    protected override void OnEnable()
    {
        base.OnEnable();
        if(m_DamageTarget)
        {
            m_DamageTarget.ResetDamageTarget(true);
        }
    }

    protected override void Collect(UnitCore unit)
    {
        base.Collect(unit);
        Recycle(0.5f);
    }
}
