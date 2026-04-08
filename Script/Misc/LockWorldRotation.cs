//-----------------------------------
// LockWorldRotation
// - 锁定物体的世界旋转，使其不被外界改变（物理/父物体/脚本都无效）
// - 做法：启动时记录初始rotation，LateUpdate每帧还原
//-----------------------------------
using UnityEngine;

public class LockWorldRotation : MonoBehaviour
{
    private Quaternion m_InitialWorldRotation;

    //-----------------------------------
    // Start：记录初始世界旋转
    //-----------------------------------
    void Start()
    {
        m_InitialWorldRotation = transform.rotation;
    }

    //-----------------------------------
    // LateUpdate：在所有改变之后恢复旋转
    //-----------------------------------
    void LateUpdate()
    {
        transform.rotation = m_InitialWorldRotation;
    }
}
