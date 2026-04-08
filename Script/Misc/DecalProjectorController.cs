using UnityEngine;
using UnityEngine.Rendering.Universal;
//-----------------------------------
// Decal 动画Decal
//-------------------------------
public class DecalProjectorController : MonoBehaviour
{
    [SerializeField]
    private DecalProjector m_Projector;
    [SerializeField]
    private Animator m_Animator;

    private Material m_RuntimeMat; // 该投射器专用的材质实例
    void Awake()
    {

        // 1) 克隆一份实例材质，避免修改到 shared material
        if (m_Projector && m_Projector.material != null)
        {
            m_RuntimeMat = new Material(m_Projector.material);
            m_RuntimeMat.name = m_Projector.material.name + " (Instance)";
            // 2) 赋回去会触发 DecalProjector 的 onDecalMaterialChange
            m_Projector.material = m_RuntimeMat;
        }
        else
        {
            Debug.LogWarning("DecalProjector has no material assigned.", this);
        }
    }

    public void SetBaseColor(Color color)
    {
        if (!m_RuntimeMat) return;
        m_RuntimeMat.SetColor("_Color", color);
    }
    public void SetSpeed(float speed)
    {
        if (!m_Animator) return;
        m_Animator.SetFloat("Speed", speed);
    }

    public void SetEmission(Color emission)
    {
        if (!m_RuntimeMat) return;
        m_RuntimeMat.EnableKeyword("_EMISSION");
        m_RuntimeMat.SetColor("_EmissionColor", emission);
    }
    void OnDestroy()
    {
        if (!Application.isPlaying)
            return;     // 退出 Play / 关场景时别再动 DOTween
        // 清理实例材质，避免内存泄露
        if (Application.isPlaying && m_RuntimeMat != null)
        {
            Destroy(m_RuntimeMat);
        }
    }
}
