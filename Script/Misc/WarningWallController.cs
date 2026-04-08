//-----------------------------------
// WarningWallController
// - 用于“警告墙”渲染控制，把玩家位置传给材质做动态效果
// - 做法：启动时取 MeshRenderer 实例材质并设定 Tiling，运行时持续写入玩家世界位置
//-----------------------------------
using UnityEngine;

public class WarningWallController : MonoBehaviour
{
    private MeshRenderer m_Renderer;
    private Material m_Material;

    //-----------------------------------
    // Start：缓存材质并初始化纹理 Tiling
    //-----------------------------------
    void Start()
    {
        m_Renderer = GetComponent<MeshRenderer>();

        if (m_Renderer && m_Renderer.material != null)
        {
            // 注意：material 会实例化一份副本，否则会改到共享材质
            m_Material = m_Renderer.material;

            // 按物体缩放计算 X 方向纹理平铺；0.16f 是写死的 Y 向平铺
            m_Material.SetVector("_Tiling",
                new Vector4(20.0f * transform.localScale.x / 100.0f, 0.16f, 0, 0));
        }
    }

    //-----------------------------------
    // Update：把玩家位置实时传给材质（用于 shader 推算距离/交互）
    //-----------------------------------
    void Update()
    {
        if (m_Material != null && LevelUnitManager.Instance.GetCurrentControl() && LevelUnitManager.Instance.GetCurrentControl().transform != null)
        {
            m_Material.SetVector("_PlayerPos", LevelUnitManager.Instance.GetCurrentControl().transform.position + new Vector3(0, 5.0f, 0));
        }
    }
}
