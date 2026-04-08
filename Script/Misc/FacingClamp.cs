using UnityEngine;
//-----------------------------------
// Ðý×ªÏÞÖÆ
//-----------------------------------
public class FacingClamp : MonoBehaviour
{
    [SerializeField]
    private bool m_ClampYaw = false;
    [SerializeField]
    protected float m_YawMin = -180.0f;
    [SerializeField]
    protected float m_YawMax = 180.0f;
    [SerializeField]
    private bool m_ClampPitch = false;
    [SerializeField]
    protected float m_PitchMin = -75.0f;
    [SerializeField]
    protected float m_PitchMax = 75.0f;

    void LateUpdate()
    {
        Vector3 currentRotation = transform.localEulerAngles;
        if (currentRotation.x > 180) currentRotation.x -= 360;
        if (currentRotation.y > 180) currentRotation.y -= 360;
        if(m_ClampYaw)
            currentRotation.y = Mathf.Clamp(currentRotation.y, m_YawMin, m_YawMax);

        if(m_ClampPitch)
            currentRotation.x = Mathf.Clamp(currentRotation.x, m_PitchMin, m_PitchMax);
        transform.localRotation = Quaternion.Euler(currentRotation);
    }
}
