using UnityEngine;

public class WeaponRecoilCalculator : MonoBehaviour
{
    [HideInInspector]
    public UnitCore m_UnitCore;
    [HideInInspector]
    public float m_RecoilAmount = 8f; // How much the lines spread per shot
    [HideInInspector]
    public float m_RecoilSpeed = 80f; // Speed at which the recoil spreads
    [HideInInspector]
    public float m_ReturnSpeed = 80f; // Speed at which the lines return to original position
    [HideInInspector]
    public float m_MaxRecoilOffset = 50f; // Maximum spread limit

    private float m_CurrentRecoilOffset = 0f;
    private float m_CurrentDestRecoilOffset = 0f;
    private bool m_IsRecoiling = false;
    

    void Update()
    {
        if (m_IsRecoiling)
        {
            // Increase recoil offset (spreading the lines), but clamp to max recoil offset
            m_CurrentRecoilOffset = Mathf.MoveTowards(m_CurrentRecoilOffset, m_CurrentDestRecoilOffset, m_RecoilSpeed * Time.deltaTime);
            // Stop recoil when max recoil offset is reached
            if (m_CurrentRecoilOffset >= m_CurrentDestRecoilOffset)
            {
                StopRecoil();
            }
        }
        else
        {
            float recoilModify = m_UnitCore.GetBasicSystem().GetRecoilFactor();
            // Decrease recoil offset (bringing lines back to initial position)
            m_CurrentRecoilOffset = Mathf.MoveTowards(m_CurrentRecoilOffset, 0, m_ReturnSpeed * Time.deltaTime / recoilModify);
            m_CurrentDestRecoilOffset = m_CurrentRecoilOffset;
        }
    }

    public float GetCurrentRecoilOffset()
    {
        return m_CurrentRecoilOffset;
    }
    public float GetCurrentRecoilRate()
    {
        return m_CurrentRecoilOffset / m_MaxRecoilOffset;
    }
    public float GetInvertCurrentRecoilRate()
    {
        return 1.0f - m_CurrentRecoilOffset / m_MaxRecoilOffset;
    }
    public void TriggerRecoil()
    {
        m_IsRecoiling = true;
        float recoilModify = m_UnitCore.GetBasicSystem().GetRecoilFactor();
        m_CurrentDestRecoilOffset = Mathf.Min(m_CurrentDestRecoilOffset + m_RecoilAmount * recoilModify, m_MaxRecoilOffset * recoilModify);
    }

    public void StopRecoil()
    {
        m_IsRecoiling = false;
    }
}
