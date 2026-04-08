using UnityEngine;

//-----------------------------------
// ConditionInteract
// 与目标交互完成时触发
//-----------------------------------
public class ConditionInteract : ConditionBase
{
    private EntityInteractable m_Interactable;
    private bool m_bInteracted = false; 

    private void Start()
    {
        m_Interactable.m_InteractCB += M_Interactable_m_ActionCB;
    }
    private void OnDestroy()
    {
        m_Interactable.m_InteractCB -= M_Interactable_m_ActionCB;
    }

    private void M_Interactable_m_ActionCB(UnitCore uc)
    {
        m_bInteracted = true;
        
    }
    public override void ResetCondition()
    {
        m_bInteracted = false;
    }
    protected override void ConditionUpdate() { }

    protected override bool InternalCheckCondition()
    {
        return m_bInteracted;
    }
}
