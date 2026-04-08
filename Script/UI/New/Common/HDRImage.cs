using UnityEngine;
using UnityEngine.UI;

[AddComponentMenu("UI/HDR Image")]
[DisallowMultipleComponent]
public class HDRImage : Image
{
    [SerializeField, ColorUsage(true, true)]
    private Color m_HDRColor = Color.white;

    [SerializeField, ColorUsage(true, true)]
    private Color m_HDREmission = Color.black;

    [SerializeField] private bool m_WriteToColor = true;
    [SerializeField] private bool m_WriteToEmission = true;

    private Material m_RuntimeMat;

    public Color HDRColor
    {
        get => m_HDRColor;
        set { if (m_HDRColor != value) { m_HDRColor = value; SetMaterialDirty(); } }
    }

    public Color HDREmission
    {
        get => m_HDREmission;
        set { if (m_HDREmission != value) { m_HDREmission = value; SetMaterialDirty(); } }
    }


    protected override void OnEnable()
    {
        base.OnEnable();
        EnsureRuntimeMaterial();
        PushHDRToMaterial();
        SetMaterialDirty();         // 触发 UpdateMaterial()
    }

    //protected override void OnValidate()
    //{
    //    base.OnValidate();
    //    EnsureRuntimeMaterial();
    //    PushHDRToMaterial();
    //    SetMaterialDirty();         // 触发 UpdateMaterial()
    //}

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (m_RuntimeMat != null)
        {
            DestroyImmediate(m_RuntimeMat);
            m_RuntimeMat = null;
        }
    }

    public override Material material
    {
        get
        {
            EnsureRuntimeMaterial();
            return m_RuntimeMat != null ? m_RuntimeMat : base.material;
        }
        set
        {
            base.material = value;
            m_RuntimeMat = null;
            EnsureRuntimeMaterial();
            PushHDRToMaterial();
            SetMaterialDirty();     // 触发 UpdateMaterial()
        }
    }

    public override Material materialForRendering
    {
        get
        {
            EnsureRuntimeMaterial();
            return m_RuntimeMat != null ? m_RuntimeMat : base.materialForRendering;
        }
    }

    private void EnsureRuntimeMaterial()
    {
        if (!isActiveAndEnabled) return;

        // 来源材质：优先 base.material，否则用 defaultMaterial
        var src = base.material != null ? base.material : defaultMaterial;
        if (src == null)
        {
            // 早期还没就绪，让 UI 稍后再更新
            SetMaterialDirty();
            return;
        }

        if (m_RuntimeMat == null || m_RuntimeMat.shader != src.shader)
        {
            // 为当前组件实例化独立材质，避免影响其他 UI
            m_RuntimeMat = new Material(src) { name = $"{src.name} (HDRImage Instance)" };
        }

        // 不在这里直接 SetMaterial；交给 UpdateMaterial()
        //SetMaterialDirty();
    }

    private void PushHDRToMaterial()
    {
        if (m_RuntimeMat == null) return;

        if (m_WriteToColor && m_RuntimeMat.HasProperty("_Color"))
            m_RuntimeMat.SetColor("_Color", m_HDRColor);

        if (m_WriteToEmission && m_RuntimeMat.HasProperty("_EmissionColor"))
            m_RuntimeMat.SetColor("_EmissionColor", m_HDREmission);
    }
    private void ApplyMaterialToRenderer()
    {
        if (!isActiveAndEnabled || m_RuntimeMat == null) return;
        if (canvasRenderer == null) return;

        // ① 告诉 CanvasRenderer 我们要用 1 个材质槽
        canvasRenderer.materialCount = 1;

        // ② 设置材质与纹理（UI 需要把主纹理也塞进去）
        canvasRenderer.SetMaterial(m_RuntimeMat, 0);
        canvasRenderer.SetTexture(mainTexture);
    }
    protected override void UpdateMaterial()
    {
        base.UpdateMaterial();          // 保留 Image 的默认流程（Mask 等也会参与）
        ApplyMaterialToRenderer();      // 再把我们的实例材质塞进去（已保证 materialCount）
    }

}
