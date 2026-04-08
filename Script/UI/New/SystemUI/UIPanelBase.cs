using UnityEngine;

public class UIPanelBase : MonoBehaviour
{
    [SerializeField]
    protected GenericPanelBase m_GenericPanel;
    protected virtual void Reset()
    {
        m_GenericPanel = GetComponent<GenericPanelBase>();
    }

#if UNITY_EDITOR
    protected virtual void OnValidate()
    {
        if (m_GenericPanel == null)
        {
            m_GenericPanel = GetComponent<GenericPanelBase>();
        }
    }
#endif
}
