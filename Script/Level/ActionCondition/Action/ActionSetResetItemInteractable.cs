using UnityEngine;

//-----------------------------------
// ActionSetResetItemInteractable
// 设置或重置交互物状态
//-----------------------------------
public class ActionSetResetItemInteractable : ActionBase
{
    public EntityInteractable m_ItemInteractable;
    public bool m_bSet;

    public override void StartExecute(ConditionBase condition)
    {
        if (m_ItemInteractable != null)
        {
            if (m_bSet) m_ItemInteractable.ManuallySetInteract();
            else m_ItemInteractable.ResetInteract();
        }
    }

    public override bool IsComplete() { return true; }
    public override void UpdateExecute() { }
    public override void EndExecute() { }
}
