using UnityEngine;

//---------------------------------
//  父子节点关系中忽略父节点的变换
//---------------------------------
public class IgnoreParentTransform : MonoBehaviour
{
    [SerializeField]
    public bool m_bIgnoreParentPos = false;
    [SerializeField]
    public bool m_bIgnoreParentRot = false;
    public Quaternion m_LastFrameRotate = Quaternion.identity;
    public Vector3 m_LastFramePos = Vector3.zero;

    void Start()
    {
        m_LastFrameRotate = transform.rotation;
        m_LastFramePos = transform.position;
    }
    /*
    void Update()
    {
        if(m_bIgnoreParentPos)
            transform.position = m_LastFramePos;
        if(m_bIgnoreParentRot)
            transform.rotation = m_LastFrameRotate;
    }
    */
    private void LateUpdate()
    {
        if (m_bIgnoreParentPos)
            transform.position = m_LastFramePos;
        if (m_bIgnoreParentRot)
            transform.rotation = m_LastFrameRotate;

    }
}