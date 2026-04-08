//-----------------------------------
// AlignWithParentVelocity
// - ������ forward ʼ�ն��븸������˶����򣨳�����ֵ�Ŷ��룩
// - ��;����β����ͷ��ָʾ������ƶ�����ת��
//-----------------------------------
using UnityEngine;

public class AlignWithParentVelocity : MonoBehaviour
{
    public Rigidbody parentRigidbody;       // ��Ҫ����ĸ���
    public float velocityThreshold = 0.1f;  // ��С�ٶ���ֵ����ֹ������

    //-----------------------------------
    // Update�����ٶȳ�����ֵʱ�����뷽��
    //-----------------------------------
    void Update()
    {
        if (parentRigidbody.linearVelocity.magnitude > velocityThreshold)
        {
            transform.forward = parentRigidbody.linearVelocity.normalized;
        }
    }
}
