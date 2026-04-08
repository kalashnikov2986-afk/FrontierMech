using UnityEngine;
using UnityEngine.Rendering.Universal;

public class AttackRangeDecal : MonoBehaviour
{
    [Header("圆环外半径")]
    public float m_Radius = 2f;

    // 确保与 Shader 中的属性名一致，如 Shader Graph 里的属性叫 _Radius
    private static readonly int RadiusID = Shader.PropertyToID("_Radius");

    public DecalProjector decalProjector; // 本物体上的 Decal Projector
    private Material matInstance;          // 实例化后的材质

    private void Awake()
    {
        // 获取同 GameObject（或父/子）上的 DecalProjector 组件

        // 实例化材质，避免多个 Decal 共享同一材质时互相干扰
        if (decalProjector.material != null)
        {
            decalProjector.material = Instantiate(decalProjector.material);
            matInstance = decalProjector.material;
        }
    }

    public void SetRadius(float radius)
    {
        m_Radius = radius;
        // 每帧更新材质中的 _Radius 值
        if (matInstance != null)
        {
            matInstance.SetFloat(RadiusID, m_Radius);
        }
    }
}