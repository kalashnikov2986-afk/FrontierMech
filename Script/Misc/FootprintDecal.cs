//-----------------------------------
// FootprintDecal
// - 在 Decal 上生成实例材质并驱动 Alpha 渐隐
// - 支持对齐到地面方向
//-----------------------------------
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class FootprintDecal : MonoBehaviour
{
    private static readonly int s_AlphaID = Shader.PropertyToID("_Alpha");

    private float m_BaseAlpha = 1f;       // 初始 Alpha 上限
    private float m_InvFadeTime = 0f;     // 1 / m_FadeTime（避免每帧除法）

    [SerializeField] private DecalProjector m_Decal;
    [SerializeField] private float m_FadeTime = 5.0f;

    private float m_FadeTimer = 0;
    private Material m_DecalMaterialInstance;

    //-----------------------------------
    // Awake：克隆材质实例，避免改到共享材质
    //-----------------------------------
    private void Awake()
    {
        m_DecalMaterialInstance = Instantiate(m_Decal.material);
        m_Decal.material = m_DecalMaterialInstance;

        if (m_DecalMaterialInstance.HasProperty(s_AlphaID))
            m_BaseAlpha = 1f;
    }

    //-----------------------------------
    // OnEnable：重置计时并设置初始 Alpha
    //-----------------------------------
    private void OnEnable()
    {
        m_FadeTimer = m_FadeTime;
        m_InvFadeTime = (m_FadeTime > 0f) ? 1f / m_FadeTime : 0f;

        if (m_DecalMaterialInstance != null && m_DecalMaterialInstance.HasProperty(s_AlphaID))
            m_DecalMaterialInstance.SetFloat(s_AlphaID, m_BaseAlpha);
    }

    //-----------------------------------
    // Update：按剩余时间线性衰减 Alpha
    //-----------------------------------
    private void Update()
    {
        m_FadeTimer -= Time.deltaTime;
        float t = (m_InvFadeTime > 0f) ? m_FadeTimer * m_InvFadeTime : 0f;
        float alpha = Mathf.Clamp01(t) * m_BaseAlpha;
        m_DecalMaterialInstance.SetFloat(s_AlphaID, alpha);
    }

    //-----------------------------------
    // AlignObjectToGround：将当前朝向投影并重新对齐到水平面
    //-----------------------------------
    public void AlignObjectToGround()
    {
        Vector3 originalUp = transform.up;
        Vector3 projectedForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
        if (projectedForward.magnitude < 0.001f)
            projectedForward = transform.forward;

        transform.rotation = Quaternion.LookRotation(projectedForward, Vector3.up);
        Vector3 right = Vector3.Cross(originalUp, transform.forward);
        transform.rotation = Quaternion.LookRotation(transform.forward, Vector3.Cross(transform.forward, right));
    }
}
