using System.Collections;
using UnityEngine;

//-----------------------------------
// 被玩家触碰后立即“散开”的收集物体
//-----------------------------------
public class CollectableItemShatter : CollectableItemBase
{
    [SerializeField] protected ShatterStone.OreNode m_OreNode;
    [SerializeField] protected float m_DelayCollectScatter = 0.5f;

    //-----------------------------------
    // Seeder Runtime Binding
    //-----------------------------------
    private CrystalSeeder m_OwnerSeeder;
    private int m_RecordIndex = -1;
    private GenericObjectHandle m_RuntimeHandle;

    public void BindSeederRuntime(CrystalSeeder ownerSeeder, int recordIndex, GenericObjectHandle runtimeHandle)
    {
        m_OwnerSeeder = ownerSeeder;
        m_RecordIndex = recordIndex;
        m_RuntimeHandle = runtimeHandle;
    }

    public void ClearSeederRuntime()
    {
        m_OwnerSeeder = null;
        m_RecordIndex = -1;
        m_RuntimeHandle = null;
    }

    protected override bool TryTrigger(UnitCore unit)
    {
        return true;
    }

    protected override void OnTrigger(UnitCore uc)
    {
        if (m_OwnerSeeder != null)
        {
            m_OwnerSeeder.NotifyCrystalCollected(m_RecordIndex, m_RuntimeHandle);
            ClearSeederRuntime();
        }

        if (m_OreNode != null)
        {
            m_OreNode.m_DelayCollect = m_DelayCollectScatter;
            m_OreNode.Interact(1);
        }

        StartCoroutine(DelayCollect(m_DelayCollectScatter, uc));
        Recycle(m_DelayCollectScatter + 0.2f);
    }

    protected override void OnEnable()
    {
        base.OnEnable();

        if (m_OreNode != null)
        {
            m_OreNode.ResetNode(0);
        }

        ClearSeederRuntime();
    }

    private IEnumerator DelayCollect(float time, UnitCore unit)
    {
        yield return new WaitForSeconds(time);
        Collect(unit);
    }
}