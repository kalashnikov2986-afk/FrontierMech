using UnityEngine;

//-----------------------------------
// TransformLogger
// - 目的：对Transform.position的读取/写入进行简单封装，并在设置时输出日志
// - 做法：Awake缓存Transform；通过属性Position读写并打印
//-----------------------------------
public class TransformLogger : MonoBehaviour
{
    private Transform _transform;

    //-----------------------------------
    // Awake：缓存本对象的Transform
    //-----------------------------------
    private void Awake()
    {
        _transform = GetComponent<Transform>();
    }

    //-----------------------------------
    // Position：读/写位置；写入时打印日志
    //-----------------------------------
    public Vector3 Position
    {
        get => _transform.position;
        set
        {
            Debug.Log($"Setting position to {value}");
            _transform.position = value;
        }
    }
}
