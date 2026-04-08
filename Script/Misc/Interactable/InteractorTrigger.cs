using System;
using System.Collections.Generic;
using UnityEngine;
public class InteractorTrigger : MonoBehaviour
{
    //[SerializeField] private float m_InteractionRange = 5f; // Maximum range for interaction
    private UnitCore m_UnitCore;
    private EntityBase m_CurrentInteractable;

    private void OnTriggerStay(Collider other)
    {
        EntityBase interactable = other.GetComponent<EntityBase>();
        if (m_UnitCore != null && interactable != null && interactable.IsInteractable() && interactable.gameObject != m_UnitCore.gameObject)
        {
            float distance = Vector3.Distance(transform.position, interactable.transform.position);

            //if (distance <= m_InteractionRange)
            {
                if(m_CurrentInteractable != interactable)
                {
                    if (m_CurrentInteractable == null ||
                        Vector3.Distance(transform.position, m_CurrentInteractable.transform.position) > distance)
                    {
                        if (m_CurrentInteractable != null)
                        {
                            m_CurrentInteractable.OnHoverInteract(false);
                        }
                        m_CurrentInteractable = interactable;
                        m_CurrentInteractable.OnHoverInteract(true);
                    }
                }
            }
        }
    }
    private void OnTriggerExit(Collider other)
    {
        EntityBase interactable = other.GetComponent<EntityBase>();
        if (interactable != null && interactable == m_CurrentInteractable)
        {
            // Reset current interactable if the closest object leaves
            if(m_CurrentInteractable != null)
            {
                m_CurrentInteractable.OnHoverInteract(false);
            }
            m_CurrentInteractable = null;
            
        }
    }
    private void Update()
    {
        if (m_CurrentInteractable == null || !m_CurrentInteractable.gameObject.activeSelf)
        {
            if (m_CurrentInteractable != null)
            {
                m_CurrentInteractable.OnHoverInteract(false);
            }
            m_CurrentInteractable = null;
        }
    }
    public EntityBase GetClosestInteractable()
    {
        return m_CurrentInteractable;
    }
    public void SetUnitCore(UnitCore unitCore)
    {
        m_UnitCore = unitCore;
    }
    public UnitCore GetUnitCore()
    {
        return m_UnitCore;
    }
}
