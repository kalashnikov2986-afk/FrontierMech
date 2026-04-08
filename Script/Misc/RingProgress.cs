using UnityEngine;

/// <summary>
/// 控制圆环进度的材质效果
/// </summary>
public class RingProgress : MonoBehaviour
{
    [Range(0f, 1f)]
    public float Progress = 0f;

    [SerializeField]
    private Renderer m_Renderer;

    private Material m_ProgressMaterial;

    private void Awake()
    {
        if (m_Renderer)
        {
            m_ProgressMaterial = m_Renderer.material;
        }
    }

    private void Update()
    {
        if (m_ProgressMaterial)
        {
            m_ProgressMaterial.SetFloat("_Progress", Mathf.Clamp01(Progress));
        }
    }

    public void SetProgress(float value)
    {
        Progress = Mathf.Clamp01(value);
    }

    public void SetRenderer(Renderer renderer)
    {
        m_Renderer = renderer;
        m_ProgressMaterial = m_Renderer.material;
    }
}
