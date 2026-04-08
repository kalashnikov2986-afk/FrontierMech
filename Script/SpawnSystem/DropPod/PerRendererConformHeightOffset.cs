using UnityEngine;

//-----------------------------------
// PerRendererConformHeightOffset
// - 只覆盖当前 Renderer 的 _ConformHeightOffsetValue
// - 不修改 sharedMaterial
// - 不影响其他使用同一个 Material 的对象
//-----------------------------------
[ExecuteAlways]
[DisallowMultipleComponent]
public class PerRendererConformHeightOffset : MonoBehaviour
{
    [SerializeField]
    private Renderer m_Renderer;

    [SerializeField]
    private int m_MaterialIndex = -1; // -1 = 整个Renderer级别；>=0 = 指定材质槽

    [SerializeField]
    private float m_ConformHeightOffsetValue = 0.0f;

    private MaterialPropertyBlock m_PropertyBlock;

    private static readonly int s_ConformHeightOffsetValueID =
        Shader.PropertyToID("_ConformHeightOffsetValue");

    //-----------------------------------
    // Unity
    //-----------------------------------
    private void Reset()
    {
        m_Renderer = GetComponent<Renderer>();
    }

    private void OnEnable()
    {
        Apply();
    }

    private void OnValidate()
    {
        Apply();
    }

    //-----------------------------------
    // Public
    //-----------------------------------
    public void SetConformHeightOffsetValue(float value)
    {
        m_ConformHeightOffsetValue = value;
        Apply();
    }

    public void Apply()
    {
        if (m_Renderer == null)
        {
            m_Renderer = GetComponent<Renderer>();
        }

        if (m_Renderer == null)
        {
            return;
        }

        if (m_PropertyBlock == null)
        {
            m_PropertyBlock = new MaterialPropertyBlock();
        }

        if (m_MaterialIndex >= 0)
        {
            m_Renderer.GetPropertyBlock(m_PropertyBlock, m_MaterialIndex);
            m_PropertyBlock.SetFloat(s_ConformHeightOffsetValueID, m_ConformHeightOffsetValue);
            m_Renderer.SetPropertyBlock(m_PropertyBlock, m_MaterialIndex);
        }
        else
        {
            m_Renderer.GetPropertyBlock(m_PropertyBlock);
            m_PropertyBlock.SetFloat(s_ConformHeightOffsetValueID, m_ConformHeightOffsetValue);
            m_Renderer.SetPropertyBlock(m_PropertyBlock);
        }
    }
}