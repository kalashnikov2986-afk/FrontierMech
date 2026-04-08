using UnityEngine;

// 相机锚定背景：位置跟随相机（可选锁Y），旋转可冻结
public class CameraAnchoredBackground : MonoBehaviour
{
    public Transform m_Cam;
    [Range(0f, 1f)] public float m_FollowFactor = 1f; // 1=完全锚定
    public bool m_FreezeRotation = true;              // 不随相机旋转
    public bool m_LockY = true;                       // 锁定地平线高度
    public Vector3 m_Offset;                          // 细调偏移（例如后移一点）

    private Vector3 m_BGStart, m_CamStart;

    void Awake() { if (!m_Cam) m_Cam = Camera.main ? Camera.main.transform : null; }
    void Start()
    {
        m_BGStart = transform.position;
        m_CamStart = m_Cam ? m_Cam.position : Vector3.zero;
    }

    void LateUpdate()
    {
        if (!m_Cam) return;

        Vector3 delta = m_Cam.position - m_CamStart;
        if (m_LockY) delta.y = 0f;

        // 视差/锚定
        transform.position = m_BGStart + delta * m_FollowFactor + m_Offset;

        if (m_FreezeRotation)
        {
            // 保持原始朝向（或只跟随相机的 yaw 都行）
        }
        else
        {
            transform.rotation = m_Cam.rotation;
        }
    }
}
