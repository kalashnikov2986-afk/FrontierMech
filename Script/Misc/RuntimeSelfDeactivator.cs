using UnityEngine;

//-----------------------------------
// 运行时禁用自身，编辑器下恢复
//-----------------------------------
public class RuntimeSelfDeactivator : MonoBehaviour
{
    private void OnEnable()
    {
        if (Application.isPlaying)
        {
            // 运行时：禁用自己（连带所有子节点）
            gameObject.SetActive(false);
        }
    }
}
