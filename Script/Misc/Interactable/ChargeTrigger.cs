using UnityEngine;

//-----------------------------------
// ChargeHitTrigger
// - 专用于冲撞命中检测
// - 仅在 ChargeSystem 冲撞期间启用（Collider.enabled 或 GameObject.SetActive）
//-----------------------------------
public class ChargeTrigger : MonoBehaviour
{
    [SerializeField]
    private Collider m_TriggerCollider;

    private UnitCore m_UnitCore;
    private ChargeSystem m_ChargeSystem;

    private void Awake()
    {
        if (m_TriggerCollider == null)
        {
            m_TriggerCollider = GetComponent<Collider>();
        }

        if (m_TriggerCollider != null)
        {
            m_TriggerCollider.isTrigger = true;
            m_TriggerCollider.enabled = false; // 默认关闭
        }
    }

    //-----------------------------------
    // Bind
    //-----------------------------------
    public void Bind(UnitCore unitCore, ChargeSystem chargeSystem)
    {
        m_UnitCore = unitCore;
        m_ChargeSystem = chargeSystem;
    }

    //-----------------------------------
    // Enable / Disable
    //-----------------------------------
    public void SetEnabled(bool enabled)
    {
        if (m_TriggerCollider != null)
        {
            m_TriggerCollider.enabled = enabled;
        }
        else
        {
            gameObject.SetActive(enabled);
        }
    }

    //-----------------------------------
    // Trigger callbacks
    //-----------------------------------
    private void OnTriggerEnter(Collider other)
    {
        TryHit(other);
    }

    private void OnTriggerStay(Collider other)
    {
        // 高速位移可能漏 Enter，用 Stay 兜底更稳
        TryHit(other);
    }

    private void TryHit(Collider other)
    {
        if (m_ChargeSystem == null)
        {
            return;
        }

        // 只有冲撞中才处理，避免平时 Stay 频繁调用
        if (!m_ChargeSystem.IsCharging())
        {
            return;
        }

        m_ChargeSystem.TryCharge(other);
    }
}
