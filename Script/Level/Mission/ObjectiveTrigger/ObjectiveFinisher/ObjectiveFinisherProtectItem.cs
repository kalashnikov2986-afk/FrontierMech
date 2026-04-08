using System.Collections.Generic;
using UnityEngine;
public class ObjectiveFinisherProtectItem : ObjectiveFinisherBase
{
    public DamageTarget m_DamageTarget;
    private bool m_bDead = false;
    private void OnDestroy()
    {
        ResetFinisher();
    }

    private void OnDamageDestroyed()
    {
        m_bDead = true;
    }
    public override void OnFinished(ObjectiveFinisherState state)
    {
        base.OnFinished(state);
    }
    public override ObjectiveFinisherType GetFinisherType()
    {
        return ObjectiveFinisherType.ProtectItem;
    }

    public override ObjectiveFinisherState GetStatus()
    {
        if(m_DamageTarget != null && m_bDead == false)
        {
            return ObjectiveFinisherState.WaitingSuccess;
        }
        return ObjectiveFinisherState.Running;
    }

    public override void ResetFinisher()
    {
        m_bDead = false;
        if (m_DamageTarget != null)
            m_DamageTarget.m_OnDestroyEvents.RemoveListener(OnDamageDestroyed);
    }
    public override void SetObjectiveRuntime(ObjectiveRuntime objectiveRuntime, MapChunk chunkToCreate)
    {
        base.SetObjectiveRuntime(objectiveRuntime, chunkToCreate);
        GameObject obj = GameObject.Instantiate(objectiveRuntime.GetObjectiveData().m_Prefab, transform.position, Quaternion.identity, chunkToCreate.transform);
        m_DamageTarget = obj.GetComponentInChildren<DamageTarget>();
        m_DamageTarget.m_OnDestroyEvents.AddListener(OnDamageDestroyed);
    }
    public override void OnStarterTriggerEnter()
    {
        base.OnStarterTriggerEnter();
    }
}
