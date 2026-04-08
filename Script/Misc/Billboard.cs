//-----------------------------------
// Billboard
// - 使物体始终朝向相机（仅水平面朝向，保持自身竖直）
// - 做法：LateUpdate 中 LookAt 相机位置并锁定 Y
//-----------------------------------
using UnityEngine;

public class Billboard : MonoBehaviour
{
    private Camera mainCamera;

    //-----------------------------------
    // Start：缓存主相机引用
    //-----------------------------------
    void Start()
    {
        mainCamera = Camera.main;
    }

    //-----------------------------------
    // LateUpdate：朝向相机（仅水平旋转）
    //-----------------------------------
    void LateUpdate()
    {
        Vector3 targetPosition = mainCamera.transform.position;
        targetPosition.y = transform.position.y;
        transform.LookAt(targetPosition);
    }
}
