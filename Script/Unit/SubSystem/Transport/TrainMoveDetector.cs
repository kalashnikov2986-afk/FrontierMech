using System.Collections.Generic;
using UnityEngine;

//-----------------------------------
// TrainMoveDetector
//-----------------------------------
[DisallowMultipleComponent]
[RequireComponent(typeof(Collider))]
[RequireComponent(typeof(Rigidbody))]
public class TrainMoveDetector : MonoBehaviour
{
    [Header("Filter")]
    [SerializeField] private int m_UnitLayerIndex = GameConstants.UnitALayerIndex;
    [SerializeField] private bool m_OnlyWanderMech = true;

    [Header("Debug")]
    [SerializeField] private bool m_DebugLog = false;

    private readonly Dictionary<UnitCore, int> m_UnitEnterCount = new Dictionary<UnitCore, int>();

    private Collider m_TriggerCollider;
    private Rigidbody m_Rigidbody;

    private void Awake()
    {
        if (m_UnitLayerIndex < 0)
        {
            m_UnitLayerIndex = GameConstants.UnitALayerIndex;
        }

        m_TriggerCollider = GetComponent<Collider>();
        if (m_TriggerCollider != null && !m_TriggerCollider.isTrigger)
        {
            m_TriggerCollider.isTrigger = true;
        }

        m_Rigidbody = GetComponent<Rigidbody>();
        if (m_Rigidbody != null)
        {
            m_Rigidbody.isKinematic = true;
            m_Rigidbody.useGravity = false;
        }
    }

    private void OnEnable()
    {
        m_UnitEnterCount.Clear();
    }

    private void OnDisable()
    {
        m_UnitEnterCount.Clear();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsValidUnitCollider(other, out UnitCore uc))
        {
            return;
        }

        if (m_OnlyWanderMech && !IsWanderMech(uc))
        {
            return;
        }

        int cnt;
        if (!m_UnitEnterCount.TryGetValue(uc, out cnt))
        {
            m_UnitEnterCount[uc] = 1;
        }
        else
        {
            m_UnitEnterCount[uc] = cnt + 1;
        }

        if (m_DebugLog)
        {
            Debug.Log("[TrainMoveDetector] Enter: " + uc.name + " cnt=" + m_UnitEnterCount[uc]);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (!IsValidUnitCollider(other, out UnitCore uc))
        {
            return;
        }

        if (m_OnlyWanderMech && !IsWanderMech(uc))
        {
            return;
        }

        int cnt;
        if (!m_UnitEnterCount.TryGetValue(uc, out cnt))
        {
            return;
        }

        cnt = Mathf.Max(0, cnt - 1);

        if (cnt == 0)
        {
            m_UnitEnterCount.Remove(uc);
        }
        else
        {
            m_UnitEnterCount[uc] = cnt;
        }

        if (m_DebugLog)
        {
            Debug.Log("[TrainMoveDetector] Exit: " + uc.name + " cnt=" + cnt);
        }
    }

    public bool IsWanderMechInArea()
    {
        UnitCore wander = GetWanderMech();
        if (wander == null)
        {
            return false;
        }

        int cnt;
        return m_UnitEnterCount.TryGetValue(wander, out cnt) && cnt > 0;
    }

    private UnitCore GetWanderMech()
    {
        if (LevelUnitManager.Instance == null)
        {
            return null;
        }

        return LevelUnitManager.Instance.GetWanderMech();
    }

    private bool IsWanderMech(UnitCore uc)
    {
        UnitCore wander = GetWanderMech();
        return wander != null && uc == wander;
    }

    private bool IsValidUnitCollider(Collider other, out UnitCore uc)
    {
        uc = null;

        if (other == null)
        {
            return false;
        }

        if (other.gameObject.layer != m_UnitLayerIndex)
        {
            return false;
        }

        uc = other.GetComponentInParent<UnitCore>();
        if (uc == null)
        {
            return false;
        }

        return true;
    }
}