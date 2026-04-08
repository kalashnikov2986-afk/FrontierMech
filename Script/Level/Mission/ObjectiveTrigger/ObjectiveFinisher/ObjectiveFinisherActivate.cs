using UnityEngine;

public class ObjectiveFinisherActivate : ObjectiveFinisherBase
{
    private bool m_HasTriggered = false;
    [SerializeField]
    private EntityInteractable m_EntityInteractable;
    protected override void Awake()
    {
        base.Awake();
        m_EntityInteractable.m_InteractCB += DoActive;
    }
    public void DoActive(UnitCore uc)
    {
        if (m_HasTriggered) 
            return;
        m_HasTriggered = true;
    }

    public override ObjectiveFinisherType GetFinisherType()
    {
        return ObjectiveFinisherType.Activate;
    }

    public override ObjectiveFinisherState GetStatus()
    {
        return m_HasTriggered ? ObjectiveFinisherState.WaitingSuccess : ObjectiveFinisherState.Running;
    }

    public override void OnFinished(ObjectiveFinisherState state)
    {
        base.OnFinished(state);
        //if(m_ObjectiveRuntime.m_Indicator)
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
        m_HasTriggered = false;
    }

    public override void SetObjectiveRuntime(ObjectiveRuntime objectiveRuntime, MapChunk chunkToCreate)
    {
        base.SetObjectiveRuntime(objectiveRuntime, chunkToCreate);
       
    }
}
