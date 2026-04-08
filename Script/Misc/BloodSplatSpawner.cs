using UnityEngine;
using UnityEngine.Rendering.Universal;
//-----------------------------------
//Decal 血迹淡入淡出
//-----------------------------------
public class BloodSplatSpawner : MonoBehaviour
{
    private static readonly int s_AlphaID = Shader.PropertyToID("_Alpha");

    [Header("Decal")]
    public DecalProjector m_BloodDecalProjector;  // 若为空，会在 Awake 自动 GetComponent<DecalProjector>()

    [Header("Fade Timing")]
    public float m_FadeIn = 0.15f;   // 快速淡入秒数
    public float m_FadeOut = 5.0f;   // 慢速淡出秒数
    public bool m_AutoDestroy = true; // 淡出完后是否销毁该物体

    //-----------------------------------
    // Runtime
    //-----------------------------------
    private Material m_DecalMaterialInstance;
    private float m_BaseAlpha = 1f;  // 材质初始 _Alpha（允许在材质里设 <1 上限）
    private float m_CurTime = 0f;    // 从启用开始计时
    private float m_TotalLife = 0f;  // m_FadeIn + m_FadeOut
    [SerializeField] private float m_MaxAlpha = 1.0f;
    private void Awake()
    {
        if (m_BloodDecalProjector == null)
            m_BloodDecalProjector = GetComponent<DecalProjector>();

        if (m_BloodDecalProjector != null && m_BloodDecalProjector.material != null)
        {
            // 克隆材质，避免影响 sharedMaterial
            m_DecalMaterialInstance = Instantiate(m_BloodDecalProjector.material);
            m_BloodDecalProjector.material = m_DecalMaterialInstance;

            if (m_DecalMaterialInstance.HasProperty(s_AlphaID))
            {
                m_BaseAlpha = m_DecalMaterialInstance.GetFloat(s_AlphaID);
                // 起步为 0：快速淡入
                m_DecalMaterialInstance.SetFloat(s_AlphaID, 0f);
            }
        }

        m_TotalLife = Mathf.Max(0.0001f, m_FadeIn) + Mathf.Max(0.0001f, m_FadeOut);
    }

    private void OnEnable()
    {
        // 重新启用时重置
        m_CurTime = 0f;
        if (m_DecalMaterialInstance != null && m_DecalMaterialInstance.HasProperty(s_AlphaID))
            m_DecalMaterialInstance.SetFloat(s_AlphaID, 0f);
    }

    private void Update()
    {
        if (m_DecalMaterialInstance == null || !m_DecalMaterialInstance.HasProperty(s_AlphaID))
            return;

        m_CurTime += Time.deltaTime;

        // 计算当前 alpha：前段快速 0→1，后段缓慢 1→0
        float alpha01 = 1f;

        if (m_CurTime <= m_FadeIn)
        {
            // 快速淡入（线性 0→1）
            float tIn = Mathf.Clamp01(m_CurTime / Mathf.Max(0.0001f, m_FadeIn));
            alpha01 = tIn * m_MaxAlpha;
        }
        else
        {
            // 慢速淡出（线性 1→0）
            float tOut = (m_CurTime - m_FadeIn) / Mathf.Max(0.0001f, m_FadeOut); // 0→1
            alpha01 = Mathf.Clamp01(1f - tOut) * m_MaxAlpha;
        }

        // 只改 "_Alpha"，并受初始上限 m_BaseAlpha 约束
        m_DecalMaterialInstance.SetFloat(s_AlphaID, alpha01 * m_BaseAlpha);
    }

    //-----------------------------------
    // 可选：外部复用时，手动重启计时（再次淡入→淡出）
    //-----------------------------------
    public void Restart()
    {
        m_CurTime = 0f;
        if (m_DecalMaterialInstance != null && m_DecalMaterialInstance.HasProperty(s_AlphaID))
            m_DecalMaterialInstance.SetFloat(s_AlphaID, 0f);
        enabled = true;
    }
}
