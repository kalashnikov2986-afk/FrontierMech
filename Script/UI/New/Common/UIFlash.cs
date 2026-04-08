using UnityEngine;

[DisallowMultipleComponent]
public class UIFlash : MonoBehaviour
{
    [Tooltip("使用的材质（资源母体材质）")]
    public Material m_TargetMaterial;

    [Tooltip("属性名称，用于接收 unscaled time")]
    public string m_TimeProperty = "_UnscaledTime";

    [Tooltip("是否每帧更新该属性")]
    public bool m_UpdateEveryFrame = true;

    private int m_TimePropertyId;

    private void Awake()
    {
        if (m_TargetMaterial == null)
        {
            Debug.LogWarning($"{nameof(UIFlash)}: m_TargetMaterial is null, disabling component.");
            enabled = false;
            return;
        }

        m_TimePropertyId = Shader.PropertyToID(m_TimeProperty);
    }

    private void Update()
    {
        if (m_UpdateEveryFrame)
        {
            float t = Time.unscaledTime;
            m_TargetMaterial.SetFloat(m_TimePropertyId, t);
        }
    }

    /// <summary>
    /// 手动强制更新一次材质时间属性
    /// </summary>
    public void ForceUpdate()
    {
        if (m_TargetMaterial != null)
        {
            m_TargetMaterial.SetFloat(m_TimePropertyId, Time.unscaledTime);
        }
    }

    /// <summary>
    /// 如果你希望把时间起点重置为当前 unscaledTime（即让 shader 时间从 0 开始计数）
    /// </summary>
    public void ResetTimeOffset()
    {
        // 若需要做偏移逻辑，可改为 m_TargetMaterial.SetFloat(m_TimePropertyId, 0f)
        // 并在 Update 中传入 Time.unscaledTime - offset
    }
}
