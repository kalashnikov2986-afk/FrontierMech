//-----------------------------------
// EditorOnlyRenderer
// - 用于在运行时禁用本物体及子节点的 Renderer（仅在编辑器中显示）
// - 做法：Awake/OnEnable 时统一关闭 Renderer.enabled
//-----------------------------------
using UnityEngine;

public class EditorOnlyRenderer : MonoBehaviour
{
    private Renderer[] renderers;

    //-----------------------------------
    // Awake：收集所有子级 Renderer 并禁用
    //-----------------------------------
    void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>();
        UpdateRenderers();
    }

    //-----------------------------------
    // OnEnable：重新禁用 Renderer
    //-----------------------------------
    void OnEnable()
    {
        UpdateRenderers();
    }

    //-----------------------------------
    // UpdateRenderers：统一关闭渲染
    //-----------------------------------
    void UpdateRenderers()
    {
        SetRenderersActive(false);
    }

    //-----------------------------------
    // SetRenderersActive：批量开关 Renderer
    //-----------------------------------
    void SetRenderersActive(bool state)
    {
        foreach (Renderer renderer in renderers)
        {
            renderer.enabled = state;
        }
    }
}
