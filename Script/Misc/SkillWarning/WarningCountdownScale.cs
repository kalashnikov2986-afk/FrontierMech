using UnityEngine;

//-----------------------------------
// WarningCountdownScale
// - 功能：
//   1. 挂在预警FX根节点上
//   2. 让一个子物体（billboard圈）按倒计时从源缩放插值到目标缩放
//   3. 可选：始终朝向相机
//-----------------------------------
public class WarningCountdownScale : MonoBehaviour
{
    [SerializeField] private Transform m_CountdownRing;
    [SerializeField] private bool m_BillboardToCamera = true;

    private float m_Duration = 1.0f;
    private float m_Timer = 0.0f;

    private Vector3 m_FromScale = Vector3.one;
    private Vector3 m_ToScale = Vector3.zero;

    private Camera m_MainCamera;

    private void Awake()
    {
        if (m_CountdownRing == null)
        {
            m_CountdownRing = transform;
        }

        m_MainCamera = Camera.main;
    }

    private void OnEnable()
    {
        m_Timer = m_Duration;

        if (m_CountdownRing != null)
        {
            m_CountdownRing.localScale = m_FromScale;
        }
    }

    //-----------------------------------
    // SetWarning
    // - duration  : 倒计时时长
    // - fromScale : 起始缩放
    // - toScale   : 结束缩放
    //-----------------------------------
    public void SetWarning(float duration, float fromScale, float toScale)
    {
        m_Duration = Mathf.Max(0.05f, duration);
        m_Timer = m_Duration;

        m_FromScale = Vector3.one * fromScale;
        m_ToScale = Vector3.one * toScale;

        if (m_CountdownRing != null)
        {
            m_CountdownRing.localScale = m_FromScale;
        }
    }

    private void Update()
    {
        if (m_CountdownRing == null)
        {
            return;
        }

        if (m_BillboardToCamera)
        {
            UpdateBillboard();
        }

        m_Timer -= Time.deltaTime;

        float t = 0.0f;
        if (m_Duration > 0.0f)
        {
            t = 1.0f - Mathf.Clamp01(m_Timer / m_Duration);
        }

        m_CountdownRing.localScale = Vector3.Lerp(m_FromScale, m_ToScale, t);

        if (m_Timer <= 0.0f)
        {
            m_CountdownRing.localScale = m_ToScale;
            //gameObject.SetActive(false);
        }
    }

    private void UpdateBillboard()
    {
        if (m_MainCamera == null)
        {
            m_MainCamera = Camera.main;
            if (m_MainCamera == null)
            {
                return;
            }
        }

        Vector3 camForward = m_MainCamera.transform.forward;
        if (camForward.sqrMagnitude <= 0.0001f)
        {
            return;
        }

        m_CountdownRing.rotation = Quaternion.LookRotation(camForward, Vector3.up);
    }
}