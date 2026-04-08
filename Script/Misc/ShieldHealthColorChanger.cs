//-----------------------------------
// ShieldHealthColorChanger
// - 按血量比例混合两种颜色，用于护盾粒子与网格渲染
// - 做法：读取血量→Lerp(低血色,满血色)→
//         粒子 main.startColor；网格用 MPB 写 _Color（不实例化材质）
//-----------------------------------
using UnityEngine;

[RequireComponent(typeof(DamageTarget))]
public class ShieldHealthColorChanger : MonoBehaviour
{
    [Header("Targets")]
    [SerializeField] private ParticleSystem m_ShieldParticleSystem;
    [SerializeField] private MeshRenderer m_ShieldMeshRenderer;

    [Header("Colors (HDR scale)")]
    [SerializeField] private Color m_FullHealthColor = Color.white;
    [SerializeField] private float m_FullHealthColorHDR = 1.0f;
    [SerializeField] private Color m_ZeroHealthColor = Color.red;
    [SerializeField] private float m_ZeroHealthColorHDR = 1.0f;

    private DamageTarget m_DamageTarget;

    // 用 MPB 避免实例化材质
    private MaterialPropertyBlock m_Mpb;
    private static readonly int s_ColorID = Shader.PropertyToID("_Color");

    //-----------------------------------
    // Start：缓存组件与 MPB（不克隆材质）
    //-----------------------------------
    private void Start()
    {
        m_DamageTarget = GetComponent<DamageTarget>();

        if (m_ShieldMeshRenderer != null)
            m_Mpb = new MaterialPropertyBlock();

        // 若之前曾实例化材质，可移除；使用 MPB 即可：
        // 不再：m_ShieldMeshRenderer.material = new Material(m_ShieldMeshRenderer.material);

        UpdateShieldColor();
    }

    //-----------------------------------
    // Update：每帧更新（如需更省，可改为事件触发）
    //-----------------------------------
    private void Update()
    {
        UpdateShieldColor();
    }

    //-----------------------------------
    // UpdateShieldColor：按血量比例更新粒子与网格
    //-----------------------------------
    private void UpdateShieldColor()
    {
        if (m_DamageTarget == null) return;

        // 计算 0~1 比例（防除零，显式转 float）
        float maxHp = Mathf.Max(1e-5f, (float)m_DamageTarget.m_DamageTargetHPMax);
        float curHp = Mathf.Clamp((float)m_DamageTarget.m_CurDamageTargetHP, 0f, maxHp);
        float healthPercent = Mathf.Clamp01(curHp / maxHp);

        // HDR 亮度
        Color low = m_ZeroHealthColor * m_ZeroHealthColorHDR;
        Color high = m_FullHealthColor * m_FullHealthColorHDR;
        Color currentColor = Color.Lerp(low, high, healthPercent);

        // 粒子：main.startColor
        if (m_ShieldParticleSystem != null)
        {
            var main = m_ShieldParticleSystem.main; // struct，安全赋值
            main.startColor = new ParticleSystem.MinMaxGradient(currentColor);
        }

        // 网格：MPB 写 _Color（不触发材质实例化/GC）
        if (m_ShieldMeshRenderer != null && m_Mpb != null)
        {
            m_ShieldMeshRenderer.GetPropertyBlock(m_Mpb);
            m_Mpb.SetColor(s_ColorID, currentColor);
            m_ShieldMeshRenderer.SetPropertyBlock(m_Mpb);
        }
    }

    // 如需在 Editor 调参时也实时预览，可解开：
    // private void OnValidate() { if (Application.isPlaying) UpdateShieldColor(); }
}
