//-----------------------------------
// AutoRecycleAfterTime
//-----------------------------------
using FluffyUnderware.DevTools.Extensions;
using UnityEngine;

public class GenericHandleAutoRecycleAfterTime : MonoBehaviour
{
    private GenericObjectHandle m_Handle;
    private float m_Timer;
    private bool m_Running;

    public void Begin(GenericObjectHandle handle, float t)
    {
        m_Handle = handle;
        m_Timer = Mathf.Max(0.01f, t);
        m_Running = true;
    }

    private void Update()
    {
        if (!m_Running) return;
        m_Timer -= Time.deltaTime;
        if (m_Timer <= 0f)
        {
            m_Running = false;
            if (m_Handle != null)
                GenericPoolingManager.Instance.RecycleItem(m_Handle);
        }
    }
    private void OnDisable()
    {
        GameObject.Destroy(this);
    }
}